using Clovent.Restaurant.Application.Security;
using Clovent.Restaurant.Application.Payments.Dtos;
using Clovent.Restaurant.Payments;
using Clovent.Restaurant.Orders;
using Clovent.Restaurant.Customers;
using Clovent.Restaurant.PaymentMethods;
using MediatR;

namespace Clovent.Restaurant.Application.Payments.Commands;

/// <summary>Voids a payment recorded in error. One-way - a correction is a new payment, not an unvoid.</summary>
public sealed record VoidPaymentCommand(Guid PaymentId) : IRequest<PaymentDto>;

/// <summary>Handles <see cref="VoidPaymentCommand"/>.</summary>
public sealed class VoidPaymentCommandHandler(
    IPaymentRepository repository,
    IOrderRepository orderRepository,
    ICustomerRepository customerRepository,
    ICustomerLedgerEntryRepository ledgerRepository,
    IPaymentMethodRepository paymentMethodRepository,
    IFinancialCompanyScope? companyScope = null) : IRequestHandler<VoidPaymentCommand, PaymentDto>
{
    /// <inheritdoc/>
    public async Task<PaymentDto> Handle(VoidPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await repository.GetByIdAsync(new PaymentId(request.PaymentId), cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        if (companyScope is not null)
            await companyScope.AuthorizeOrderAsync(payment.OrderId.Value, null, cancellationToken);

        if (payment.IsVoided)
        {
            throw new InvalidOperationException("Payment is already voided.");
        }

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

            if (isCredit || isAdvance)
            {
                var order = await orderRepository.GetByIdAsync(payment.OrderId, cancellationToken);
                if (order?.CustomerId is { } customerId)
                {
                    var customer = await customerRepository.GetByIdAsync(customerId, cancellationToken);
                    if (customer is not null)
                    {
                        customer.AdjustBalance(-payment.Amount);
                        await customerRepository.UpdateAsync(customer, cancellationToken);

                        var description = isAdvance
                            ? $"Void Customer Advance ({order.OrderNumber.Value})"
                            : $"Void Credit Sale ({order.OrderNumber.Value})";
                        var ledgerEntry = CustomerLedgerEntry.Create(
                            customer.Id,
                            $"VOID-{payment.Id.Value}",
                            description,
                            0m,
                            payment.Amount,
                            customer.OutstandingBalance);
                        await ledgerRepository.AddAsync(ledgerEntry, cancellationToken);
                    }
                }
            }
        }

        payment.Void();
        return PaymentDto.FromDomain(payment);
    }
}
