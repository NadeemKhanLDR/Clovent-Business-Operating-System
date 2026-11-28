using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Security;

public sealed class SecurityAuditRegressionTests
{
    private sealed class StubFeaturePolicy(HashSet<(Guid UserId, string Code)> grants) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, featureCode)));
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

        var handler = new CloseBusinessDayCommandHandler(dayCloseRepo, mediator, activityRepo, policy);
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

        // Caller attempts to spoof CashierId = managerId while authenticated as cashierId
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

    [Fact]
    public async Task VoidOrderCommandHandler_RecordsOrderVoidedActivityLogEntry()
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var activityRepo = new FakeActivityLogEntryRepository();
        var accessor = new ExecutionContextAccessor();
        var userId = Guid.NewGuid();
        using var scope = accessor.BeginScope(new PlatformExecutionContext
        {
            OrganizationId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            UserId = userId
        });

        var handler = new VoidOrderCommandHandler(
            orderRepo,
            new FakeTableRepository(),
            new FakePaymentRepository(),
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            activityLogRepository: activityRepo,
            executionContextAccessor: accessor);

        await handler.Handle(new VoidOrderCommand(order.Id.Value, "Customer cancelled"), CancellationToken.None);

        var entries = await activityRepo.ListRecentAsync(10);
        var entry = Assert.Single(entries);
        Assert.Equal("OrderVoided", entry.Action);
        Assert.Equal(userId.ToString(), entry.PerformedBy);
        Assert.Contains("Customer cancelled", entry.Details);
    }

    [Fact]
    public async Task VoidPaymentCommandHandler_RecordsPaymentVoidedActivityLogEntry()
    {
        var orderRepo = new FakeOrderRepository();
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await orderRepo.AddAsync(order);

        var paymentRepo = new FakePaymentRepository();
        var payment = Payment.Create(order.Id, PaymentMethodId.New(), 250m);
        await paymentRepo.AddAsync(payment);

        var activityRepo = new FakeActivityLogEntryRepository();
        var accessor = new ExecutionContextAccessor();
        var userId = Guid.NewGuid();
        using var scope = accessor.BeginScope(new PlatformExecutionContext
        {
            OrganizationId = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            BranchId = Guid.NewGuid(),
            UserId = userId
        });

        var handler = new VoidPaymentCommandHandler(
            paymentRepo,
            orderRepo,
            new FakeCustomerRepository(),
            new FakeCustomerLedgerEntryRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            activityLogRepository: activityRepo,
            executionContextAccessor: accessor);

        await handler.Handle(new VoidPaymentCommand(payment.Id.Value), CancellationToken.None);

        var entries = await activityRepo.ListRecentAsync(10);
        var entry = Assert.Single(entries);
        Assert.Equal("PaymentVoided", entry.Action);
        Assert.Equal(userId.ToString(), entry.PerformedBy);
        Assert.Contains(payment.Id.Value.ToString(), entry.Details);
    }
}
