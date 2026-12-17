using Clovent.Desktop.Authorization;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.Payments.Commands;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant;

public sealed class RegisterBoundaryTests
{
    [Fact]
    public void LateToolbarLayoutAndReceivableLoadAreIgnoredAfterDisposal()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic;
        var pos = new RestaurantPosForm();
        pos.Dispose();
        typeof(RestaurantPosForm).GetMethod("LayoutOrderToolbar", flags)!.Invoke(pos, [1050]);
        var report = Activator.CreateInstance<Clovent.Desktop.Restaurant.Customers.CustomerReceivablesReportView>();
        report.Dispose();
        report.Dispose();
        var load = report.GetType().GetMethod("CustomerReceivablesReportView_Load", flags)!;
        load.Invoke(report, [report, EventArgs.Empty]);
        Assert.False((bool)report.GetType().GetField("_loaded", flags)!.GetValue(report)!);
    }

    [Fact]
    public void PrivilegedFeaturesStillRequireTheirManagementMenus()
    {
        foreach (var feature in new[] { "roles.create", "users.assignrole", "businesssettings.edit" })
        {
            var grants = new HashSet<string> { "menu.pos", "feature." + feature };
            Assert.False(OperatorGrants.Allows(grants, feature));
            grants.Add("menu." + feature.Split('.')[0]);
            Assert.True(OperatorGrants.Allows(grants, feature));
        }
    }

    [Fact]
    public void ChangingOrRemovingTheOfflineDrawerBreaksTheSignature()
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        string Sign(Guid? drawer) => Clovent.Restaurant.Continuity.EmergencyTransaction.ComputeHmacSignature(
            id, 1, "", now, "register", id, id, "Operator", 500m, "Cash", drawer);
        Assert.NotEqual(Sign(id), Sign(null));
        Assert.NotEqual(Sign(id), Sign(Guid.NewGuid()));
    }

    [Fact]
    public void CashierCanCollectWithoutAccessToOfficeOrOverrides()
    {
        var codes = SystemPermissionCatalog.CashierCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.True(OperatorGrants.Allows(codes, "pos.collect"));
        Assert.True(OperatorGrants.Allows(codes, "pos.pay"));
        Assert.Equal("menu.pos", Assert.Single(codes, c => c.StartsWith("menu.")));
        foreach (var feature in new[] { "shifts.cashmovement", "customerreceivables.view", "roles.create",
                     "businesssettings.edit", "pos.priceoverride", "pos.reopen", "pos.discount", "pos.refund" })
            Assert.False(OperatorGrants.Allows(codes, feature));
        codes.Remove("menu.pos");
        Assert.False(OperatorGrants.Allows(codes, "pos.collect"));
        Assert.False(SystemPermissionCatalog.IsLegacyCashier(codes));
    }

    [Fact]
    public void TableCanBeResetBeforeLoadAndDuringRebinding()
    {
        using var picker = new TablePickerEdit();
        for (var i = 0; i < 5; i++)
        {
            picker.Properties.Items.Clear();
            picker.SelectId(null);
            picker.SelectId(null);
            Assert.Equal(0, picker.SelectedIndex);
            Assert.Single(picker.Properties.Items.Cast<object>());
        }
    }

    [Fact]
    public async Task MissingDrawerFailsBeforeAnyRepositoryAccess()
    {
        var handler = new RecordPaymentCommandHandler(null!, null!, null!, null!, null!, null!, null!, null!);
        foreach (var id in new Guid?[] { null, Guid.Empty })
        {
            var cmd = new RecordPaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 500m, ShiftId: id);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(cmd, default));
            Assert.Contains("shift", ex.Message);
        }
    }
}
