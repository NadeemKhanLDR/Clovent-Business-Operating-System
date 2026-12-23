using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Discounts.Dtos;
using Clovent.Restaurant.Application.OrderLines.Dtos;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Discounts;
using Clovent.Restaurant.OrderLines;
using Clovent.Restaurant.Payments;

namespace Clovent.Restaurant.Application.OrderLines.Commands;

/// <summary>Resolve the authorized employee from the host session, never from command input.</summary>
public interface ILineChangeOperator
{
    /// <summary>Returns the current employee identity or throws when access is denied.</summary>
    Task<string> RequireVoidPermissionAsync(CancellationToken cancellationToken);
}

/// <summary>Shared checks and audit staging in the command's unit of work.</summary>
internal sealed class LineChangeGuard(IPaymentRepository payments, IActivityLogEntryRepository audit,
    IDiscountRepository discounts, IOrderLineRepository lines, ILineChangeOperator? currentOperator = null)
{
    public async Task<string> AuthorizeAsync(OrderLine line, CancellationToken token)
    {
        if (currentOperator is null)
            throw new UnauthorizedAccessException("A signed-in POS operator is required.");
        var employee = await currentOperator.RequireVoidPermissionAsync(token);
        if (string.IsNullOrWhiteSpace(employee))
            throw new UnauthorizedAccessException("An identified POS operator is required.");
        if ((await payments.GetByOrderIdAsync(line.OrderId, token)).Any(p => !p.IsVoided))
            throw new InvalidOperationException("This order has a payment. Use the payment correction workflow.");
        var applied = await discounts.GetByOrderIdAsync(line.OrderId, token);
        if (applied.Count > 0)
        {
            // Reuse the billing rules before mutating any tracked entity.
            var remaining = (await lines.GetByOrderIdAsync(line.OrderId, token))
                .Where(item => item.Id != line.Id).Select(OrderLineDto.FromDomain).ToArray();
            _ = OrderTotalsCalculator.Calculate(remaining, applied.Select(DiscountDto.FromDomain).ToArray(), [], []);
        }
        return employee;
    }

    public Task RecordAsync(OrderLine line, string employee, string action, string reason, CancellationToken token)
    {
        var details = FormattableString.Invariant(
            $"Order {line.OrderId.Value} | Line {line.Id.Value} | Variant {line.ProductVariantId.Value} | Quantity {line.Quantity} | Amount {line.LineTotal} | {reason}");
        if (details.Length > 1000)
            throw new ArgumentException("Shorten the remarks to fit the audit record.");
        return audit.AddAsync(ActivityLogEntry.Record(action, details, employee, Environment.MachineName), token);
    }
}
