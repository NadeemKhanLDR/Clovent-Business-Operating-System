using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.PaymentMethods;
using MediatR;

namespace Clovent.Restaurant.Application.PaymentMethods.Queries;

/// <summary>Loads the payment methods and their recorded payment counts for Back Office.</summary>
public sealed record ListPaymentMethodManagementQuery : IRequest<IReadOnlyList<PaymentMethodManagementRow>>;

/// <summary>Projects payment method management rows.</summary>
public sealed class ListPaymentMethodManagementQueryHandler(
    IPaymentMethodRepository methods, IPaymentMethodTransactionReader transactions, IPaymentMethodManagementAccess access,
    IMethodAdministration? administration = null)
    : IRequestHandler<ListPaymentMethodManagementQuery, IReadOnlyList<PaymentMethodManagementRow>>
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PaymentMethodManagementRow>> Handle(ListPaymentMethodManagementQuery request, CancellationToken cancellationToken)
    {
        await access.DemandAsync("list", cancellationToken);
        if (administration != null)
        {
            var visible = await access.CanAsync("viewtransactions", cancellationToken);
            var list = await administration.Execute(new(), cancellationToken);
            return list.Methods!.Select(item => new PaymentMethodManagementRow(
                new PaymentMethodDto(item.Id, item.Name, item.Active ? "Active" : "Inactive", item.Created),
                visible ? item.Transactions : null)).ToArray();
        }
        var counts = await access.CanAsync("viewtransactions", cancellationToken)
            ? await transactions.CountAsync(cancellationToken)
            : null;
        return (await methods.GetAllAsync(cancellationToken)).OrderBy(method => method.Name.Value)
            .Select(method => new PaymentMethodManagementRow(PaymentMethodDto.FromDomain(method), counts?.GetValueOrDefault(method.Id.Value)))
            .ToArray();
    }
}

/// <summary>Loads one page of payment legs for a selected method.</summary>
public sealed record ListPaymentMethodTransactionsQuery(Guid PaymentMethodId, int Page)
    : IRequest<IReadOnlyList<PaymentMethodTransaction>>
{
    /// <summary>Maximum number of payments displayed per page.</summary>
    public const int PageSize = 50;
}

/// <summary>Authorizes and loads a page of recorded payment legs.</summary>
public sealed class ListPaymentMethodTransactionsQueryHandler(
    IPaymentMethodTransactionReader transactions, IPaymentMethodManagementAccess access)
    : IRequestHandler<ListPaymentMethodTransactionsQuery, IReadOnlyList<PaymentMethodTransaction>>
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PaymentMethodTransaction>> Handle(ListPaymentMethodTransactionsQuery request, CancellationToken cancellationToken)
    {
        await access.DemandAsync("viewtransactions", cancellationToken);
        ArgumentOutOfRangeException.ThrowIfNegative(request.Page);
        return await transactions.ReadAsync(new PaymentMethodId(request.PaymentMethodId),
            checked(request.Page * ListPaymentMethodTransactionsQuery.PageSize), ListPaymentMethodTransactionsQuery.PageSize + 1, cancellationToken);
    }
}
