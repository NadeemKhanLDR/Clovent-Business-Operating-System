using Clovent.Identity.Application.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Catalog.Variants;
using Clovent.Domain;
using Clovent.Identity.Branches;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.DomainServices;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Refunds;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Refunds;

public class ProcessRefundCommandHandlerTests
{
    private readonly PrivilegedOperationTestSession _authorization = new(ProcessRefundCommand.ApprovalFeature);
    private readonly FakeRefundRepository _refundRepo = new();
    private readonly FakeOrderRepository _orderRepo = new();
    private readonly FakeOrderLineRepository _orderLineRepo = new();
    private readonly FakePaymentRepository _paymentRepo = new();
    private readonly FakeCustomerRepository _customerRepo = new();
    private readonly FakeCustomerLedgerEntryRepository _customerLedgerRepo = new();
    private readonly FakeActivityLogEntryRepository _activityLogRepo = new();
    private readonly FakeMediator _mediator = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly PaymentMethod _cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
    private readonly StubPaymentMethodRepository _paymentMethodRepo;

    public ProcessRefundCommandHandlerTests()
    {
        _paymentMethodRepo = new StubPaymentMethodRepository([_cashMethod]);
    }

    private ProcessRefundCommandHandler CreateHandler() =>
        new(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: _paymentMethodRepo,
            featureAuthorizationPolicy: _authorization,
            executionContextAccessor: _authorization.Context,
            approvalTokens: _authorization.Tokens);

    private async Task<Clovent.Restaurant.Application.Refunds.Dtos.RefundDto> HandleAuthorizedAsync(
        ProcessRefundCommandHandler handler, ProcessRefundCommand command, CancellationToken cancellationToken)
    {
        using var session = _authorization.SignIn(command.CashierId);
        var managerId = command.ApprovingUserId ?? _authorization.UserId;
        return await handler.Handle(command with
        {
            ApprovingUserId = managerId,
            ApprovalToken = _authorization.Tokens.IssueApprovalToken(
                command.CashierId, managerId, ProcessRefundCommand.ApprovalFeature, command.GetApprovalTarget())
        }, cancellationToken);
    }

    private async Task<(Order order, OrderLine line1, OrderLine line2, Payment payment)> CreateCompletedOrderWithLinesAsync()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        // Line 1: 2 units @ 500 = 1000 gross. Disc = 100. Base = 900. Tax 16% = 144. Total = 1044.
        var line1 = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 500m, 16m, false);
        line1.SetTaxSnapshot("Taxable", "PRA", "PK-PRA-16", 900m, 100m, 144m, "1.3.0-AwayFromZero-v1");
        order.AddOrderLine(line1.Id);
        await _orderLineRepo.AddAsync(line1);

        // Line 2: 1 unit @ 300 = 300 gross. Disc = 0. Base = 300. Tax 16% = 48. Total = 348.
        var line2 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 300m, 16m, false);
        line2.SetTaxSnapshot("Taxable", "PRA", "PK-PRA-16", 300m, 0m, 48m, "1.3.0-AwayFromZero-v1");
        order.AddOrderLine(line2.Id);
        await _orderLineRepo.AddAsync(line2);

        // Total order payable = 1044 + 348 = 1392
        var payment = Payment.Create(order.Id, _cashMethod.Id, 1392m, null);
        order.RecordPayment(payment.Id);
        await _paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();
        return (order, line1, line2, payment);
    }

    [Fact]
    public async Task ProcessRefund_FullRefund_ReversesAllLinesDiscountsAndTaxes()
    {
        var (order, line1, line2, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();

        var command = new ProcessRefundCommand(
            order.Id.Value,
            [
                new RefundItemRequest(line1.Id.Value, 2m, InventoryDisposition.Restock),
                new RefundItemRequest(line2.Id.Value, 1m, InventoryDisposition.Restock)
            ],
            "Customer cancelled order after handover",
            RefundSettlementMethod.CashPayout,
            "REQ-FULL-001",
            Guid.NewGuid(),
            "Cashier Alice");

        var result = await HandleAuthorizedAsync(handler, command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1300.00m, result.SubtotalRefunded); // 1000 + 300
        Assert.Equal(100.00m, result.DiscountReversedTotal);
        Assert.Equal(192.00m, result.TaxReversedTotal);   // 144 + 48
        Assert.Equal(1392.00m, result.GrandTotalRefunded); // 1044 + 348
        Assert.Equal(2, result.Lines.Count);

        var savedRefund = await _refundRepo.GetByIdempotencyKeyAsync("REQ-FULL-001");
        Assert.NotNull(savedRefund);
    }

    [Fact]
    public async Task ProcessRefund_PartialRefund_ProportionallyReversesAmounts()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();

        // Line 1 has 2 units (1000 gross, 100 disc, 144 tax). Refund 1 unit (50%).
        var command = new ProcessRefundCommand(
            order.Id.Value,
            [
                new RefundItemRequest(line1.Id.Value, 1m, InventoryDisposition.Restock)
            ],
            "Partial return 1 of 2 burgers",
            RefundSettlementMethod.CashPayout,
            "REQ-PARTIAL-001",
            Guid.NewGuid(),
            "Cashier Alice");

        var result = await HandleAuthorizedAsync(handler, command, CancellationToken.None);

        Assert.Equal(500.00m, result.SubtotalRefunded);
        Assert.Equal(50.00m, result.DiscountReversedTotal);
        Assert.Equal(72.00m, result.TaxReversedTotal);
        Assert.Equal(522.00m, result.GrandTotalRefunded);
    }

    [Fact]
    public async Task ProcessRefund_RepeatedPartialRefund_FinalStepConsumesExactResidual()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        // 3 items @ 33.33 = 99.99 gross. Allocated discount = 10.00. Exclusive tax 16% = 14.40. Net = 104.39.
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 3m, 33.33m, 16m, false);
        line.SetTaxSnapshot("Taxable", "PRA", "PK-PRA-16", 89.99m, 10.00m, 14.40m, "1.3.0-AwayFromZero-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, _cashMethod.Id, 104.39m, null);
        order.RecordPayment(payment.Id);
        await _paymentRepo.AddAsync(payment);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateHandler();

        // 1st partial refund: 1 unit
        var cmd1 = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m)],
            "1st return",
            RefundSettlementMethod.CashPayout,
            "REQ-STEP-1",
            Guid.NewGuid(),
            "Cashier");
        var res1 = await HandleAuthorizedAsync(handler, cmd1, CancellationToken.None);

        // 2nd partial refund: 1 unit
        var cmd2 = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m)],
            "2nd return",
            RefundSettlementMethod.CashPayout,
            "REQ-STEP-2",
            Guid.NewGuid(),
            "Cashier");
        var res2 = await HandleAuthorizedAsync(handler, cmd2, CancellationToken.None);

        // 3rd and final partial refund: 1 unit (consumes exact remaining residual)
        var cmd3 = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m)],
            "3rd return",
            RefundSettlementMethod.CashPayout,
            "REQ-STEP-3",
            Guid.NewGuid(),
            "Cashier");
        var res3 = await HandleAuthorizedAsync(handler, cmd3, CancellationToken.None);

        decimal totalGrossRefunded = res1.SubtotalRefunded + res2.SubtotalRefunded + res3.SubtotalRefunded;
        decimal totalDiscReversed = res1.DiscountReversedTotal + res2.DiscountReversedTotal + res3.DiscountReversedTotal;
        decimal totalTaxReversed = res1.TaxReversedTotal + res2.TaxReversedTotal + res3.TaxReversedTotal;
        decimal totalNetRefunded = res1.GrandTotalRefunded + res2.GrandTotalRefunded + res3.GrandTotalRefunded;

        Assert.Equal(99.99m, totalGrossRefunded);
        Assert.Equal(10.00m, totalDiscReversed);
        Assert.Equal(14.40m, totalTaxReversed);
        Assert.Equal(104.39m, totalNetRefunded);
    }

    [Fact]
    public async Task ProcessRefund_QuantityExceedingRemaining_ThrowsRefundExceedsRemainingEligibility()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();

        // First refund takes 1 unit of line1 (leaving 1 unit remaining)
        await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "First",
            RefundSettlementMethod.CashPayout,
            "IDEM-EXCEED-1",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);

        // Second refund attempts to take 2 units (only 1 remaining)
        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line1.Id.Value, 2m)],
                "Second",
                RefundSettlementMethod.CashPayout,
                "IDEM-EXCEED-2",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));

        Assert.Contains("exceeds remaining refundable quantity", ex.Message);
    }

    [Fact]
    public async Task ProcessRefund_IdempotentRetransmission_ReturnsExistingRefundWithoutDoublePosting()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();

        var command = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Reason",
            RefundSettlementMethod.CashPayout,
            "SAME-IDEMPOTENCY-KEY",
            Guid.NewGuid(),
            "Cashier");

        var firstResult = await HandleAuthorizedAsync(handler, command, CancellationToken.None);
        var secondResult = await HandleAuthorizedAsync(handler, command, CancellationToken.None);

        Assert.Equal(firstResult.RefundId, secondResult.RefundId);
        Assert.Equal(firstResult.RefundNumber, secondResult.RefundNumber);
        Assert.Single(await _refundRepo.GetAllAsync());
    }

    [Fact]
    public async Task ProcessRefund_ConflictingIdempotencyKey_ThrowsIdempotencyKeyConflict()
    {
        var (order, line1, line2, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();

        var command1 = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Reason",
            RefundSettlementMethod.CashPayout,
            "SHARED-KEY",
            Guid.NewGuid(),
            "Cashier");
        await HandleAuthorizedAsync(handler, command1, CancellationToken.None);

        // Command 2 attempts to use same key for line 2
        var command2 = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line2.Id.Value, 1m)],
            "Different request",
            RefundSettlementMethod.CashPayout,
            "SHARED-KEY",
            Guid.NewGuid(),
            "Cashier");

        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, command2, CancellationToken.None));

        Assert.Contains("conflicting refund parameters", ex.Message);
    }

    [Fact]
    public async Task ProcessRefund_CrossShiftWithDifferentApprovingManager_AttributesStrictlyToDisbursingShift()
    {
        var shiftRepo = new FakeShiftRepository();
        var branchId = new BranchId(Guid.NewGuid());
        var warehouseId = WarehouseId.New();
        var terminal1Id = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var terminal2Id = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var terminal3Id = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var cashierAId = new Clovent.Identity.Users.UserId(Guid.NewGuid());
        var cashierBId = new Clovent.Identity.Users.UserId(Guid.NewGuid());
        var managerMId = new Clovent.Identity.Users.UserId(Guid.NewGuid());

        // Shift 1 (Cashier A on Terminal 1): original sale shift, now closed
        var shift1 = Clovent.Restaurant.Shifts.Shift.Open(1001, branchId, warehouseId, terminal1Id, cashierAId, "Cashier A", 2000m);
        shift1.Close(3392m, 3392m, null);
        await shiftRepo.AddAsync(shift1);

        // Shift 2 (Cashier B on Terminal 2): active disbursing shift
        var shift2 = Clovent.Restaurant.Shifts.Shift.Open(1002, branchId, warehouseId, terminal2Id, cashierBId, "Cashier B", 3000m);
        await shiftRepo.AddAsync(shift2);

        // Shift 3 (Manager M on Terminal 3): approving manager's own active shift
        var shift3 = Clovent.Restaurant.Shifts.Shift.Open(1003, branchId, warehouseId, terminal3Id, managerMId, "Manager M", 4000m);
        await shiftRepo.AddAsync(shift3);

        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            shiftRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var command = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Cross-shift cash payout approved by Manager M",
            RefundSettlementMethod.CashPayout,
            "IDEMP-CROSS-SHIFT-1",
            cashierBId.Value,
            "Cashier B",
            BranchId: branchId.Value,
            ApprovingUserId: managerMId.Value,
            ApprovingUserName: "Manager M");

        var result = await HandleAuthorizedAsync(handler, command, CancellationToken.None);

        Assert.Equal(shift2.Id.Value, result.ShiftId);
        Assert.Equal(terminal2Id.Value, result.TerminalId);
        Assert.NotEqual(shift1.Id.Value, result.ShiftId);
        Assert.NotEqual(shift3.Id.Value, result.ShiftId);
    }

    [Fact]
    public async Task ProcessRefund_CashPayoutAgainstClosedShift_ThrowsCashRefundRequiresOpenShift()
    {
        var shiftRepo = new FakeShiftRepository();
        var branchId = new BranchId(Guid.NewGuid());
        var warehouseId = WarehouseId.New();
        var terminalId = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var cashierId = new Clovent.Identity.Users.UserId(Guid.NewGuid());

        var closedShift = Clovent.Restaurant.Shifts.Shift.Open(1001, branchId, warehouseId, terminalId, cashierId, "Cashier A", 2000m);
        closedShift.Close(2000m, 2000m, null);
        await shiftRepo.AddAsync(closedShift);

        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            shiftRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var command = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Attempt cash refund against closed shift",
            RefundSettlementMethod.CashPayout,
            "IDEMP-CLOSED-SHIFT",
            cashierId.Value,
            "Cashier A",
            ShiftId: closedShift.Id.Value);

        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, command, CancellationToken.None));

        Assert.Contains("Cash refund payout", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("policy")]
    [InlineData("context")]
    [InlineData("missing")]
    [InlineData("actor")]
    [InlineData("empty actor")]
    [InlineData("approver")]
    [InlineData("ungranted approver")]
    [InlineData("feature")]
    [InlineData("order")]
    [InlineData("attempt")]
    [InlineData("quantity")]
    [InlineData("settlement")]
    [InlineData("expired")]
    [InlineData("invalid")]
    [InlineData("replayed")]
    public async Task ProcessRefund_RejectsUnverifiedApprovalWithoutWriting(string failure)
    {
        var (order, line, _, _) = await CreateCompletedOrderWithLinesAsync();
        var cashierId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var accessor = new Clovent.Platform.Execution.ExecutionContextAccessor();
        using var session = _authorization.SignIn(failure == "actor" ? Guid.NewGuid() : cashierId);
        var clock = new ApprovalClock();
        var tokens = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider(), clock);
        var policy = failure == "policy" ? null : new StubFeatureAuthorizationPolicy(
            failure == "ungranted approver" ? [] : [(managerId, ProcessRefundCommand.ApprovalFeature)]);
        var handler = new ProcessRefundCommandHandler(
            _refundRepo, _orderRepo, _orderLineRepo, _paymentRepo, _customerRepo, _customerLedgerRepo,
            _activityLogRepo, _mediator, _unitOfWork, featureAuthorizationPolicy: policy,
            paymentMethodRepository: _paymentMethodRepo,
            executionContextAccessor: failure == "context" ? null : accessor, approvalTokens: tokens);

        var command = new ProcessRefundCommand(
            order.Id.Value, [new RefundItemRequest(line.Id.Value, 1m)], "Returned",
            RefundSettlementMethod.CashPayout, "IDEMP-REFUND-AUTH", cashierId, "Forged cashier",
            ApprovingUserId: managerId, ApprovingUserName: "Forged manager");
        var approved = failure switch
        {
            "order" => command with { OrderId = Guid.NewGuid() },
            "attempt" => command with { IdempotencyKey = "OTHER-ATTEMPT" },
            "quantity" => command with { Items = [new RefundItemRequest(line.Id.Value, 2m)] },
            "settlement" => command with { SettlementMethod = RefundSettlementMethod.ExternalCardRefund },
            _ => command
        };
        var feature = failure == "feature" ? "pos.void" : ProcessRefundCommand.ApprovalFeature;
        var approver = failure == "approver" ? Guid.NewGuid() : managerId;
        var token = tokens.IssueApprovalToken(cashierId, approver, feature, approved.GetApprovalTarget());
        if (failure == "expired")
            clock.Advance(TimeSpan.FromMinutes(6));
        if (failure == "replayed")
            Assert.True(tokens.ValidateApprovalToken(token, cashierId, managerId, feature, command.GetApprovalTarget()));

        command = command with
        {
            CashierId = failure == "empty actor" ? Guid.Empty : cashierId,
            ApprovalToken = failure switch { "missing" => null, "invalid" => token + "tampered", _ => token }
        };
        await Assert.ThrowsAsync<RestaurantDomainException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(await _refundRepo.GetByOrderIdAsync(order.Id));
        Assert.Empty(await _activityLogRepo.ListRecentAsync(10));
    }

    private sealed class ApprovalClock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan interval) => _now += interval;
    }

    [Fact]
    public async Task ProcessRefund_ConcurrentOverRefundAttempts_SerializesPerOrderAndRejectsSecondAttempt()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var handler = CreateHandler();
        var cashierId = Guid.NewGuid();

        // Line 1 has 2 units eligible. Two concurrent requests each try to refund 2 units with distinct idempotency keys.
        var cmdA = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 2m)],
            "Concurrent attempt A",
            RefundSettlementMethod.CashPayout,
            "CONCURRENT-KEY-A",
            cashierId,
            "Cashier");

        var cmdB = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 2m)],
            "Concurrent attempt B",
            RefundSettlementMethod.CashPayout,
            "CONCURRENT-KEY-B",
            cashierId,
            "Cashier");

        var taskA = Task.Run(() => HandleAuthorizedAsync(handler, cmdA, CancellationToken.None));
        var taskB = Task.Run(() => HandleAuthorizedAsync(handler, cmdB, CancellationToken.None));

        var outcomes = await Task.WhenAll(
            taskA.ContinueWith(t => (Succeeded: t.IsCompletedSuccessfully, Error: t.Exception?.InnerException)),
            taskB.ContinueWith(t => (Succeeded: t.IsCompletedSuccessfully, Error: t.Exception?.InnerException)));

        Assert.Equal(1, outcomes.Count(o => o.Succeeded));
        var failed = Assert.Single(outcomes, o => !o.Succeeded);
        Assert.IsType<RestaurantDomainException>(failed.Error);

        var allRefunds = await _refundRepo.GetByOrderIdAsync(order.Id);
        Assert.Single(allRefunds);
        Assert.Equal(2m, allRefunds.SelectMany(r => r.Lines).Sum(l => l.Quantity));
    }

    [Fact]
    public async Task ProcessRefund_FailureBeforeSaveChanges_DoesNotPostInventoryOrLeaveOrphanStock()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var outboxRepo = new StubOutboxRepository();
        var stockReceiveCalls = 0;

        var mediator = new FakeMediator(req =>
        {
            if (req is Clovent.Inventory.Application.Transactions.Queries.ListInventoryTransactionsByReferenceQuery)
            {
                return Task.FromResult<object?>(Array.Empty<Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto>());
            }

            if (req is Clovent.Inventory.Application.WarehouseStocks.Commands.OpenOrReceiveStockCommand)
            {
                stockReceiveCalls++;
                return Task.FromResult<object?>(null);
            }

            return Task.FromResult<object?>(null);
        });

        var failingUnitOfWork = new ThrowingUnitOfWork(new InvalidOperationException("Simulated SQL commit failure"));
        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            mediator,
            failingUnitOfWork,
            outboxRepository: outboxRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var cmd = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m, InventoryDisposition.Restock)],
            "Return before commit failure",
            RefundSettlementMethod.CashPayout,
            "IDEMP-FAIL-BEFORE-COMMIT",
            Guid.NewGuid(),
            "Cashier");

        await Assert.ThrowsAsync<InvalidOperationException>(() => HandleAuthorizedAsync(handler, cmd, CancellationToken.None));

        // Prove failure-before-commit never dispatches OpenOrReceiveStockCommand
        Assert.Equal(0, stockReceiveCalls);
    }

    [Fact]
    public async Task ProcessRefund_PostCommitInventoryFailure_CommitsDurableOutboxAndRecoversIdempotentlyWithoutDuplicateStock()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var outboxRepo = new StubOutboxRepository();
        var recordedInventoryTx = new List<Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto>
        {
            new(
                Guid.NewGuid(),
                order.WarehouseId.Value,
                line1.ProductVariantId.Value,
                nameof(Clovent.Inventory.Transactions.InventoryTransactionType.Issue),
                line1.Quantity,
                "Order",
                order.Id.Value,
                $"Order {order.OrderNumber.Value}",
                DateTimeOffset.UtcNow)
        };
        var failNextInventoryPost = true;
        var stockReceiveCalls = 0;

        var mediator = new FakeMediator(req =>
        {
            if (req is Clovent.Inventory.Application.WarehouseStocks.Queries.GetWarehouseStockByWarehouseAndVariantQuery stockQuery)
            {
                return Task.FromResult<object?>(new Clovent.Inventory.Application.WarehouseStocks.Dtos.WarehouseStockDto(
                    Guid.NewGuid(),
                    stockQuery.WarehouseId,
                    stockQuery.ProductVariantId,
                    10m,
                    0m,
                    10m,
                    0m,
                    0m,
                    false,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow));
            }

            if (req is Clovent.Inventory.Application.Transactions.Queries.ListInventoryTransactionsByReferenceQuery query)
            {
                var matches = recordedInventoryTx
                    .Where(t => t.ReferenceType == query.ReferenceType && t.ReferenceId == query.ReferenceId)
                    .ToList();
                return Task.FromResult<object?>((IReadOnlyCollection<Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto>)matches);
            }

            if (req is Clovent.Inventory.Application.WarehouseStocks.Commands.OpenOrReceiveStockCommand receiveCmd)
            {
                if (failNextInventoryPost)
                {
                    throw new InvalidOperationException("Simulated crash/transient failure after refund SaveChanges");
                }

                stockReceiveCalls++;
                recordedInventoryTx.Add(new Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto(
                    Guid.NewGuid(),
                    receiveCmd.WarehouseId,
                    receiveCmd.ProductVariantId,
                    nameof(Clovent.Inventory.Transactions.InventoryTransactionType.Receipt),
                    receiveCmd.Quantity,
                    receiveCmd.ReferenceType,
                    receiveCmd.ReferenceId,
                    receiveCmd.Notes,
                    DateTimeOffset.UtcNow));

                return Task.FromResult<object?>(new Clovent.Inventory.Application.WarehouseStocks.Dtos.WarehouseStockDto(
                    Guid.NewGuid(),
                    receiveCmd.WarehouseId,
                    receiveCmd.ProductVariantId,
                    receiveCmd.Quantity,
                    0m,
                    receiveCmd.Quantity,
                    0m,
                    0m,
                    false,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow));
            }

            return Task.FromResult<object?>(null);
        });

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            mediator,
            _unitOfWork,
            outboxRepository: outboxRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var cmd = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m, InventoryDisposition.Restock)],
            "Return with post-commit inventory crash",
            RefundSettlementMethod.CashPayout,
            "IDEMP-POST-COMMIT-CRASH",
            Guid.NewGuid(),
            "Cashier");

        // 1. Initial call: Refund + OutboxMessage commit atomically, post-commit inventory dispatch fails, outbox stays Pending
        var firstResult = await HandleAuthorizedAsync(handler, cmd, CancellationToken.None);
        Assert.NotNull(firstResult);
        Assert.Equal(0, stockReceiveCalls);
        var outboxMsg = Assert.Single(outboxRepo.Messages);
        Assert.Equal(Clovent.Restaurant.Outbox.OutboxMessageStatus.Pending, outboxMsg.Status);

        // 2. Recovery via InventoryPostingOutboxHandler: applies restock once
        failNextInventoryPost = false;
        var outboxHandler = new Clovent.Restaurant.Application.Outbox.Handlers.InventoryPostingOutboxHandler(
            mediator,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Clovent.Restaurant.Application.Outbox.Handlers.InventoryPostingOutboxHandler>.Instance,
            outboxRepo,
            _refundRepo);
        await outboxHandler.HandleAsync(outboxMsg, CancellationToken.None);
        outboxMsg.MarkCompleted(DateTimeOffset.UtcNow);
        Assert.Equal(1, stockReceiveCalls);

        // 3. Duplicate delivery to InventoryPostingOutboxHandler AND idempotent retry of ProcessRefundCommand: zero duplicate stock movements
        await outboxHandler.HandleAsync(outboxMsg, CancellationToken.None);
        var retryResult = await HandleAuthorizedAsync(handler, cmd, CancellationToken.None);
        Assert.Equal(firstResult.RefundId, retryResult.RefundId);
        Assert.Equal(1, stockReceiveCalls);
        Assert.Equal(Clovent.Restaurant.Outbox.OutboxMessageStatus.Completed, outboxMsg.Status);
    }

    [Fact]
    public async Task ProcessRefund_CashPayoutShiftContextMismatch_RejectsCrossBranchAndMismatchedTerminal()
    {
        var shiftRepo = new FakeShiftRepository();
        var branch1 = new BranchId(Guid.NewGuid());
        var branch2 = new BranchId(Guid.NewGuid());
        var warehouseId = WarehouseId.New();
        var terminal1 = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var terminal2 = new Clovent.MasterData.Terminals.TerminalId(Guid.NewGuid());
        var cashierId = new Clovent.Identity.Users.UserId(Guid.NewGuid());

        // Open shift in branch2 on terminal2
        var foreignShift = Clovent.Restaurant.Shifts.Shift.Open(2001, branch2, warehouseId, terminal2, cashierId, "Cashier", 2000m);
        await shiftRepo.AddAsync(foreignShift);

        var order = Order.Create(OrderType.TakeAway, warehouseId);
        await _orderRepo.AddAsync(order);
        var line1 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 16m, false);
        line1.SetTaxSnapshot("Taxable", "PRA", "PK-PRA-16", 500m, 0m, 80m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line1.Id);
        await _orderLineRepo.AddAsync(line1);
        var payment = Payment.Create(order.Id, _cashMethod.Id, 580m, null);
        order.RecordPayment(payment.Id);
        await _paymentRepo.AddAsync(payment);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            shiftRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        // Attempt to redirect cash payout to foreign branch's shift
        var crossBranchCmd = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Cross-branch redirect attempt",
            RefundSettlementMethod.CashPayout,
            "IDEMP-CROSS-BRANCH",
            cashierId.Value,
            "Cashier",
            BranchId: branch1.Value,
            ShiftId: foreignShift.Id.Value);

        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, crossBranchCmd, CancellationToken.None));
        Assert.Contains("branch", ex.Message, StringComparison.OrdinalIgnoreCase);

        // Open shift in branch1 on terminal2, but request specifies terminal1
        var sameBranchOtherTerminalShift = Clovent.Restaurant.Shifts.Shift.Open(2002, branch1, warehouseId, terminal2, cashierId, "Cashier", 2000m);
        await shiftRepo.AddAsync(sameBranchOtherTerminalShift);

        var mismatchedTerminalCmd = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Mismatched terminal attempt",
            RefundSettlementMethod.CashPayout,
            "IDEMP-MISMATCH-TERMINAL",
            cashierId.Value,
            "Cashier",
            BranchId: branch1.Value,
            ShiftId: sameBranchOtherTerminalShift.Id.Value,
            TerminalId: terminal1.Value);

        var termEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, mismatchedTerminalCmd, CancellationToken.None));
        Assert.Contains("terminal", termEx.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessRefund_CashPayoutOnSplitOrder_EnforcesCashOnlyCapViaPaymentMethodRepository()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 1000m, 0m, false);
        line.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 2000m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        var creditMethod = PaymentMethod.Create(PaymentMethodName.Create("On Account"));
        var paymentMethodRepo = new StubPaymentMethodRepository([cashMethod, creditMethod]);

        // Split payment: 500 Cash + 1500 On Account = 2000 total
        var cashPay = Payment.Create(order.Id, cashMethod.Id, 500m, null);
        var creditPay = Payment.Create(order.Id, creditMethod.Id, 1500m, null);
        order.RecordPayment(cashPay.Id);
        order.RecordPayment(creditPay.Id);
        await _paymentRepo.AddAsync(cashPay);
        await _paymentRepo.AddAsync(creditPay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        // Attempting to refund 1 unit (1000 PKR) as CashPayout must fail because only 500 PKR was paid in Cash
        var ex = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m)],
                "Exceeds cash tender",
                RefundSettlementMethod.CashPayout,
                "IDEMP-SPLIT-CASH-CAP",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));

        Assert.Contains("exceeds remaining eligible cash paid", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessRefund_CashPayoutWithMissingOrUnconfiguredPaymentMethodDependency_FailsClosedAndCannotBypassCashCap()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 1000m, 0m, false);
        line.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 1000m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var creditMethod = PaymentMethod.Create(PaymentMethodName.Create("On Account"));
        var creditPay = Payment.Create(order.Id, creditMethod.Id, 1000m, null);
        order.RecordPayment(creditPay.Id);
        await _paymentRepo.AddAsync(creditPay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        // 1. Missing IPaymentMethodRepository dependency (null) -> must fail closed, never treat credit payment as cash
        var handlerWithNullRepo = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: null, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var nullRepoEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handlerWithNullRepo, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m)],
                "Attempt cash refund with null paymentMethodRepository",
                RefundSettlementMethod.CashPayout,
                "IDEMP-FAIL-CLOSED-NULL-PM-REPO",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
        Assert.Contains("failed closed", nullRepoEx.Message, StringComparison.OrdinalIgnoreCase);

        // 2. IPaymentMethodRepository with no 'Cash' method configured -> must fail closed
        var handlerWithoutCashMethod = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: new StubPaymentMethodRepository([creditMethod]), featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var noCashMethodEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handlerWithoutCashMethod, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m)],
                "Attempt cash refund without Cash payment method configured",
                RefundSettlementMethod.CashPayout,
                "IDEMP-FAIL-CLOSED-NO-CASH-PM",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
        Assert.Contains("failed closed", noCashMethodEx.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await _refundRepo.GetAllAsync());
    }

    [Fact]
    public async Task ProcessRefund_ExternalCardRefundOnSplitOrder_EnforcesCardOnlyCapAndRejectsShiftingCashCapacityToCard()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        // Line 1 (Taxable 16%): 2 units @ 2000 = 4000 gross, 400 discount, 3600 base, 576 tax = 4176 net (2088 per unit)
        var line1 = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 2000m, 16m, false);
        line1.SetTaxSnapshot("Taxable", "PRA", "PK-PRA-16", 3600m, 400m, 576m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line1.Id);
        await _orderLineRepo.AddAsync(line1);

        // Line 2 (OutOfScope 0%): 2 units @ 340 = 680 gross, 68 discount, 612 base, 0 tax = 612 net (306 per unit)
        var line2 = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 340m, 0m, false);
        line2.SetTaxSnapshot("OutOfScope", "FBR", "PK-EXEMPT", 612m, 68m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line2.Id);
        await _orderLineRepo.AddAsync(line2);

        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        var cardMethod = PaymentMethod.Create(PaymentMethodName.Create("Card"));
        var paymentMethodRepo = new StubPaymentMethodRepository([cashMethod, cardMethod]);

        // Split tender: 2,394.00 Cash + 2,394.00 Card = 4,788.00 Total
        var cashPay = Payment.Create(order.Id, cashMethod.Id, 2394m, null);
        var cardPay = Payment.Create(order.Id, cardMethod.Id, 2394m, null);
        order.RecordPayment(cashPay.Id);
        order.RecordPayment(cardPay.Id);
        await _paymentRepo.AddAsync(cashPay);
        await _paymentRepo.AddAsync(cardPay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var cashierId = Guid.NewGuid();

        // 1. First partial refund: 1x Line 1 (2,088.00) via CashPayout -> succeeds (leaves 306.00 Cash capacity and 2,394.00 Card capacity)
        var cashRefund1 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m)],
            "Partial return 1x taxable item in cash",
            RefundSettlementMethod.CashPayout,
            "IDEMP-SPLIT-CASH-2088",
            cashierId,
            "Cashier"), CancellationToken.None);
        Assert.Equal(2088.00m, cashRefund1.GrandTotalRefunded);

        // 2. Attempting to refund all remaining items (1x Line 1 + 2x Line 2 = 2,700.00) via ExternalCardRefund MUST FAIL
        // because only 2,394.00 was paid by Card (cannot silently shift 306.00 of refundable Cash capacity to Card).
        var overCardEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [
                    new RefundItemRequest(line1.Id.Value, 1m),
                    new RefundItemRequest(line2.Id.Value, 2m)
                ],
                "Attempt to shift 306 cash capacity onto external card refund",
                RefundSettlementMethod.ExternalCardRefund,
                "IDEMP-SPLIT-CARD-OVER-2700",
                cashierId,
                "Cashier"), CancellationToken.None));
        Assert.Contains("exceeds remaining eligible card paid", overCardEx.Message, StringComparison.OrdinalIgnoreCase);

        // 3. Refunding 1x Line 1 + 1x Line 2 (2,088.00 + 306.00 = 2,394.00) via ExternalCardRefund succeeds
        var cardRefund = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [
                new RefundItemRequest(line1.Id.Value, 1m),
                new RefundItemRequest(line2.Id.Value, 1m)
            ],
            "Card-capped refund matching original 2,394.00 card tender",
            RefundSettlementMethod.ExternalCardRefund,
            "IDEMP-SPLIT-CARD-EXACT-2394",
            cashierId,
            "Cashier",
            SettlementReference: "EXT-CARD-REF-001"), CancellationToken.None);
        Assert.Equal(2394.00m, cardRefund.GrandTotalRefunded);

        // 4. Refunding the final 1x Line 2 (306.00) via CashPayout consumes the exact remaining 306.00 Cash capacity
        var cashRefund2 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line2.Id.Value, 1m)],
            "Remaining cash refund consuming 306.00 cash capacity",
            RefundSettlementMethod.CashPayout,
            "IDEMP-SPLIT-CASH-306",
            cashierId,
            "Cashier"), CancellationToken.None);
        Assert.Equal(306.00m, cashRefund2.GrandTotalRefunded);

        var allRefunds = await _refundRepo.GetByOrderIdAsync(order.Id);
        Assert.Equal(3, allRefunds.Count);
        Assert.Equal(2394.00m, allRefunds.Where(r => r.SettlementMethod == RefundSettlementMethod.CashPayout).Sum(r => r.GrandTotalRefunded));
        Assert.Equal(2394.00m, allRefunds.Where(r => r.SettlementMethod == RefundSettlementMethod.ExternalCardRefund).Sum(r => r.GrandTotalRefunded));
    }


    [Fact]
    public async Task ProcessRefund_ExternalCardRefund_SupportsCreditCardPaymentMethod()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 1500m, 0m, false);
        line.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 1500m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var creditCardMethod = PaymentMethod.Create(PaymentMethodName.Create("Credit Card"));
        var paymentMethodRepo = new StubPaymentMethodRepository([creditCardMethod]);

        var cardPay = Payment.Create(order.Id, creditCardMethod.Id, 1500m, null);
        order.RecordPayment(cardPay.Id);
        await _paymentRepo.AddAsync(cardPay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var refundResult = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m)],
            "Customer return via Credit Card",
            RefundSettlementMethod.ExternalCardRefund,
            "IDEMP-CREDIT-CARD-REFUND-1",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);

        Assert.NotNull(refundResult);
        Assert.Equal(1500m, refundResult.GrandTotalRefunded);
        Assert.Equal("ExternalCardRefund", refundResult.SettlementMethod);
    }

    [Fact]
    public async Task ProcessRefund_ExternalCardRefund_SupportsDebitCardMixedTendersVoidedPaymentsAndEnforcesCumulativeCap()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        // 4 lines: 1x500, 1x500, 1x400, 1x600 => Total 2000
        var line1 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
        line1.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 500m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        var line2 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
        line2.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 500m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        var line3 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 400m, 0m, false);
        line3.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 400m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        var line4 = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 600m, 0m, false);
        line4.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 600m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        foreach (var l in new[] { line1, line2, line3, line4 })
        {
            order.AddOrderLine(l.Id);
            await _orderLineRepo.AddAsync(l);
        }

        var cashMethod = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        var creditCardMethod = PaymentMethod.Create(PaymentMethodName.Create("Credit Card"));
        var debitCardMethod = PaymentMethod.Create(PaymentMethodName.Create("  debit card "));
        var paymentMethodRepo = new StubPaymentMethodRepository([cashMethod, creditCardMethod, debitCardMethod]);

        // Active split: Cash 1000 + Credit Card 500 + Debit Card 500 = 2000 (card cap = 1000)
        // Plus one VOIDED Debit Card payment of 1000 that MUST NOT count toward card cap.
        var cashPay = Payment.Create(order.Id, cashMethod.Id, 1000m, null);
        var creditPay = Payment.Create(order.Id, creditCardMethod.Id, 500m, null);
        var debitPay = Payment.Create(order.Id, debitCardMethod.Id, 500m, null);
        var voidedDebitPay = Payment.Create(order.Id, debitCardMethod.Id, 1000m, null);
        voidedDebitPay.Void();

        foreach (var p in new[] { cashPay, creditPay, debitPay, voidedDebitPay })
        {
            order.RecordPayment(p.Id);
            await _paymentRepo.AddAsync(p);
        }

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        // 1. First partial ExternalCardRefund: 600 (leaves 400 card capacity)
        var r1 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line4.Id.Value, 1m)],
            "Partial debit/credit card return",
            RefundSettlementMethod.ExternalCardRefund,
            "IDEMP-DEBIT-MIXED-1",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);
        Assert.Equal(600m, r1.GrandTotalRefunded);

        // 2. Attempting 500 ExternalCardRefund MUST FAIL (remaining card cap is 400; cash 1000 and voided 1000 cannot fund card refund)
        var capEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line1.Id.Value, 1m)],
                "Exceed remaining card cap",
                RefundSettlementMethod.ExternalCardRefund,
                "IDEMP-DEBIT-MIXED-OVER",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
        Assert.Contains("exceeds remaining eligible card paid", capEx.Message, StringComparison.OrdinalIgnoreCase);

        // 3. Exact remaining card capacity (400) succeeds
        var r2 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line3.Id.Value, 1m)],
            "Exact remaining card capacity",
            RefundSettlementMethod.ExternalCardRefund,
            "IDEMP-DEBIT-MIXED-2",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);
        Assert.Equal(400m, r2.GrandTotalRefunded);

        // 4. Subsequent ExternalCardRefund (500) fails (0 card cap left)
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line2.Id.Value, 1m)],
                "Zero card capacity remaining",
                RefundSettlementMethod.ExternalCardRefund,
                "IDEMP-DEBIT-MIXED-3",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));

        // 5. CashPayout for line 1 + line 2 (1000) succeeds against original Cash tender
        var r3 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m), new RefundItemRequest(line2.Id.Value, 1m)],
            "Remaining cash items",
            RefundSettlementMethod.CashPayout,
            "IDEMP-DEBIT-MIXED-4",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);
        Assert.Equal(1000m, r3.GrandTotalRefunded);
    }

    [Fact]
    public async Task ProcessRefund_IdempotencyConflict_DifferingDisposition_ThrowsConflict()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 2m, 500m, 0m, false);
        line.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 1000m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var pay = Payment.Create(order.Id, _cashMethod.Id, 1000m, null);
        order.RecordPayment(pay.Id);
        await _paymentRepo.AddAsync(pay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateHandler();

        await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 1m, InventoryDisposition.Restock)],
            "Initial restock refund",
            RefundSettlementMethod.CashPayout,
            "IDEMP-DISP-CONFLICT-1",
            Guid.NewGuid(),
            "Cashier"), CancellationToken.None);

        // Retry same key, order, line, and quantity, but differing InventoryDisposition
        await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handler, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m, InventoryDisposition.DamagedDiscard)],
                "Conflicting disposition",
                RefundSettlementMethod.CashPayout,
                "IDEMP-DISP-CONFLICT-1",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
    }

    [Fact]
    public async Task ProcessRefund_ExternalCardRefundWithMissingOrUnconfiguredPaymentMethodDependency_FailsClosedAndCannotBypassCardCap()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 1000m, 0m, false);
        line.SetTaxSnapshot("Exempt", "FBR", "PK-EXEMPT", 1000m, 0m, 0m, "CBOS-TaxPolicy-NetOfDiscount-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var cashPay = Payment.Create(order.Id, _cashMethod.Id, 1000m, null);
        order.RecordPayment(cashPay.Id);
        await _paymentRepo.AddAsync(cashPay);
        order.AssignDailySalesNumber(1);
        order.Complete();

        var handlerWithNullRepo = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            _mediator,
            _unitOfWork,
            paymentMethodRepository: null, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var nullRepoEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handlerWithNullRepo, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m)],
                "Attempt card refund with null paymentMethodRepository",
                RefundSettlementMethod.ExternalCardRefund,
                "IDEMP-FAIL-CLOSED-NULL-CARD-REPO",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
        Assert.Contains("failed closed", nullRepoEx.Message, StringComparison.OrdinalIgnoreCase);

        var handlerWithoutCardMethod = CreateHandler(); // Only has _cashMethod configured
        var noCardMethodEx = await Assert.ThrowsAsync<RestaurantDomainException>(() =>
            HandleAuthorizedAsync(handlerWithoutCardMethod, new ProcessRefundCommand(
                order.Id.Value,
                [new RefundItemRequest(line.Id.Value, 1m)],
                "Attempt card refund without Card payment method configured",
                RefundSettlementMethod.ExternalCardRefund,
                "IDEMP-FAIL-CLOSED-NO-CARD-PM",
                Guid.NewGuid(),
                "Cashier"), CancellationToken.None));
        Assert.Contains("failed closed", noCardMethodEx.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await _refundRepo.GetAllAsync());
    }

    [Fact]
    public async Task ProcessRefund_ConcurrentOutboxProcessingAndRetry_MaintainsAtomicPersistenceAndExactlyOnceStockEffect()
    {
        var (order, line1, _, _) = await CreateCompletedOrderWithLinesAsync();
        var outboxRepo = new StubOutboxRepository();
        var recordedInventoryTx = new List<Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto>();
        var stockReceiveCalls = 0;
        var syncLock = new object();

        var mediator = new FakeMediator(req =>
        {
            if (req is Clovent.Inventory.Application.Transactions.Queries.ListInventoryTransactionsByReferenceQuery query)
            {
                lock (syncLock)
                {
                    var matches = recordedInventoryTx
                        .Where(t => t.ReferenceType == query.ReferenceType && t.ReferenceId == query.ReferenceId)
                        .ToList();
                    return Task.FromResult<object?>((IReadOnlyCollection<Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto>)matches);
                }
            }

            if (req is Clovent.Inventory.Application.WarehouseStocks.Commands.OpenOrReceiveStockCommand receiveCmd)
            {
                lock (syncLock)
                {
                    stockReceiveCalls++;
                    recordedInventoryTx.Add(new Clovent.Inventory.Application.Transactions.Dtos.InventoryTransactionDto(
                        Guid.NewGuid(),
                        receiveCmd.WarehouseId,
                        receiveCmd.ProductVariantId,
                        nameof(Clovent.Inventory.Transactions.InventoryTransactionType.Receipt),
                        receiveCmd.Quantity,
                        receiveCmd.ReferenceType,
                        receiveCmd.ReferenceId,
                        receiveCmd.Notes,
                        DateTimeOffset.UtcNow));

                    return Task.FromResult<object?>(new Clovent.Inventory.Application.WarehouseStocks.Dtos.WarehouseStockDto(
                        Guid.NewGuid(),
                        receiveCmd.WarehouseId,
                        receiveCmd.ProductVariantId,
                        receiveCmd.Quantity,
                        0m,
                        receiveCmd.Quantity,
                        0m,
                        0m,
                        false,
                        DateTimeOffset.UtcNow,
                        DateTimeOffset.UtcNow));
                }
            }

            return Task.FromResult<object?>(null);
        });

        var handler = new ProcessRefundCommandHandler(
            _refundRepo,
            _orderRepo,
            _orderLineRepo,
            _paymentRepo,
            _customerRepo,
            _customerLedgerRepo,
            _activityLogRepo,
            mediator,
            _unitOfWork,
            outboxRepository: outboxRepo,
            paymentMethodRepository: _paymentMethodRepo, featureAuthorizationPolicy: _authorization, executionContextAccessor: _authorization.Context, approvalTokens: _authorization.Tokens);

        var cmd = new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line1.Id.Value, 1m, InventoryDisposition.Restock)],
            "Concurrent outbox and retry verification",
            RefundSettlementMethod.CashPayout,
            "IDEMP-CONCURRENT-OUTBOX-RETRY",
            Guid.NewGuid(),
            "Cashier");

        // 1. Process refund: commits Refund + OutboxMessage atomically in same unit of work
        var refundDto = await HandleAuthorizedAsync(handler, cmd, CancellationToken.None);
        Assert.NotNull(refundDto);

        // Verify outbox message was persisted immediately (not delayed by any artificial grace period)
        var outboxMsg = Assert.Single(outboxRepo.Messages);
        Assert.Equal($"RESTOCK-{refundDto.RefundId:N}", outboxMsg.IdempotencyKey);
        Assert.True(outboxMsg.AvailableAtUtc <= DateTimeOffset.UtcNow + TimeSpan.FromSeconds(2),
            "OutboxMessage must be available immediately without artificial delay.");

        // 2. Simulate concurrent background OutboxProcessor processing the message while an inline command retry arrives
        var outboxHandler = new Clovent.Restaurant.Application.Outbox.Handlers.InventoryPostingOutboxHandler(
            mediator,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Clovent.Restaurant.Application.Outbox.Handlers.InventoryPostingOutboxHandler>.Instance);

        var taskOutboxWorker = Task.Run(async () =>
        {
            await outboxHandler.HandleAsync(outboxMsg, CancellationToken.None);
        });

        var taskRetryCommand = Task.Run(async () =>
        {
            return await HandleAuthorizedAsync(handler, cmd, CancellationToken.None);
        });

        await Task.WhenAll(taskOutboxWorker, taskRetryCommand);
        var retryDto = await taskRetryCommand;

        // 3. Exactly-once assertions:
        // - Both calls returned the same refund DTO
        Assert.Equal(refundDto.RefundId, retryDto.RefundId);
        // - Stock receive was invoked strictly once despite concurrent outbox processing and command retry
        Assert.Equal(1, stockReceiveCalls);
        // - Single recorded inventory receipt transaction
        Assert.Single(recordedInventoryTx);
    }

    private sealed class StubFeatureAuthorizationPolicy(HashSet<(Guid UserId, string Code)> grants)
        : Clovent.Identity.Application.Authorization.IFeatureAuthorizationPolicy
    {
        public Task<bool> CanAccessMenuAsync(Guid userId, string menuCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, menuCode)));

        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, featureCode)));
    }

    private sealed class ThrowingUnitOfWork(Exception exception) : Clovent.Restaurant.Application.IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromException(exception);
    }

    private sealed class StubPaymentMethodRepository(IEnumerable<PaymentMethod> methods) : IPaymentMethodRepository
    {
        private readonly List<PaymentMethod> _methods = methods.ToList();

        public Task<PaymentMethod?> GetByIdAsync(PaymentMethodId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_methods.FirstOrDefault(m => m.Id == id));

        public Task<IReadOnlyCollection<PaymentMethod>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<PaymentMethod>>(_methods);

        public Task AddAsync(PaymentMethod paymentMethod, CancellationToken cancellationToken = default)
        {
            _methods.Add(paymentMethod);
            return Task.CompletedTask;
        }
    }

    private sealed class StubOutboxRepository : Clovent.Restaurant.Outbox.IOutboxRepository
    {
        public List<Clovent.Restaurant.Outbox.OutboxMessage> Messages { get; } = [];

        public Task AddAsync(Clovent.Restaurant.Outbox.OutboxMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<Clovent.Restaurant.Outbox.OutboxMessage> messages, CancellationToken cancellationToken = default)
        {
            Messages.AddRange(messages);
            return Task.CompletedTask;
        }

        public Task<Clovent.Restaurant.Outbox.OutboxMessage?> GetByIdAsync(Clovent.Restaurant.Outbox.OutboxMessageId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.FirstOrDefault(m => m.Id == id));

        public Task<Clovent.Restaurant.Outbox.OutboxMessage?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Messages.FirstOrDefault(m => m.IdempotencyKey == idempotencyKey));

        public Task<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>> ClaimMessagesAsync(int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>>([]);

        public Task UpdateAsync(Clovent.Restaurant.Outbox.OutboxMessage message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>> GetStaleProcessingMessagesAsync(TimeSpan staleThreshold, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>>([]);

        public Task<Clovent.Restaurant.Outbox.OutboxStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new Clovent.Restaurant.Outbox.OutboxStatistics(0, 0, 0, 0, 0, 0, null, new Dictionary<string, int>()));

        public Task<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>> GetDeadLetterAndFailedMessagesAsync(int maxCount = 50, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>>([]);

        public Task<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>> GetUncompletedMessagesByTypeAsync(string messageType, int maxCount = 100, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Clovent.Restaurant.Outbox.OutboxMessage>>(Messages.Where(m => m.MessageType == messageType && m.Status != Clovent.Restaurant.Outbox.OutboxMessageStatus.Completed).ToList());
    }

    [Fact]
    public async Task ProcessRefund_MidpointFractionalCashRefundInTwoHalves_FinalPartialAbsorbsResidualWithoutExceedingPaidCash()
    {
        var order = Order.Create(OrderType.TakeAway, WarehouseId.New());
        await _orderRepo.AddAsync(order);

        // 1 unit @ 10.05 = 10.05 paid cash
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 10.05m, 0m, false);
        line.SetTaxSnapshot("Exempt", "PRA", "PK-EXEMPT", 10.05m, 0m, 0m, "1.3.0-AwayFromZero-v1");
        order.AddOrderLine(line.Id);
        await _orderLineRepo.AddAsync(line);

        var payment = Payment.Create(order.Id, _cashMethod.Id, 10.05m, null);
        order.RecordPayment(payment.Id);
        await _paymentRepo.AddAsync(payment);

        order.AssignDailySalesNumber(1);
        order.Complete();

        var handler = CreateHandler();
        var cashierId = Guid.NewGuid();

        var r1 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 0.5m, InventoryDisposition.Restock)],
            "Partial half 1",
            RefundSettlementMethod.CashPayout,
            "IDEM-FRAC-1",
            cashierId,
            "Cashier"), CancellationToken.None);

        var r2 = await HandleAuthorizedAsync(handler, new ProcessRefundCommand(
            order.Id.Value,
            [new RefundItemRequest(line.Id.Value, 0.5m, InventoryDisposition.Restock)],
            "Partial half 2",
            RefundSettlementMethod.CashPayout,
            "IDEM-FRAC-2",
            cashierId,
            "Cashier"), CancellationToken.None);

        Assert.Equal(5.03m, r1.GrandTotalRefunded);
        Assert.Equal(5.02m, r2.GrandTotalRefunded);
        Assert.Equal(10.05m, r1.SubtotalRefunded + r2.SubtotalRefunded);
        Assert.Equal(10.05m, r1.GrandTotalRefunded + r2.GrandTotalRefunded);
    }
}
