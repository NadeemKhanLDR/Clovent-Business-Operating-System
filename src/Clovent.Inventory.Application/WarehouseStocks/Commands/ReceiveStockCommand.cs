using Clovent.Inventory.Application.WarehouseStocks.Dtos;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using MediatR;

namespace Clovent.Inventory.Application.WarehouseStocks.Commands;

/// <summary>
/// Receives stock into a warehouse balance and records the corresponding
/// <see cref="InventoryTransaction"/> ledger entry - both in one handler,
/// since <see cref="WarehouseStock"/> itself has no visibility into the
/// transaction ledger (see its own doc comment).
/// </summary>
public sealed record ReceiveStockCommand(Guid WarehouseStockId, decimal Quantity, string? Notes = null) : IRequest<WarehouseStockDto>;

/// <summary>Handles <see cref="ReceiveStockCommand"/>.</summary>
public sealed class ReceiveStockCommandHandler(
    IWarehouseStockRepository stockRepository,
    IInventoryTransactionRepository transactionRepository,
    IUnitOfWork? unitOfWork = null)
    : IRequestHandler<ReceiveStockCommand, WarehouseStockDto>
{
    /// <inheritdoc/>
    public async Task<WarehouseStockDto> Handle(ReceiveStockCommand request, CancellationToken cancellationToken)
    {
        var stockId = new WarehouseStockId(request.WarehouseStockId);
        var initialStock = await stockRepository.GetByIdAsync(stockId, cancellationToken)
            ?? throw new NotFoundException(nameof(WarehouseStock), request.WarehouseStockId);

        if (unitOfWork is not null)
        {
            return await unitOfWork.ExecuteStockMovementAtomicallyAsync(
                initialStock.WarehouseId.Value,
                initialStock.ProductVariantId.Value,
                ct => ReceiveStockCoreAsync(stockId, request, ct),
                async ct =>
                {
                    var committed = await stockRepository.GetByIdAsync(stockId, ct)
                        ?? throw new NotFoundException(nameof(WarehouseStock), request.WarehouseStockId);
                    return WarehouseStockDto.FromDomain(committed);
                },
                cancellationToken);
        }

        return await ReceiveStockCoreAsync(stockId, request, cancellationToken);
    }

    private async Task<WarehouseStockDto> ReceiveStockCoreAsync(
        WarehouseStockId stockId,
        ReceiveStockCommand request,
        CancellationToken cancellationToken)
    {
        var stock = await stockRepository.GetByIdAsync(stockId, cancellationToken)
            ?? throw new NotFoundException(nameof(WarehouseStock), request.WarehouseStockId);

        stock.Receive(request.Quantity);

        var transaction = InventoryTransaction.Create(
            stock.WarehouseId, stock.ProductVariantId, InventoryTransactionType.Receipt, request.Quantity, notes: request.Notes);
        await transactionRepository.AddAsync(transaction, cancellationToken);

        return WarehouseStockDto.FromDomain(stock);
    }
}
