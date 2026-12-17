using Clovent.Catalog.Variants;
using Clovent.Identity.Branches;
using Clovent.Identity.Users;
using Clovent.MasterData.Terminals;
using Clovent.MasterData.Warehouses;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Customers;
using Clovent.Domain;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Clovent.Restaurant.Shifts;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Payments;

public sealed class PaymentShiftEnforcementTests
{
    [Fact]
    public async Task RecordPayment_WithShiftRepository_RejectsNullOrClosedShift_AndAcceptsOpenShift()
    {
        var orderRepo = new FakeOrderRepository();
        var paymentRepo = new FakePaymentRepository();
        var customerRepo = new FakeCustomerRepository();
        var ledgerRepo = new FakeCustomerLedgerEntryRepository();
        var methodRepo = new FakePaymentMethodRepository();
        var lineRepo = new FakeOrderLineRepository();
        var shiftRepo = new FakeShiftRepository();

        var cash = PaymentMethod.Create(PaymentMethodName.Create("Cash"));
        methodRepo.Add(cash);

        var warehouseId = WarehouseId.New();
        var order = Order.Create(OrderType.TakeAway, warehouseId);
        var line = OrderLine.Create(order.Id, ProductVariantId.New(), 1m, 500m, 0m, false);
        order.AddOrderLine(line.Id);
        lineRepo.Add(line);
        orderRepo.Add(order);

        var openShift = Shift.Open(1, BranchId.New(), warehouseId, TerminalId.New(), UserId.New(), "Cashier", 1000m);
        await shiftRepo.AddAsync(openShift);

        var closedShift = Shift.Open(2, BranchId.New(), warehouseId, TerminalId.New(), UserId.New(), "Cashier", 1000m);
        closedShift.Close(1000m, 1000m, "Done");
        await shiftRepo.AddAsync(closedShift);

        var handler = new RecordPaymentCommandHandler(
            orderRepo, paymentRepo, customerRepo, ledgerRepo, methodRepo,
            lineRepo, new FakeDiscountRepository(), new FakeServiceChargeRepository(),
            shiftRepository: shiftRepo);

        // 1. Null ShiftId must be rejected
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RecordPaymentCommand(order.Id.Value, cash.Id.Value, 500m, ShiftId: null), CancellationToken.None));

        // 2. Closed ShiftId must be rejected
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RecordPaymentCommand(order.Id.Value, cash.Id.Value, 500m, ShiftId: closedShift.Id.Value), CancellationToken.None));

        // 3. Open ShiftId succeeds and records ShiftId + idempotency prevents duplicate
        var key = $"shift-test-{Guid.NewGuid():N}";
        var first = await handler.Handle(new RecordPaymentCommand(order.Id.Value, cash.Id.Value, 500m, ShiftId: openShift.Id.Value, IdempotencyKey: key), CancellationToken.None);
        var retry = await handler.Handle(new RecordPaymentCommand(order.Id.Value, cash.Id.Value, 500m, ShiftId: openShift.Id.Value, IdempotencyKey: key), CancellationToken.None);

        Assert.Equal(openShift.Id.Value, first.ShiftId);
        Assert.Equal(first.PaymentId, retry.PaymentId);
    }

    [Fact]
    public async Task RecordCustomerPayment_WithShiftRepository_RejectsNullShiftForCash_AndClosedShift()
    {
        var customerRepo = new FakeCustomerRepository();
        var ledgerRepo = new FakeCustomerLedgerEntryRepository();
        var shiftRepo = new FakeShiftRepository();

        var createCustomerHandler = new CreateCustomerCommandHandler(customerRepo, ledgerRepo);
        var createdCustomer = await createCustomerHandler.Handle(
            new CreateCustomerCommand("C101", "Test Customer", "03001234567", "QA address", null, 1000m, 5000m, null, IsCreditAllowed: true),
            CancellationToken.None);

        var closedShift = Shift.Open(3, BranchId.New(), WarehouseId.New(), TerminalId.New(), UserId.New(), "Cashier", 500m);
        closedShift.Close(500m, 500m, "Closed");
        await shiftRepo.AddAsync(closedShift);

        var handler = new RecordCustomerPaymentCommandHandler(customerRepo, ledgerRepo, shiftRepository: shiftRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RecordCustomerPaymentCommand(createdCustomer.CustomerId, 200m, "Cash", ShiftId: null), CancellationToken.None));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new RecordCustomerPaymentCommand(createdCustomer.CustomerId, 200m, "Cash", ShiftId: closedShift.Id.Value), CancellationToken.None));
    }
}
