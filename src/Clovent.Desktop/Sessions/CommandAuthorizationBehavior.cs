using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Roles.Commands;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Shifts.Commands;
using MediatR;

namespace Clovent.Desktop.Sessions;

/// <summary>
/// Enforces command-level RBAC authorization at the MediatR pipeline boundary so
/// restricted operations (role/permission management, cash movements, customer
/// collections, bulk settlements, and day close) fail closed even when invoked
/// outside their primary UI button.
/// </summary>
internal sealed class CommandAuthorizationBehavior<TRequest, TResponse>(
    ICurrentSession? session = null,
    IAuthorizationService? authorizationService = null) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requirement = ResolveRequirement(request);
        if (requirement is null)
        {
            return await next().ConfigureAwait(false);
        }

        if (session is null || !session.IsAuthenticated || session.UserId is not { } userId)
        {
            throw new UnauthorizedAccessException("An authenticated user session is required for this operation.");
        }

        if (authorizationService is null)
        {
            throw new UnauthorizedAccessException("Authorization service is unavailable; access denied.");
        }

        var codes = await authorizationService.GetPermissionCodesAsync(userId, cancellationToken).ConfigureAwait(false);
        var codeSet = new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);

        if (session.UserId != userId || !session.IsAuthenticated || !requirement(codeSet))
        {
            throw new UnauthorizedAccessException($"You do not have permission to execute {typeof(TRequest).Name}.");
        }

        return await next().ConfigureAwait(false);
    }

    private static Func<HashSet<string>, bool>? ResolveRequirement(TRequest request) => request switch
    {
        Clovent.Restaurant.Application.Payments.Commands.RecordPaymentCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.pay"),
        CreateRoleCommand => codes => Authorization.OperatorGrants.Allows(codes, "roles.create"),
        RenameRoleCommand => codes => Authorization.OperatorGrants.Allows(codes, "roles.edit"),
        AssignPermissionToRoleCommand => codes => Authorization.OperatorGrants.Allows(codes, "roles.assignpermission"),
        RemovePermissionFromRoleCommand => codes => Authorization.OperatorGrants.Allows(codes, "roles.assignpermission"),
        RecordCustomerPaymentCommand => codes =>
            Authorization.OperatorGrants.Allows(codes, "pos.collect") || codes.Contains("feature.customers.payment"),
        RecordBulkCustomerPaymentsCommand => codes =>
            codes.Contains("menu.customerreceivables") && codes.Contains("feature.customerreceivables.view") && codes.Contains("feature.customerreceivables.export"),
        RecordCashMovementCommand => codes => codes.Contains("feature.shifts.cashmovement"),
        CloseBusinessDayCommand => codes => codes.Contains("feature.endofday.close"),
        _ when Authorization.OperatorGrants.RequiredFeature(typeof(TRequest)) is string f =>
            codes => Authorization.OperatorGrants.Allows(codes, f),
        _ => null
    };
}
