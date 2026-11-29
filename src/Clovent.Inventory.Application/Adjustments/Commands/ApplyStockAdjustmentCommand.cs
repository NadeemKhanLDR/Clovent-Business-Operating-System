using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Branches;
using Clovent.Inventory.Adjustments;
using Clovent.Inventory.Application.Adjustments.Dtos;
using Clovent.Inventory.Transactions;
using Clovent.Inventory.WarehouseStocks;
using Clovent.MasterData.Warehouses;
using Clovent.Platform.Execution;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Inventory.Application.Adjustments.Commands;

/// <summary>
/// Applies a pending stock adjustment: transitions it to
/// <see cref="StockAdjustmentStatus.Applied"/>, mutates the corresponding
/// <see cref="WarehouseStock"/> balance (<see cref="WarehouseStock.Receive"/>
/// for <see cref="StockAdjustmentType.Increase"/>,
/// <see cref="WarehouseStock.Issue"/> for <see cref="StockAdjustmentType.Decrease"/>),
/// and records an <see cref="InventoryTransaction"/> referencing the
/// adjustment - atomically inside <see cref="IUnitOfWork.ExecuteStockMovementAtomicallyAsync"/>
/// with backend RBAC (<c>stockadjustments.apply</c>) and branch/company scope enforcement.
/// </summary>
public sealed record ApplyStockAdjustmentCommand(
    Guid StockAdjustmentId,
    Guid? UserId = null,
    string? UserName = null,
    Guid? ApprovingUserId = null,
    string? ApprovingUserName = null,
    string? ApprovalToken = null) : IRequest<StockAdjustmentDto>;

/// <summary>Handles <see cref="ApplyStockAdjustmentCommand"/>.</summary>
public sealed class ApplyStockAdjustmentCommandHandler(
    IStockAdjustmentRepository adjustmentRepository,
    IWarehouseStockRepository stockRepository,
    IInventoryTransactionRepository transactionRepository,
    IUnitOfWork? unitOfWork = null,
    IServiceProvider? serviceProvider = null) : IRequestHandler<ApplyStockAdjustmentCommand, StockAdjustmentDto>
{
    /// <inheritdoc/>
    public async Task<StockAdjustmentDto> Handle(ApplyStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var featurePolicy = serviceProvider?.GetService<IFeatureAuthorizationPolicy>();
        var contextAccessor = serviceProvider?.GetService<IExecutionContextAccessor>();
        var approvalTokenService = serviceProvider?.GetService<IManagerApprovalTokenService>();

        var auth = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            "stockadjustments.apply",
            request.StockAdjustmentId,
            request.UserId,
            request.ApprovingUserId,
            request.ApprovalToken,
            featurePolicy,
            contextAccessor is not null,
            contextAccessor?.Current?.UserId,
            approvalTokenService,
            msg => new UnauthorizedAccessException($"User is not authorized to apply stock adjustments (stockadjustments.apply): {msg}"),
            cancellationToken).ConfigureAwait(false);

        var adjustmentId = new StockAdjustmentId(request.StockAdjustmentId);
        var initialAdjustment = await adjustmentRepository.GetByIdAsync(adjustmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(StockAdjustment), request.StockAdjustmentId);

        var currentContext = contextAccessor?.Current;
        if (currentContext is not null)
        {
            var warehouseRepository = serviceProvider?.GetService<IWarehouseRepository>();
            if (warehouseRepository is not null)
            {
                var warehouse = await warehouseRepository.GetByIdAsync(initialAdjustment.WarehouseId, cancellationToken).ConfigureAwait(false);
                if (warehouse is not null)
                {
                    if (currentContext.BranchId.HasValue && warehouse.BranchId.Value != currentContext.BranchId.Value)
                    {
                        throw new ScopeMismatchException(
                            $"Cannot apply stock adjustment '{request.StockAdjustmentId}' for warehouse '{warehouse.Id.Value}' outside active branch '{currentContext.BranchId.Value}'.");
                    }

                    var activeCompanyId = currentContext.CompanyId ?? currentContext.OrganizationId;
                    if (activeCompanyId.HasValue)
                    {
                        var branchRepository = serviceProvider?.GetService<IBranchRepository>();
                        if (branchRepository is not null)
                        {
                            var branch = await branchRepository.GetByIdAsync(warehouse.BranchId, cancellationToken).ConfigureAwait(false);
                            if (branch is not null && branch.CompanyId.Value != activeCompanyId.Value)
                            {
                                throw new ScopeMismatchException(
                                    $"Cannot apply stock adjustment '{request.StockAdjustmentId}' for warehouse '{warehouse.Id.Value}' outside active company '{activeCompanyId.Value}'.");
                            }
                        }
                    }
                }
            }
        }

        if (unitOfWork is not null)
        {
            return await unitOfWork.ExecuteStockMovementAtomicallyAsync(
                initialAdjustment.WarehouseId.Value,
                initialAdjustment.ProductVariantId.Value,
                ct => ApplyCoreAsync(adjustmentId, request, auth, ct),
                async ct =>
                {
                    var committed = await adjustmentRepository.GetByIdAsync(adjustmentId, ct).ConfigureAwait(false)
                        ?? throw new NotFoundException(nameof(StockAdjustment), request.StockAdjustmentId);
                    return StockAdjustmentDto.FromDomain(committed);
                },
                cancellationToken).ConfigureAwait(false);
        }

        return await ApplyCoreAsync(adjustmentId, request, auth, cancellationToken).ConfigureAwait(false);
    }

    private async Task<StockAdjustmentDto> ApplyCoreAsync(
        StockAdjustmentId adjustmentId,
        ApplyStockAdjustmentCommand request,
        CommandIdentityAuthorizationGuard.VerifiedAuthorization auth,
        CancellationToken cancellationToken)
    {
        var adjustment = await adjustmentRepository.GetByIdAsync(adjustmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(StockAdjustment), adjustmentId.Value);

        var existingTransactions = await transactionRepository.GetByReferenceAsync(
            nameof(StockAdjustment),
            adjustment.Id.Value,
            cancellationToken);

        if (existingTransactions.Any(t =>
            t.WarehouseId == adjustment.WarehouseId &&
            t.ProductVariantId == adjustment.ProductVariantId &&
            t.TransactionType == InventoryTransactionType.Adjustment))
        {
            if (adjustment.Status == StockAdjustmentStatus.Pending)
            {
                adjustment.Apply();
            }

            return StockAdjustmentDto.FromDomain(adjustment);
        }

        var existingStock = await stockRepository.GetByWarehouseAndVariantAsync(adjustment.WarehouseId, adjustment.ProductVariantId, cancellationToken);
        var stock = existingStock ?? WarehouseStock.Create(adjustment.WarehouseId, adjustment.ProductVariantId);
        if (existingStock is null)
        {
            await stockRepository.AddAsync(stock, cancellationToken);
        }

        adjustment.Apply();

        if (adjustment.AdjustmentType == StockAdjustmentType.Increase)
        {
            stock.Receive(adjustment.Quantity);
        }
        else
        {
            stock.Issue(adjustment.Quantity);
        }

        var actorLabel = !string.IsNullOrWhiteSpace(request.UserName)
            ? request.UserName
            : (auth.EffectiveActorId != Guid.Empty ? auth.EffectiveActorId.ToString() : null);
        var approverLabel = !string.IsNullOrWhiteSpace(request.ApprovingUserName)
            ? request.ApprovingUserName
            : (auth.AuthorizingUserId != Guid.Empty && auth.AuthorizingUserId != auth.EffectiveActorId
                ? auth.AuthorizingUserId.ToString()
                : null);

        var auditSuffix = (actorLabel, approverLabel) switch
        {
            (not null, not null) => $" [AppliedBy: {actorLabel}; ApprovedBy: {approverLabel}]",
            (not null, null) => $" [AppliedBy: {actorLabel}]",
            (null, not null) => $" [ApprovedBy: {approverLabel}]",
            _ => string.Empty
        };

        var transaction = InventoryTransaction.Create(
            adjustment.WarehouseId,
            adjustment.ProductVariantId,
            InventoryTransactionType.Adjustment,
            adjustment.Quantity,
            referenceType: nameof(StockAdjustment),
            referenceId: adjustment.Id.Value,
            notes: $"{adjustment.Reason}{auditSuffix}");
        await transactionRepository.AddAsync(transaction, cancellationToken);

        return StockAdjustmentDto.FromDomain(adjustment);
    }
}
