using MediatR;

namespace Clovent.Restaurant.Application.PaymentMethods;

/// <summary>Payment option with its historical use count and system protection flag.</summary>
public record MethodRow(Guid Id, string Name, bool Active, DateTimeOffset Created, int Transactions, bool Required);
/// <summary>Requested values and the original row for stale edit detection.</summary>
public record MethodChange(MethodRow? Original, string Name, bool Active, bool Delete = false);
/// <summary>Search criteria and page for one payment method.</summary>
public record HistoryFilter(Guid Id, string Search, DateTime? Start, DateTime? End, string Kind, int Page);
/// <summary>One signed payment, refund or collection with optional receipt data.</summary>
public record MethodTransaction(Guid SourceId, string Reference, DateTimeOffset Posted, string? Customer,
    string Kind, decimal Amount, string Status, string? Cashier, string? Branch, string? Snapshot);
/// <summary>Management rows, reference check or paged transaction result.</summary>
public record MethodResult(List<MethodRow>? Methods = null, Guid? Selected = null,
    List<MethodTransaction>? Rows = null, int Count = 0, decimal Total = 0, bool Referenced = false, Dtos.PaymentMethodDto? Saved = null);
/// <summary>Requests a list, change, reference check or history page.</summary>
public record ManageMethods(MethodChange? Change = null, HistoryFilter? History = null,
    Guid? Check = null) : IRequest<MethodResult>;
/// <summary>Manages payment options in the authenticated business scope.</summary>
public interface IMethodAdministration
{
    /// <summary>Executes the requested operation after checking access.</summary>
    Task<MethodResult> Execute(ManageMethods request, CancellationToken ct);
}
/// <summary>Dispatches payment administration requests.</summary>
public sealed class ManageMethodsHandler(IMethodAdministration service) : IRequestHandler<ManageMethods, MethodResult>
{
    /// <inheritdoc/>
    public Task<MethodResult> Handle(ManageMethods request, CancellationToken ct) => service.Execute(request, ct);
}
