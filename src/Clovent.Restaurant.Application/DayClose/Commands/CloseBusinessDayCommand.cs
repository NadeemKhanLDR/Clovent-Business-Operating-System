using System;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Branches;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using Clovent.Restaurant.ActivityLogs;
using Clovent.Restaurant.Application.Concurrency;
using Clovent.Restaurant.Application.DayClose.Dtos;
using Clovent.Restaurant.Application.DayClose.Queries;
using Clovent.Restaurant.DayClose;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Restaurant.Application.DayClose.Commands;

/// <summary>Command to balance, aggregate, and permanently close a restaurant operating business day.</summary>
public sealed record CloseBusinessDayCommand(
    Guid BranchId,
    DateOnly BusinessDate,
    Guid ClosedByUserId,
    string ClosedByUserName,
    string? Notes = null,
    Guid? ApprovingUserId = null,
    string? ApprovingUserName = null,
    string? ApprovalToken = null) : IRequest<BusinessDayCloseDto>, IRequireBranchScope, ITargetBranchScoped
{
    /// <inheritdoc/>
    public Guid TargetBranchId => BranchId;
}

/// <summary>Handles <see cref="CloseBusinessDayCommand"/>.</summary>
public sealed class CloseBusinessDayCommandHandler(
    IBusinessDayCloseRepository dayCloseRepository,
    IMediator mediator,
    IActivityLogEntryRepository activityLogRepository,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IServiceProvider? serviceProvider = null) : IRequestHandler<CloseBusinessDayCommand, BusinessDayCloseDto>
{
    /// <inheritdoc/>
    public Task<BusinessDayCloseDto> Handle(CloseBusinessDayCommand request, CancellationToken cancellationToken) =>
        TransactionLockManager.ExecuteForRequestAsync(
            request,
            [TransactionLockKey.ForBusinessDay(request.BranchId)],
            cancellationToken,
            () => ExecuteLockedAsync(request, cancellationToken));

    private async Task<BusinessDayCloseDto> ExecuteLockedAsync(CloseBusinessDayCommand request, CancellationToken cancellationToken)
    {
        var contextAccessor = serviceProvider?.GetService<IExecutionContextAccessor>();
        var currentContext = contextAccessor?.Current;
        if (currentContext is not null)
        {
            if (currentContext.BranchId.HasValue && currentContext.BranchId.Value != request.BranchId)
            {
                throw new ScopeMismatchException(
                    $"Cannot close business day for branch '{request.BranchId}' from active branch '{currentContext.BranchId.Value}'.");
            }

            var activeCompanyId = currentContext.CompanyId ?? currentContext.OrganizationId;
            if (activeCompanyId.HasValue)
            {
                var branchRepository = serviceProvider?.GetService<IBranchRepository>();
                if (branchRepository is not null)
                {
                    var branch = await branchRepository.GetByIdAsync(new BranchId(request.BranchId), cancellationToken).ConfigureAwait(false);
                    if (branch is not null && branch.CompanyId.Value != activeCompanyId.Value)
                    {
                        throw new ScopeMismatchException(
                            $"Cannot close business day for branch '{request.BranchId}' outside active company '{activeCompanyId.Value}'.");
                    }
                }
            }
        }

        var featurePolicy = featureAuthorizationPolicy ?? serviceProvider?.GetService<IFeatureAuthorizationPolicy>();
        var approvalTokenService = serviceProvider?.GetService<IManagerApprovalTokenService>();

        var auth = await CommandIdentityAuthorizationGuard.AuthorizeAsync(
            "endofday.close",
            request.BranchId,
            request.ClosedByUserId,
            request.ApprovingUserId,
            request.ApprovalToken,
            featurePolicy,
            contextAccessor is not null,
            contextAccessor?.Current?.UserId,
            approvalTokenService,
            _ => RestaurantDomainException.ManagerAuthorizationRequired("close business day"),
            cancellationToken).ConfigureAwait(false);

        var branchId = new BranchId(request.BranchId);

        // 1. Idempotency Check: Prevent duplicate day closes for same branch and business date
        var existingClose = await dayCloseRepository.GetByBranchAndDateAsync(branchId, request.BusinessDate, cancellationToken);
        if (existingClose != null)
        {
            throw new InvalidOperationException($"Business day {request.BusinessDate:yyyy-MM-dd} for this location has already been closed.");
        }

        // 2. Query summary to verify preconditions (open shifts, totals)
        var summary = await mediator.Send(new GetBusinessDaySummaryQuery(request.BranchId, request.BusinessDate), cancellationToken);

        // 3. Precondition Check: Must NOT have any open cashier shifts
        if (summary.OpenShifts.Count > 0)
        {
            var openShiftDetails = string.Join(", ", summary.OpenShifts.Select(s => $"Shift #{s.ShiftNumber} ({s.CashierName})"));
            throw new InvalidOperationException(
                $"Cannot close business day {request.BusinessDate:yyyy-MM-dd}. {summary.OpenShifts.Count} shift(s) are still open: {openShiftDetails}. All cashier shifts must be closed first.");
        }

        // 4. Create persistent auditable BusinessDayClose aggregate
        var entity = BusinessDayClose.Close(
            branchId,
            request.BusinessDate,
            new UserId(request.ClosedByUserId),
            request.ClosedByUserName,
            summary.TotalSales,
            summary.CashSales,
            summary.CardSales,
            summary.OtherSales,
            summary.Refunds,
            summary.Discounts,
            summary.Tax,
            summary.CashIn,
            summary.CashOut,
            summary.TotalShifts,
            summary.TotalShiftVariance,
            summary.TotalOrders,
            request.Notes);

        await dayCloseRepository.AddAsync(entity, cancellationToken);

        // 5. Activity Log (Audit trail)
        var approverLabel = !string.IsNullOrWhiteSpace(request.ApprovingUserName)
            ? request.ApprovingUserName
            : (auth.AuthorizingUserId != Guid.Empty && auth.AuthorizingUserId != auth.EffectiveActorId
                ? auth.AuthorizingUserId.ToString()
                : null);
        var approvalSuffix = approverLabel is not null ? $" Approved by: {approverLabel}." : string.Empty;
        var activity = ActivityLogEntry.Record(
            "BusinessDayClosed",
            $"Closed business day {request.BusinessDate:yyyy-MM-dd}. Shifts: {entity.ShiftCount}, Orders: {entity.OrderCount}, Total Sales: {entity.TotalSales:N2}, Cash: {entity.CashSales:N2}, Card: {entity.CardSales:N2}, Total Variance: {entity.TotalShiftVariance:N2}.{approvalSuffix}",
            request.ClosedByUserName,
            Environment.MachineName);
        await activityLogRepository.AddAsync(activity, cancellationToken);

        return BusinessDayCloseDto.FromDomain(entity);
    }
}
