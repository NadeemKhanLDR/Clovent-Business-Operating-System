using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Catalog.Variants;
using Clovent.Identity.Application.Authorization;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Discounts.Commands;
using Clovent.Restaurant.Application.OrderLines.Commands;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Security;

public sealed class SecurityAuditRegressionTests
{
    private sealed class StubFeaturePolicy(HashSet<(Guid UserId, string Code)> grants) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, featureCode)));
    }

    private sealed class DenyingOrderScopeValidator : IOrderScopeValidator
    {
        public Task ValidateOrderAccessAsync(Order order, CancellationToken cancellationToken = default) =>
            throw new ScopeMismatchException("Cross-branch/company order access denied.");

        public Task ValidateWarehouseCompanyAccessAsync(Guid warehouseId, CancellationToken cancellationToken = default) =>
            throw new ScopeMismatchException("Cross-company warehouse access denied.");

        public Task ValidateWarehouseAccessAsync(Guid warehouseId, CancellationToken cancellationToken = default) =>
            throw new ScopeMismatchException("Cross-branch warehouse access denied.");
    }

    [Fact]
    public void CloseBusinessDayCommand_ImplementsBranchScopeAndTargetBranch()
    {
        var branchId = Guid.NewGuid();
        var cmd = new CloseBusinessDayCommand(branchId, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid(), "Manager");

        Assert.IsAssignableFrom<IRequireBranchScope>(cmd);
        var targeted = Assert.IsAssignableFrom<ITargetBranchScoped>(cmd);
        Assert.Equal(branchId, targeted.TargetBranchId);
    }

    [Fact]
    public async Task CloseBusinessDayCommandHandler_WhenCallerLacksEndOfDayClosePermission_DeniesExecution()
    {
        var dayCloseRepo = new FakeBusinessDayCloseRepository();
        var activityRepo = new FakeActivityLogEntryRepository();
        var mediator = new FakeMediator();
        var cashierId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([]);

        var accessor = new ExecutionContextAccessor();
        using var actorScope = accessor.BeginScope(new PlatformExecutionContext { UserId = cashierId });
        using var services = new ServiceCollection().AddSingleton<IExecutionContextAccessor>(accessor).BuildServiceProvider();
        var handler = new CloseBusinessDayCommandHandler(dayCloseRepo, mediator, activityRepo, policy, services);
        var cmd = new CloseBusinessDayCommand(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), cashierId, "Cashier");

        await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(cmd, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessRefundCommandHandler_WhenApprovingUserIdOmittedAndCashierIdSpoofed_DeniesExecution()
    {
        var managerId = Guid.NewGuid();
        var cashierId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([(managerId, "pos.refund")]);

        var accessor = new ExecutionContextAccessor();
        using var scope = accessor.BeginScope(new PlatformExecutionContext
        {
            OrganizationId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            UserId = cashierId
        });

        var handler = new ProcessRefundCommandHandler(
            new FakeRefundRepository(),
            new FakeOrderRepository(),
            new FakeOrderLineRepository(),
            new FakePaymentRepository(),
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakeActivityLogEntryRepository(),
            new FakeMediator(),
            new FakeUnitOfWork(),
            featureAuthorizationPolicy: policy,
            executionContextAccessor: accessor);

        var cmd = new ProcessRefundCommand(
            OrderId: Guid.NewGuid(),
            Items: [new RefundItemRequest(Guid.NewGuid(), 1m)],
            Reason: "Attempted spoof",
            SettlementMethod: RefundSettlementMethod.CashPayout,
            IdempotencyKey: "REF-SPOOF-TEST",
            CashierId: managerId,
            CashierName: "Manager",
            ApprovingUserId: null);

        await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(cmd, CancellationToken.None));
    }

    [Theory]
    [InlineData("delegated")]
    [InlineData("self approval")]
    [InlineData("direct")]
    public async Task VoidOrderCommandHandler_UnauthorizedOrMissingContext_Denies_AndAuthorizedLogsAudit(string approvalMode)
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var activityRepo = new FakeActivityLogEntryRepository();
        var accessor = new ExecutionContextAccessor();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([(managerId, "pos.void")]);

        var tokenService = new Clovent.Identity.Application.Authorization.ManagerApprovalTokenService();
        var sp = new ServiceCollection()
            .AddSingleton<Clovent.Identity.Application.Authorization.IManagerApprovalTokenService>(tokenService)
            .BuildServiceProvider();

        var handler = new VoidOrderCommandHandler(
            orderRepo,
            new FakeTableRepository(),
            new FakePaymentRepository(),
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            activityLogRepository: activityRepo,
            executionContextAccessor: accessor,
            featureAuthorizationPolicy: policy,
            serviceProvider: sp);

        // 1. Missing context -> denied
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            handler.Handle(new VoidOrderCommand(order.Id.Value, "No context"), CancellationToken.None));

        // 2. Cashier without pos.void -> denied
        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), CompanyId = Guid.NewGuid(), BranchId = Guid.NewGuid(), UserId = cashierId }))
        {
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                handler.Handle(new VoidOrderCommand(order.Id.Value, "Unprivileged"), CancellationToken.None));

            // Forged ApprovingUserId without valid ApprovalToken -> denied
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                handler.Handle(new VoidOrderCommand(order.Id.Value, "Forged", ApprovingUserId: managerId), CancellationToken.None));
        }

        var actorId = approvalMode == "delegated" ? cashierId : managerId;
        var voidToken = approvalMode == "direct"
            ? null
            : tokenService.IssueApprovalToken(actorId, managerId, "pos.void", order.Id.Value);

        using (accessor.BeginScope(new PlatformExecutionContext { UserId = actorId }))
        {
            var reason = "Customer cancelled. " + new string('x', 1100);
            await handler.Handle(new VoidOrderCommand(
                order.Id.Value, reason, ApprovingUserId: managerId, ApprovingUserName: "Forged approver",
                ApprovalToken: voidToken), CancellationToken.None);
        }

        var entry = Assert.Single(await activityRepo.ListRecentAsync(10));
        Assert.Equal("OrderVoided", entry.Action);
        Assert.Equal(actorId.ToString(), entry.PerformedBy);
        Assert.Contains("Customer cancelled", entry.Details);
        if (voidToken is null)
        {
            Assert.DoesNotContain("Approved by:", entry.Details);
        }
        else
        {
            Assert.Contains($". Approved by: {managerId}. Reason:", entry.Details);
        }
        Assert.DoesNotContain("Forged approver", entry.Details);
    }

    [Fact]
    public async Task VoidPaymentCommandHandler_UnauthorizedDenies_AndAuthorizedLogsAudit()
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var paymentRepo = new FakePaymentRepository();
        var payment = Payment.Create(order.Id, PaymentMethodId.New(), 250m);
        await paymentRepo.AddAsync(payment);

        var activityRepo = new FakeActivityLogEntryRepository();
        var accessor = new ExecutionContextAccessor();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([(managerId, "pos.void")]);

        var tokens = new ManagerApprovalTokenService();
        var handler = new VoidPaymentCommandHandler(
            paymentRepo,
            orderRepo,
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            activityLogRepository: activityRepo,
            executionContextAccessor: accessor,
            featureAuthorizationPolicy: policy,
            approvalTokenService: tokens);

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), CompanyId = Guid.NewGuid(), BranchId = Guid.NewGuid(), UserId = cashierId }))
        {
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                handler.Handle(new VoidPaymentCommand(payment.Id.Value), CancellationToken.None));

            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                handler.Handle(new VoidPaymentCommand(payment.Id.Value, ApprovingUserId: managerId), CancellationToken.None));

            var token = tokens.IssueApprovalToken(cashierId, managerId, "pos.void", payment.Id.Value);
            var approved = new VoidPaymentCommand(payment.Id.Value, managerId, token);
            await handler.Handle(approved, CancellationToken.None);
            await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(approved, CancellationToken.None));
        }

        var entry = Assert.Single(await activityRepo.ListRecentAsync(10));
        Assert.Equal("PaymentVoided", entry.Action);
        Assert.Equal(cashierId.ToString(), entry.PerformedBy);
        Assert.Contains(payment.Id.Value.ToString(), entry.Details);
        Assert.Contains($"Approved by user {managerId}", entry.Details);
    }

    [Fact]
    public async Task ApplyDiscountOverridePriceAndVoidLine_EnforceAuthorizationScopeAndAudit()
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var lineRepo = new FakeOrderLineRepository();
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
        await lineRepo.AddAsync(line);

        var discountRepo = new FakeDiscountRepository();
        var activityRepo = new FakeActivityLogEntryRepository();
        var accessor = new ExecutionContextAccessor();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([
            (managerId, "pos.discount"),
            (managerId, "pos.priceoverride"),
            (managerId, "pos.void")
        ]);

        var tokenService = new Clovent.Identity.Application.Authorization.ManagerApprovalTokenService();
        var sp = new ServiceCollection()
            .AddSingleton<Clovent.Identity.Application.Authorization.IManagerApprovalTokenService>(tokenService)
            .BuildServiceProvider();

        var discountHandler = new ApplyDiscountToOrderCommandHandler(orderRepo, discountRepo, lineRepo, policy, accessor, activityLogRepository: activityRepo, serviceProvider: sp);
        var priceHandler = new OverrideOrderLinePriceCommandHandler(lineRepo, orderRepo, policy, accessor, activityLogRepository: activityRepo, approvalTokenService: tokenService);
        var voidLineHandler = new VoidOrderLineCommandHandler(lineRepo, orderRepo, null, policy, accessor, activityLogRepository: activityRepo, approvalTokenService: tokenService);

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), CompanyId = Guid.NewGuid(), BranchId = Guid.NewGuid(), UserId = cashierId }))
        {
            // Unauthorized direct calls fail closed
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                discountHandler.Handle(new ApplyDiscountToOrderCommand(order.Id.Value, DiscountType.FixedAmount, 50m, "VIP"), CancellationToken.None));
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                priceHandler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 400m, "Promo", "Cashier"), CancellationToken.None));
            await Assert.ThrowsAsync<RestaurantDomainException>(() =>
                voidLineHandler.Handle(new VoidOrderLineCommand(line.Id.Value), CancellationToken.None));

            // Manager-approved calls succeed and record atomic activity logs
            var discountToken = tokenService.IssueApprovalToken(cashierId, managerId, "pos.discount", order.Id.Value);
            await discountHandler.Handle(new ApplyDiscountToOrderCommand(order.Id.Value, DiscountType.FixedAmount, 50m, "VIP", ApprovingUserId: managerId, ApprovalToken: discountToken), CancellationToken.None);
            var priceToken = tokenService.IssueApprovalToken(cashierId, managerId, "pos.priceoverride", line.Id.Value);
            await priceHandler.Handle(new OverrideOrderLinePriceCommand(line.Id.Value, 400m, "Promo", "Forged actor", managerId, priceToken), CancellationToken.None);
            Assert.Equal(cashierId.ToString(), line.PriceOverriddenBy);
            var voidToken = tokenService.IssueApprovalToken(cashierId, managerId, "pos.void", line.Id.Value);
            await voidLineHandler.Handle(new VoidOrderLineCommand(line.Id.Value, managerId, voidToken), CancellationToken.None);
        }

        var entries = await activityRepo.ListRecentAsync(10);
        Assert.Equal(3, entries.Count);
        Assert.Contains(entries, e => e.Action == "DiscountApplied");
        foreach (var action in new[] { "PriceOverride", "OrderLineVoided" })
        {
            var entry = Assert.Single(entries, e => e.Action == action);
            Assert.Equal(cashierId.ToString(), entry.PerformedBy);
            Assert.Contains($"Approved by user {managerId}", entry.Details);
            Assert.DoesNotContain("Forged actor", entry.Details);
        }
    }

    [Theory]
    [InlineData("policy")]
    [InlineData("context")]
    [InlineData("feature")]
    [InlineData("target")]
    [InlineData("manager")]
    [InlineData("expired")]
    [InlineData("replayed")]
    public async Task PaymentVoidLineVoidAndPriceOverride_RejectUnverifiedApproval(string failure)
    {
        var actor = Guid.NewGuid();
        var manager = Guid.NewGuid();
        var target = Guid.NewGuid();
        var context = new ExecutionContextAccessor();
        using var session = context.BeginScope(new PlatformExecutionContext { UserId = failure == "context" ? null : actor });
        var time = new AdjustableClock();
        var tokens = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider(), time);
        var policy = failure == "policy" ? null : new StubFeaturePolicy([(manager, "pos.void"), (manager, "pos.priceoverride")]);

        string Token(string feature)
        {
            var approvedFeature = failure == "feature" ? "pos.discount" : feature;
            var approvedTarget = failure == "target" ? Guid.NewGuid() : target;
            var approvedManager = failure == "manager" ? Guid.NewGuid() : manager;
            var token = tokens.IssueApprovalToken(actor, approvedManager, approvedFeature, approvedTarget);
            if (failure == "expired")
                time.Advance(TimeSpan.FromMinutes(6));
            if (failure == "replayed")
                Assert.True(tokens.ValidateApprovalToken(token, actor, manager, feature, target));
            return token;
        }

        var payments = new VoidPaymentCommandHandler(
            new FakePaymentRepository(), new FakeOrderRepository(), new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(), new FakePaymentMethodRepository(), new FakeCustomerPaymentAllocationRepository(),
            executionContextAccessor: context, featureAuthorizationPolicy: policy, approvalTokenService: tokens);
        var lines = new VoidOrderLineCommandHandler(new FakeOrderLineRepository(),
            executionContextAccessor: context, featureAuthorizationPolicy: policy, approvalTokenService: tokens);
        var prices = new OverrideOrderLinePriceCommandHandler(new FakeOrderLineRepository(),
            executionContextAccessor: context, featureAuthorizationPolicy: policy, approvalTokenService: tokens);

        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            payments.Handle(new VoidPaymentCommand(target, manager, Token("pos.void")), CancellationToken.None));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            lines.Handle(new VoidOrderLineCommand(target, manager, Token("pos.void")), CancellationToken.None));
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            prices.Handle(new OverrideOrderLinePriceCommand(target, 10m, "Test", "Forged actor", manager, Token("pos.priceoverride")), CancellationToken.None));
    }

    private sealed class AdjustableClock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }

    [Fact]
    public async Task CrossBranchOrderMutation_RejectedByOrderScopeValidator()
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var lineRepo = new FakeOrderLineRepository();
        var discountRepo = new FakeDiscountRepository();
        var accessor = new ExecutionContextAccessor();
        var managerId = Guid.NewGuid();
        var policy = new StubFeaturePolicy([(managerId, "pos.discount")]);

        var handler = new ApplyDiscountToOrderCommandHandler(
            orderRepo,
            discountRepo,
            lineRepo,
            policy,
            accessor,
            new DenyingOrderScopeValidator());

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), CompanyId = Guid.NewGuid(), BranchId = Guid.NewGuid(), UserId = managerId }))
        {
            await Assert.ThrowsAsync<ScopeMismatchException>(() =>
                handler.Handle(new ApplyDiscountToOrderCommand(order.Id.Value, DiscountType.FixedAmount, 10m, "Test"), CancellationToken.None));
        }
    }
}
