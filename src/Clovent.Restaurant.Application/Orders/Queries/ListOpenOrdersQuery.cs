using Clovent.Restaurant.Application.Orders.Dtos;
using Clovent.Restaurant.Orders;
using MediatR;

namespace Clovent.Restaurant.Application.Orders.Queries;

/// <summary>Retrieves every open order - the Running Orders screen's data source.</summary>
public sealed record ListOpenOrdersQuery : IRequest<IReadOnlyCollection<OrderDto>>
{
    /// <summary>Include paid deliveries only on the fulfillment screen.</summary>
    public bool IncludePendingPaidDeliveries { get; init; }
}

/// <summary>Handles <see cref="ListOpenOrdersQuery"/>.</summary>
public sealed class ListOpenOrdersQueryHandler(IOrderRepository repository) : IRequestHandler<ListOpenOrdersQuery, IReadOnlyCollection<OrderDto>>
{
    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<OrderDto>> Handle(ListOpenOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await repository.GetOpenAsync(cancellationToken);
        if (request.IncludePendingPaidDeliveries)
            orders = orders.Concat(await repository.GetPendingPaidDeliveriesAsync(cancellationToken))
                .DistinctBy(o => o.Id).ToArray();
        return [.. orders.Where(o => o.OrderLineIds.Count > 0).Select(OrderDto.FromDomain)];
    }
}
