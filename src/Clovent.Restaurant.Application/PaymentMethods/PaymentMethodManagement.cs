using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.PaymentMethods;

namespace Clovent.Restaurant.Application.PaymentMethods;

/// <summary>Authorization for payment method maintenance in the current operator session.</summary>
public interface IPaymentMethodManagementAccess
{
    /// <summary>Checks access in the current operator session.</summary>
    Task<bool> CanAsync(string operation, CancellationToken cancellationToken);

    /// <summary>Requires a payment method feature permission.</summary>
    Task DemandAsync(string operation, CancellationToken cancellationToken);
}

/// <summary>Read-only access to recorded payments by payment method identity.</summary>
public interface IPaymentMethodTransactionReader
{
    /// <summary>Returns recorded payment counts grouped by payment method ID, including voided entries.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountAsync(CancellationToken cancellationToken);

    /// <summary>Returns the requested page of recorded payments.</summary>
    Task<IReadOnlyList<PaymentMethodTransaction>> ReadAsync(PaymentMethodId methodId, int skip, int take, CancellationToken cancellationToken);
}

/// <summary>Payment method and the count of posted payment rows that reference its ID.</summary>
public sealed record PaymentMethodManagementRow(PaymentMethodDto Method, int? TransactionCount);

/// <summary>A recorded payment leg and its order reference.</summary>
public sealed record PaymentMethodTransaction(Guid PaymentId, string OrderNumber, decimal Amount, bool IsVoided, DateTimeOffset RecordedAtUtc);
