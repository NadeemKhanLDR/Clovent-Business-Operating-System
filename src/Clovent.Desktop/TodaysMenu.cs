using Clovent.Desktop.Forms.Base;
using ComboBox=System.Windows.Forms.ComboBox;
using Clovent.Desktop.Forms.Restaurant.MenuItems;
using DevExpress.XtraEditors;
using System.Drawing.Imaging;

namespace Clovent.Desktop;

internal sealed class TodaysMenu : XtraForm
{
    readonly MenuStore store;
    MenuPlan plan;
    readonly List<Portion> catalog;
    readonly Dictionary<Guid,Image?> images=[];
    readonly DateTimePicker date=new(){Format=DateTimePickerFormat.Short,Width=140};
    readonly DateTimePicker source=new(){Format=DateTimePickerFormat.Short,Width=140};
    readonly ComboBox category=List("All categories"),filter=List("All Items","Selected Today","Not Selected","Always Available","Sold Out","Preview Menu");
    readonly TextBox search=new(){PlaceholderText="Search item",Width=190};
    readonly Label header=new(){Dock=DockStyle.Top,Height=52,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.White,BackColor=Color.FromArgb(0,98,168),Padding=new Padding(12,0,0,0)};
    readonly DataGridView grid=new(){Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,ColumnHeadersHeight=42,SelectionMode=DataGridViewSelectionMode.FullRowSelect};
    static ComboBox List(params string[] options){
        ComboBox box=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=160};
        box.Items.AddRange(options);box.SelectedIndex=0;return box;
    }
    static SimpleButton Button(string title,Action run){
        var b=new SimpleButton{Text=title,Height=38,Width=Math.Max(110,TextRenderer.MeasureText(title,Control.DefaultFont).Width+32)};
        b.Click+=(_,_)=>{try{run();}catch(Exception ex){XtraMessageBox.Show(ex.Message,"Today's Menu");}};
        return b;
    }
    static FlowLayoutPanel Bar(params Control[] controls){
        var b=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(6)};
        foreach(var c in controls){
            int scaleHeight=(int)Math.Round(36*c.DeviceDpi/96f);
            if(c is SimpleButton){c.Height=scaleHeight;c.Width=Math.Max(c.Width,TextRenderer.MeasureText(c.Text,c.Font).Width+scaleHeight);}
            else if(c is not Label){c.Width=(int)(c.Width*c.DeviceDpi/96f);c.Margin=new Padding(6,8,6,6);}
        }
        b.Controls.AddRange(controls);return b;
    }
    static string SizeKey(Portion p)=>p.Size switch{"Half Plate"=>"Half","Full Plate"=>"Full",_=>p.Size};
    public TodaysMenu(MenuStore service){
        store=service;plan=store.Read();
        if(!plan.Manage) throw new UnauthorizedAccessException("Menu editing permission required.");
        catalog=store.Catalog();
        Text="Today's Menu";WindowState=FormWindowState.Maximized;AutoScaleMode=AutoScaleMode.Dpi;
        date.Value=plan.Date.ToDateTime(TimeOnly.MinValue);source.Value=date.Value.AddDays(-1);
        category.Items.AddRange(catalog.Select(x=>x.Category).Distinct().Order().ToArray());
        float scale=DeviceDpi/96f;
        grid.RowTemplate.Height=(int)(50*scale);
        grid.ColumnHeadersHeight=(int)(36*scale);
        header.Height=(int)(48*scale);
        
        grid.DefaultCellStyle.SelectionBackColor=Color.AliceBlue;
        grid.DefaultCellStyle.SelectionForeColor=Color.Black;
        grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(245,249,252);
        grid.Columns.Add(new DataGridViewCheckBoxColumn{Name="Pick",Width=62});
        grid.Columns.Add(new DataGridViewImageColumn{Name="Photo",ImageLayout=DataGridViewImageCellLayout.Zoom,Width=78,DefaultCellStyle=new(){NullValue=null}});
        foreach(var key in new[]{"Item","Category","Availability","Status"}.Concat(catalog.Select(SizeKey).Distinct().OrderBy(x=>x switch{"Half"=>0,"Full"=>1,_=>2}))){
            grid.Columns.Add(key,key);grid.Columns[^1].Width=key=="Item"?220:145;
        }
        grid.Columns.Add(new DataGridViewCheckBoxColumn{Name="Poster",Width=74});
        foreach(DataGridViewColumn col in grid.Columns){
            col.FillWeight=col.Name switch{"Item"=>210,"Photo"=>65,"Pick"=>52,"Poster"=>62,"Availability"=>150,"Category"=>132,_=>92};
            col.MinimumWidth=(int)(col.FillWeight*scale*0.83);if(col.Name=="Pick"){col.AutoSizeMode=DataGridViewAutoSizeColumnMode.None;col.Width=(int)(62*scale);}
            col.ReadOnly=col.Name!="Pick" && col.Name!="Poster";
            col.SortMode=DataGridViewColumnSortMode.NotSortable;
        }
        grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;foreach(var id in catalog.Select(x=>x.Item).Distinct()) images[id]=MenuItemImageStore.Load(id);
        Disposed+=(_,_)=>{foreach(var img in images.Values)img?.Dispose();};
        grid.CurrentCellDirtyStateChanged+=(_,_)=>{if(grid.IsCurrentCellDirty)grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
        grid.CellValueChanged+=(_,e)=>{
            if(e.RowIndex<0||grid.Rows[e.RowIndex].Tag is not Guid id)return;
            var cell=grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
            if(cell.OwningColumn!.Name=="Pick"){
                Set(plan.Day.Items,id,cell.Value is true);
                var status=grid.Rows[e.RowIndex].Cells["Status"];
                if(status.Value is "Available" or "Off menu")status.Value=cell.Value is true?"Available":"Off menu";
            }
            if(cell.OwningColumn!.Name=="Poster") Set(plan.Day.Omit,id,cell.Value is false);
            Counts();
        };
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0) Edit();};
        search.TextChanged+=(_,_)=>Render();
        category.SelectedIndexChanged+=(_,_)=>Render();filter.SelectedIndexChanged+=(_,_)=>Render();
        Controls.Add(grid);
        Controls.Add(Bar(Button("Select All",()=>{foreach(DataGridViewRow r in grid.Rows)if(!r.Cells[0].ReadOnly) plan.Day.Items.Add((Guid)r.Tag!);Render();}),
            Button("Clear Daily Selection",()=>{plan.Day.Items.Clear();Render();}),
            Button("Mark Sold Out",()=>Sold(true)),Button("Available Again",()=>Sold(false)),Button("Prices and portions",Edit),
            Button("Preview Menu",()=>filter.SelectedIndex=5),Button("Generate Menu Poster",Preview),
            Button("Save Today's Menu",()=>{store.Save(plan);plan=store.Read(plan.Date);Render();header.Text+="    •    Saved";})));
        Controls.Add(Bar(search,category,filter,Button("Copy Yesterday",()=>Copy(plan.Date.AddDays(-1))),source,Button("Copy Previous Menu",()=>Copy(DateOnly.FromDateTime(source.Value)))));
        Controls.Add(Bar(date,Button("Open Date",()=>Open(DateOnly.FromDateTime(date.Value))),Button("Today",()=>Open(store.Today)),Button("Tomorrow",()=>Open(store.Today.AddDays(1))),Button("Settings",Settings)));
        Controls.Add(header);Render();
    }
    static void Set(HashSet<Guid> set,Guid id,bool value){if(value)set.Add(id);else set.Remove(id);}
    void Open(DateOnly d){plan=store.Read(d);date.Value=d.ToDateTime(TimeOnly.MinValue);Render();}
    void Copy(DateOnly d){
        var old=store.Read(d);
        if(old.DayVersion==0)throw new InvalidOperationException("No saved menu for that date.");
        plan.Day.Items=[..old.Day.Items];Render();
    }
    void Sold(bool sold){
        if(plan.Date<store.Today)return;
        if(grid.CurrentRow?.Tag is Guid id){
            Set(plan.Day.Sold,id,sold);
            if(!sold)foreach(var p in catalog.Where(p=>p.Item==id))plan.Day.Portions.Remove(p.Id);
            Render();
        }
    }
    void Counts(){
        var groups=catalog.GroupBy(p=>p.Item).ToList();
        header.Text=$"{plan.Config.Name}    /    {plan.BranchName}    •    {BusinessDateFormatter.Format(plan.Date)}    •    {plan.Config.Mode} Menu    |    {groups.Count} items    •    {groups.Count(g=>plan.Day.Items.Contains(g.Key))} selected    •    {groups.Count(g=>plan.Day.Sold.Contains(g.Key)||g.Any(p=>plan.Day.Portions.Contains(p.Id)))} sold out / partial";
    }
    void Render(){
        grid.Rows.Clear();Counts();grid.ReadOnly=plan.Date<store.Today;
        foreach(var group in catalog.GroupBy(p=>p.Item)){
            var p=group.First();var id=p.Item;
            bool daily=plan.Config.Daily.Contains(id),pick=plan.Day.Items.Contains(id),sold=plan.Day.Sold.Contains(id)||group.All(x=>plan.Day.Portions.Contains(x.Id)),partial=group.Any(x=>plan.Day.Portions.Contains(x.Id));
            if(!p.Name.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)||category.SelectedIndex>0&&category.Text!=p.Category)continue;
            if(!(filter.SelectedIndex switch{1=>pick,2=>!pick,3=>!daily,4=>sold||partial,5=>group.Any(x=>plan.Eligible(id,x.Id)),_=>true}))continue;
            var row=grid.Rows[grid.Rows.Add(pick,images[id]!,p.Name,p.Category,daily?"Daily Selection":"Always Available",sold?"Sold out":partial?"Partial":group.Any(x=>plan.Eligible(id,x.Id))?"Available":"Off menu")];
            foreach(var x in group)row.Cells[SizeKey(x)].Value=sold||plan.Day.Portions.Contains(x.Id)?"Sold out":plan.Price(x).ToString("0.##")+(plan.Day.Prices.ContainsKey(x.Id)?" *":"");
            row.Cells["Poster"].Value=!plan.Day.Omit.Contains(id);
            row.Cells[0].ReadOnly=grid.ReadOnly||plan.Config.Mode=="Permanent"||plan.Config.Mode=="Mixed"&&!daily;
            row.Tag=id;
        }
    }
    static bool Dialog(string title,List<(string,Control)> fields){
        using var f=new XtraForm{Text=title,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(560,Math.Min(590,fields.Count*54+85)),AutoScaleMode=AutoScaleMode.Dpi};
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(10)};
        foreach(var (name,control) in fields){
            control.Width=300;
            panel.Controls.Add(Bar(new Label{Text=name,Width=188*f.DeviceDpi/96,Height=34*f.DeviceDpi/96},control));
        }
        f.ClientSize=new Size(570*f.DeviceDpi/96,Math.Min(630,fields.Count*58+90)*f.DeviceDpi/96);
        f.Controls.Add(panel);f.Controls.Add(new SimpleButton{Dock=DockStyle.Bottom,Height=44*f.DeviceDpi/96,Text="Apply",DialogResult=DialogResult.OK});
        return f.ShowDialog()==DialogResult.OK;
    }
    void Edit(){
        if(plan.Date<store.Today||grid.CurrentRow?.Tag is not Guid id)return;
        var portions=catalog.Where(x=>x.Item==id).ToArray();
        var prices=portions.Select(p=>new TextBox{PlaceholderText=$"Master {p.Price:0.##}",Text=plan.Day.Prices.TryGetValue(p.Id,out var v)?v.ToString():""}).ToArray();
        var checks=portions.Select(p=>new CheckBox{Text="Sold out",Checked=plan.Day.Portions.Contains(p.Id)}).ToArray();
        List<(string,Control)> fields=[];
        for(int i=0;i<portions.Length;i++){fields.Add((portions[i].Size,prices[i]));fields.Add(("",checks[i]));}
        if(!Dialog(portions[0].Name+" • Clear price to restore master",fields))return;
        var values=prices.Select(x=>string.IsNullOrWhiteSpace(x.Text)?(decimal?)null:decimal.Parse(x.Text)).ToArray();
        if(values.Any(v=>v is <=0 or >99999999||v.HasValue&&decimal.Round(v.Value,2)!=v))throw new InvalidOperationException("Use positive prices with up to two decimals.");
        for(int i=0;i<portions.Length;i++){
            var key=portions[i].Id;
            if(values[i] is decimal value)plan.Day.Prices[key]=value;else plan.Day.Prices.Remove(key);
            Set(plan.Day.Portions,key,checks[i].Checked);
        }
        Render();
    }
    internal void Settings(){
        var s=System.Text.Json.JsonSerializer.Deserialize<MenuSettings>(System.Text.Json.JsonSerializer.Serialize(plan.Config))!;var mode=List("Permanent","Daily","Mixed");mode.SelectedItem=s.Mode;
        TextBox name=new(){Text=s.Name},area=new(){Text=s.Area},phone=new(){Text=s.Contact},msg=new(){Text=s.Message};
        NumericUpDown fee=new(){Maximum=99999999,DecimalPlaces=2,Value=s.Fee??0};
        string logo=s.Logo;
        if(!Dialog("Restaurant settings",[("Menu Availability Mode",mode),("Restaurant",name),("Delivery area",area),("Delivery charge",fee),("Contact",phone),("Promotion",msg),("Logo",Button("Choose image",()=>{
            using var file=new OpenFileDialog{Filter="Images|*.jpg;*.png"};
            if(file.ShowDialog()==DialogResult.OK){using var image=Image.FromFile(file.FileName);using var ms=new MemoryStream();image.Save(ms,ImageFormat.Png);logo=Convert.ToBase64String(ms.ToArray());}
        }))]))return;
        s.Mode=mode.Text;s.Name=name.Text;s.Area=area.Text;s.Contact=phone.Text;s.Message=msg.Text;s.Fee=fee.Value;s.Logo=logo;
        var original=plan.Config;
        try{plan.Config=s;store.Save(plan,true);}
        catch{plan.Config=original;throw;}
        var latest=store.Read();plan.Config=latest.Config;plan.SettingsVersion=latest.SettingsVersion;Render();
    }
    void Preview(){
        using var bitmap=Poster(plan,catalog,images);
        using var f=new XtraForm{Text="Generate Menu Poster",WindowState=FormWindowState.Maximized};
        void Export(string ext,ImageFormat format){
            using var save=new SaveFileDialog{Filter=ext+"|*."+ext,FileName=$"Menu-{plan.Date:yyyy-MM-dd}.{ext}"};
            if(save.ShowDialog()==DialogResult.OK)bitmap.Save(save.FileName,format);
        }
        f.Controls.Add(new PictureBox{Image=bitmap,SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill});
        f.Controls.Add(Bar(Button("Save as PNG",()=>Export("png",ImageFormat.Png)),Button("Save as JPG",()=>Export("jpg",ImageFormat.Jpeg))));
        f.ShowDialog(this);
    }
    internal static Bitmap Poster(MenuPlan plan,List<Portion> catalog,Dictionary<Guid,Image?> images){
        var rows=catalog.Where(x=>plan.Eligible(x.Item,x.Id)&&!plan.Day.Omit.Contains(x.Item)).GroupBy(x=>x.Item).ToArray();
        if(rows.Length==0)throw new InvalidOperationException("Choose available dishes for the poster first.");
        int h=Math.Clamp(1170/rows.Length,184,390);
        var bitmap=new Bitmap(1080,530+h*rows.Length);
        using var g=Graphics.FromImage(bitmap);
        g.Clear(Color.FromArgb(33,25,21));g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        void Write(string text,int x,int y,int w,int height,int size,Brush brush){
            for(int i=size;i>=8;i-=2){
                using var font=new Font("Segoe UI",i,FontStyle.Bold,GraphicsUnit.Pixel);
                if(g.MeasureString(text,font,w).Height>height && i>8)continue;
                g.DrawString(text,font,brush,new RectangleF(x,y,w,height),new StringFormat{LineAlignment=StringAlignment.Center});break;
            }
        }
        var s=plan.Config;
        if(s.Logo!=""){using var stream=new MemoryStream(Convert.FromBase64String(s.Logo));using var logo=Image.FromStream(stream);g.DrawImage(logo,40,30,130,130);}
        int start=s.Logo==""?48:190;
        Write(s.Name,start,12,1040-start,162,70,Brushes.Gold);
        g.FillRectangle(Brushes.Firebrick,0,180,1080,92);
        Write("Today's Menu",42,180,650,92,55,Brushes.White);Write(BusinessDateFormatter.Format(plan.Date),680,180,380,92,46,Brushes.Gold);
        int y=292;
        foreach(var row in rows){
            g.FillRectangle(Brushes.FloralWhite,30,y,1020,h-12);
            if(images.GetValueOrDefault(row.Key) is Image photo)g.DrawImage(photo,40,y+8,h-28,h-28);
            Write(row.First().Name,h+36,y+5,985-h,h/2-10,54,Brushes.Black);
            Write(string.Join("    •    ",row.OrderBy(p=>SizeKey(p) switch{"Half"=>0,"Full"=>1,_=>2}).Select(p=>$"{SizeKey(p)}  {plan.Price(p):0.##}")),h+36,y+h/2-4,985-h,h/2-13,42,Brushes.Firebrick);
            y+=h;
        }
        Write($"Delivery  {s.Area}   {s.Fee:0.##}",40,y,1000,68,44,Brushes.Gold);
        Write(s.Contact,40,y+67,1000,78,58,Brushes.White);Write(s.Message,40,y+146,1000,75,38,Brushes.Gold);
        return bitmap;
    }
}


