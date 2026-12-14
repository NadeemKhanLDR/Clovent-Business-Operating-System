using Microsoft.Data.SqlClient;
using System.Text.Json;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.Application.OrderLines.Commands;

namespace Clovent.Desktop;

internal sealed class MenuSettings
{
    public string Mode {get;set;}="Permanent";
    public string Name {get;set;}="";
    public string Area {get;set;}="";
    public string Message {get;set;}="";
    public string Contact {get;set;}="";
    public string Logo {get;set;}="";
    public decimal? Fee {get;set;}
    public HashSet<Guid> Daily {get;set;}=[];
}

internal sealed class Selection
{
    public HashSet<Guid> Items {get;set;}=[];
    public HashSet<Guid> Sold {get;set;}=[];
    public HashSet<Guid> Portions {get;set;}=[];
    public Dictionary<Guid,decimal> Prices {get;set;}=[];
    public HashSet<Guid> Omit {get;set;}=[];
}

internal sealed record Portion(Guid Item,Guid Id,string Name,string Size,string Category,decimal Price);
internal sealed class MenuPlan(DateOnly date)
{
    public DateOnly Date => date;
    public Guid User,Company,Branch;
    public string BranchName="";
    public MenuSettings Config=new();
    public Selection Day=new();
    public long SettingsVersion, DayVersion;
    public bool Manage;
    public bool Eligible(Guid p, Guid v) =>
        !Day.Sold.Contains(p) && !Day.Portions.Contains(v) &&
        (Config.Mode=="Permanent" || Day.Items.Contains(p) || (Config.Mode=="Mixed" && !Config.Daily.Contains(p)));
    public decimal Price(Portion p)=> Day.Prices.GetValueOrDefault(p.Id,p.Price);
    public string Stamp=>$"{Company}/{Branch}/{date}/{SettingsVersion}/{DayVersion}";
}

internal sealed class MenuStore(string connection,ICurrentSession session,IBusinessDateProvider clock): IMenuQuote
{
    public DateOnly Today=>clock.GetCurrentBusinessDate();
    SqlConnection Open()
    {
        var c=new SqlConnection(connection);
        c.Open();
        return c;
    }
    public MenuPlan Read(DateOnly? date=null)
    {
        var plan=new MenuPlan(date??Today);
        using var c=Open();
        using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT OBJECT_ID('Restaurant.MenuPlans')";
        if(cmd.ExecuteScalar() is DBNull) return plan;
        cmd.CommandText="""
            SELECT u.CompanyId,u.BranchId,b.Name,co.Name,
            CASE WHEN EXISTS(SELECT 1 FROM OPENJSON(u.RoleIds) ur
              JOIN [Identity].Roles r ON r.Id=ur.value CROSS APPLY OPENJSON(r.PermissionIds) rp
              JOIN [Identity].Permissions p ON p.Id=rp.value WHERE p.Code='feature.menuitems.edit') THEN 1 ELSE 0 END,
            m.BusinessDate,m.Payload,CONVERT(bigint,m.Revision)
            FROM [Identity].Users u JOIN [Identity].Branches b ON b.Id=u.BranchId AND b.CompanyId=u.CompanyId
            JOIN [Identity].Companies co ON co.Id=u.CompanyId
            LEFT JOIN Restaurant.MenuPlans m ON m.CompanyId=u.CompanyId AND m.BranchId=u.BranchId
            AND m.BusinessDate IN ('00010101',@date)
            WHERE u.Id=@user AND u.Status='Active' AND b.Status='Active' AND co.Status='Active'
            """;
        plan.User=session.UserId??throw new InvalidOperationException("Sign in to load the branch menu.");
        cmd.Parameters.AddWithValue("@user",plan.User);
        cmd.Parameters.AddWithValue("@date",plan.Date);
        using var r=cmd.ExecuteReader();
        while(r.Read())
        {
            plan.Company=r.GetGuid(0);plan.Branch=r.GetGuid(1);plan.BranchName=r.GetString(2);plan.Manage=r.GetInt32(4)==1;
            if(plan.Config.Name=="") plan.Config.Name=r.GetString(3);
            if(r.IsDBNull(5)) continue;
            if(r.GetDateTime(5)==DateTime.MinValue){
                plan.Config=JsonSerializer.Deserialize<MenuSettings>(r.GetString(6))!;
                plan.SettingsVersion=r.GetInt64(7);
            }else{
                plan.Day=JsonSerializer.Deserialize<Selection>(r.GetString(6))!;
                plan.DayVersion=r.GetInt64(7);
            }
        }
        if(plan.Branch==Guid.Empty) throw new InvalidOperationException("Assign an active user to a company and branch first.");
        return plan;
    }
    public decimal? Check(Guid product,Guid variant){
        var m=Read();
        if(!m.Eligible(product,variant))throw new InvalidOperationException("This portion is no longer available on today's menu.");
        return m.Day.Prices.TryGetValue(variant,out var price)?price:null;
    }
    public void ValidateIncrease(Guid variant,decimal price){
        var plan=Read();
        if(plan.SettingsVersion==0 && plan.DayVersion==0)return;
        var portion=Catalog().SingleOrDefault(x=>x.Id==variant);
        if(portion==null||!plan.Eligible(portion.Item,variant))
            throw new InvalidOperationException("This portion is no longer available.");
        if(plan.Price(portion)!=price)
            throw new InvalidOperationException("The price has changed. Add another portion from the menu.");
    }
    public List<Portion> Catalog(){
        using var c=Open();
        using var cmd=c.CreateCommand();
        cmd.CommandText="""
            SELECT p.Id,v.Id,p.Name,v.Name,COALESCE(cat.Name,'Other'),pr.Amount
            FROM Catalog.Products p JOIN Catalog.ProductVariants v ON v.ProductId=p.Id
            LEFT JOIN Catalog.ProductCategories cat ON cat.Id=p.CategoryId
            CROSS APPLY (SELECT TOP 1 Amount FROM Catalog.ProductPrices
              WHERE ProductVariantId=v.Id AND Status='Active' AND PriceType='Selling' ORDER BY EffectiveFromUtc DESC) pr
            WHERE p.Status='Active' AND v.Status='Active' AND v.IsAvailable=1 ORDER BY p.Name,v.SortOrder,v.Name
            """;
        using var r=cmd.ExecuteReader();
        List<Portion> items=[];
        while(r.Read()) items.Add(new(r.GetGuid(0),r.GetGuid(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetDecimal(5)));
        return items;
    }
    public void Save(MenuPlan plan,bool settings=false){
        var current=Read(plan.Date);
        if(!current.Manage||current.User!=plan.User||current.Branch!=plan.Branch||current.Company!=plan.Company)
            throw new UnauthorizedAccessException("Menu editing permission required.");
        if(!settings && plan.Date<Today) throw new InvalidOperationException("Past menus are read-only.");
        if(plan.Config.Fee is <0 or >99999999 || plan.Day.Prices.Values.Any(x=>x<=0||x>99999999||decimal.Round(x,2)!=x))
            throw new InvalidOperationException("Enter valid positive prices with up to two decimals.");
        using var c=Open();
        using var t=c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        using var cmd=c.CreateCommand();
        cmd.Transaction=t;
        cmd.CommandText="""
            IF ISNULL((SELECT CONVERT(bigint,Revision) FROM Restaurant.MenuPlans WITH(UPDLOCK,HOLDLOCK)
                WHERE CompanyId=@c AND BranchId=@b AND BusinessDate='00010101'),0)<>@config
                THROW 51003,'Menu settings changed. Reload before saving.',1;
            IF ISNULL((SELECT CONVERT(bigint,Revision) FROM Restaurant.MenuPlans WITH(UPDLOCK,HOLDLOCK)
                WHERE CompanyId=@c AND BranchId=@b AND BusinessDate=@d),0)<>@version
                THROW 51004,'Another user saved changes. Reload before saving.',1;
            IF @version=0
                INSERT Restaurant.MenuPlans(CompanyId,BranchId,BusinessDate,Payload,CreatedBy,ModifiedBy)
                VALUES(@c,@b,@d,@json,@u,@u)
            ELSE UPDATE Restaurant.MenuPlans SET Payload=@json,ModifiedBy=@u,ModifiedDate=SYSUTCDATETIME()
                WHERE CompanyId=@c AND BranchId=@b AND BusinessDate=@d;
            """;
        cmd.Parameters.AddWithValue("@c",plan.Company);
        cmd.Parameters.AddWithValue("@b",plan.Branch);
        cmd.Parameters.AddWithValue("@u",plan.User);
        cmd.Parameters.AddWithValue("@d",settings?DateOnly.MinValue:plan.Date);
        cmd.Parameters.AddWithValue("@config",plan.SettingsVersion);
        cmd.Parameters.AddWithValue("@version",settings?plan.SettingsVersion:plan.DayVersion);
        cmd.Parameters.AddWithValue("@json",settings?JsonSerializer.Serialize(plan.Config):JsonSerializer.Serialize(plan.Day));
        cmd.ExecuteNonQuery();
        t.Commit();
    }
}
