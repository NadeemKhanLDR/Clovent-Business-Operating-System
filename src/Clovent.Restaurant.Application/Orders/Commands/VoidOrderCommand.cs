using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.KitchenTickets;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Tables;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.PaymentMethods;
using MediatR;

namespace Clovent.Restaurant.Application.Orders.Commands;

/// <summary>Voids an order. For a seated dine-in order, also vacates its table.</summary>
public sealed record VoidOrderCommand(Guid OrderId, string Reason) : IRequest<OrderDto>;

/// <summary>Handles <see cref="VoidOrderCommand"/>.</summary>
public sealed class VoidOrderCommandHandler(
    IOrderRepository orderRepository,
    ITableRepository tableRepository,
    IPaymentRepository paymentRepository,
    ICustomerRepository customerRepository,
    ICustomerLedgerEntryRepository ledgerRepository,
    IPaymentMethodRepository paymentMethodRepository,
    Clovent.Restaurant.Customers.ICustomerPaymentAllocationRepository? allocationRepository = null,
    IKitchenTicketRepository? kitchenTicketRepository = null)
    : IRequestHandler<VoidOrderCommand, OrderDto>
{
    /// <inheritdoc/>
    public async Task<OrderDto> Handle(VoidOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(new OrderId(request.OrderId), cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        order.Void(request.Reason);

        if (kitchenTicketRepository is not null)
        {
            var tickets = await kitchenTicketRepository.GetByOrderIdAsync(order.Id, cancellationToken);
            foreach (var ticket in tickets.Where(t => t.Status is not (KitchenTicketStatus.Served or KitchenTicketStatus.Cancelled)))
            {
                ticket.Cancel();
            }
        }

        var payments = await paymentRepository.GetByOrderIdAsync(order.Id, cancellationToken);
        foreach (var payment in payments.Where(p => !p.IsVoided))
        {
            var paymentMethod = await paymentMethodRepository.GetByIdAsync(payment.PaymentMethodId, cancellationToken);
            if (paymentMethod is not null)
            {
                var methodName = paymentMethod.Name.Value;
                var isCredit = string.Equals(methodName, "On Account", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(methodName, "Customer Account", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(methodName, "Credit", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(methodName, "Customer Credit", StringComparison.OrdinalIgnoreCase);
                var isAdvance = string.Equals(methodName, "Customer Advance", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(methodName, "Advance", StringComparison.OrdinalIgnoreCase);

                if ((isCredit || isAdvance) && order.CustomerId is { } customerId)
                {
                    var customer = await customerRepository.GetByIdAsync(customerId, cancellationToken);
                    if (customer is not null)
                    {
                        customer.AdjustBalance(-payment.Amount);
                        await customerRepository.UpdateAsync(customer, cancellationToken);

                        var ledgerEntry = CustomerLedgerEntry.Create(
                            customer.Id,
                            $"VOID-ORD-{order.Id.Value}",
                            $"Void Order Reversal ({order.OrderNumber.Value})",
                            0m,
                            payment.Amount,
                            customer.OutstandingBalance);
                        await ledgerRepository.AddAsync(ledgerEntry, cancellationToken);
                    }
                }
            }
            payment.Void();
        }

        if (allocationRepository is not null)
        {
            var allocations = await allocationRepository.GetByOrderIdAsync(order.Id, cancellationToken);
            foreach (var alloc in allocations)
            {
                await allocationRepository.RemoveAsync(alloc, cancellationToken);
            }
        }

        if (order.TableId is { } tableId)
        {
            var activeOrders = await orderRepository.GetOpenOrHeldByTableIdAsync(tableId, cancellationToken);
            if (!activeOrders.Any(o => o.Id != order.Id))
            {
                var table = await tableRepository.GetByIdAsync(tableId, cancellationToken);
                table?.Vacate();
            }
        }

        return OrderDto.FromDomain(order);
    }
}
