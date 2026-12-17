using Clovent.Desktop.Forms.Shell;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Roles.Commands;
using Clovent.Identity.Infrastructure.Caching;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using Clovent.Restaurant.Shifts;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.Security;

public sealed class CashierPermissionIsolationTests
{
    private sealed class StubAuthService(IReadOnlyCollection<string> codes) : IAuthorizationService
    {
        public Task<IReadOnlyCollection<string>> GetPermissionCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(codes);

        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(codes.Contains(permissionCode, StringComparer.OrdinalIgnoreCase));

        public Task<bool> HasRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Equals(roleName, "Cashier", StringComparison.OrdinalIgnoreCase));

        public Task<bool> SatisfiesPolicyAsync(Guid userId, string policyName, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class StubMenuPolicy(IReadOnlyCollection<string> codes) : IMenuAuthorizationPolicy
    {
        public Task<bool> CanViewMenuItemAsync(Guid userId, string menuItemCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(codes.Contains($"menu.{menuItemCode}", StringComparer.OrdinalIgnoreCase));
    }

    private sealed class StubWorkspaceHost : IWorkspaceHost
    {
        public void ShowDocument(string key, string caption, Func<Control> contentFactory, bool allowMultipleInstances = false) { }
        public void SetStatus(string text) { }
    }

    [Theory]
    [InlineData("customerreceivables")]
    [InlineData("orderhistory")]
    [InlineData("roles")]
    [InlineData("businesssettings")]
    [InlineData("shifts")]
    public void NavigationService_DeniesCashierWithoutMenuPermission(string restrictedKey)
    {
        var cashierCodes = new[] { "menu.pos", "feature.pos.create", "feature.customers.payment" };
        var session = new CurrentSession();
        session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "Cashier One", "cashier1");

        var services = new ServiceCollection();
        services.AddSingleton<ICurrentSession>(session);
        services.AddSingleton<IWorkspaceHost>(new StubWorkspaceHost());
        services.AddScoped<IMenuAuthorizationPolicy>(_ => new StubMenuPolicy(cashierCodes));
        services.AddScoped<IAuthorizationService>(_ => new StubAuthService(cashierCodes));

        using var provider = services.BuildServiceProvider();
        var nav = new NavigationService(provider, NullLogger<NavigationService>.Instance);
        nav.Register(restrictedKey, () => new Control());

        Assert.Throws<UnauthorizedAccessException>(() => nav.NavigateTo(restrictedKey));
    }

    [Fact]
    public async Task CommandAuthorizationBehavior_BlocksCashierFromAdminAndOwnerCommands_WhileAllowingCollection()
    {
        var cashierCodes = new[] { "menu.pos", "feature.pos.create", "feature.customers.payment" };
        var session = new CurrentSession();
        session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "Cashier One", "cashier1");

        var behavior = new CommandAuthorizationBehavior<CreateRoleCommand, Clovent.Identity.Application.Roles.Dtos.RoleDto>(
            session, new StubAuthService(cashierCodes));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            behavior.Handle(new CreateRoleCommand("Hacker"), () => throw new InvalidOperationException("Should not reach handler"), CancellationToken.None));

        var assignBehavior = new CommandAuthorizationBehavior<AssignPermissionToRoleCommand, Clovent.Identity.Application.Roles.Dtos.RoleDto>(
            session, new StubAuthService(cashierCodes));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            assignBehavior.Handle(new AssignPermissionToRoleCommand(Guid.NewGuid(), Guid.NewGuid()), () => throw new InvalidOperationException("Should not reach handler"), CancellationToken.None));

        var cashMoveBehavior = new CommandAuthorizationBehavior<RecordCashMovementCommand, Clovent.Restaurant.Application.Shifts.Dtos.CashMovementDto>(
            session, new StubAuthService(cashierCodes));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            cashMoveBehavior.Handle(new RecordCashMovementCommand(Guid.NewGuid(), CashMovementType.CashOut, 500m, "Owner withdrawal", session.UserId!.Value),
                () => throw new InvalidOperationException("Should not reach handler"), CancellationToken.None));

        var eodBehavior = new CommandAuthorizationBehavior<CloseBusinessDayCommand, Clovent.Restaurant.Application.DayClose.Dtos.BusinessDayCloseDto>(
            session, new StubAuthService(cashierCodes));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            eodBehavior.Handle(new CloseBusinessDayCommand(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), session.UserId!.Value, "Cashier One"),
                () => throw new InvalidOperationException("Should not reach handler"), CancellationToken.None));

        var bulkBehavior = new CommandAuthorizationBehavior<RecordBulkCustomerPaymentsCommand, BulkCustomerPaymentBatchResult>(
            session, new StubAuthService(cashierCodes));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            bulkBehavior.Handle(new RecordBulkCustomerPaymentsCommand([new BulkCustomerPaymentItem(Guid.NewGuid(), 100m, "Cash")]),
                () => throw new InvalidOperationException("Should not reach handler"), CancellationToken.None));

        var collectBehavior = new CommandAuthorizationBehavior<RecordCustomerPaymentCommand, CustomerPaymentResult>(
            session, new StubAuthService(cashierCodes));
        var reached = false;
        var result = await collectBehavior.Handle(
            new RecordCustomerPaymentCommand(Guid.NewGuid(), 100m, "Cash"),
            () => { reached = true; return Task.FromResult(new CustomerPaymentResult(100m, 100m, 100m, 0m, 0m)); },
            CancellationToken.None);
        Assert.True(reached);
        Assert.Equal(100m, result.PaymentReceived);
    }

    [Fact]
    public async Task PermissionCache_InvalidateAsync_ClearsCachedPermissions()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cache = new MemoryPermissionCache(memoryCache);
        var userId = Guid.NewGuid();

        await cache.SetAsync(userId, ["menu.pos", "feature.customers.payment"]);
        Assert.NotNull(await cache.GetAsync(userId));

        await cache.InvalidateAsync(userId);
        Assert.Null(await cache.GetAsync(userId));
    }
}
