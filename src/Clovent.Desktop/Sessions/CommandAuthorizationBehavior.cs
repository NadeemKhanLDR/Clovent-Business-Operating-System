using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Roles.Commands;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.DayClose.Commands;
using Clovent.Restaurant.Application.Orders.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using Clovent.Restaurant.Application.ServiceCharges.Commands;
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
            codes.Contains("menu.customerreceivables") &&
            (Authorization.OperatorGrants.Allows(codes, "pos.collect") || codes.Contains("feature.customers.payment")),
        CancelOrderCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.cancel"),
        SplitOrderCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.splitbill"),
        TransferOrderTableCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.transfertable"),
        MergeTablesCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.mergetables"),
        ApplyServiceChargeToOrderCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.servicecharge"),
        RemoveServiceChargeFromOrderCommand => codes => Authorization.OperatorGrants.Allows(codes, "pos.servicecharge"),
        OpenShiftCommand => codes => Authorization.OperatorGrants.Allows(codes, "shifts.open"),
        CloseShiftCommand => codes => Authorization.OperatorGrants.Allows(codes, "shifts.close"),
        RecordCashMovementCommand => codes => Authorization.OperatorGrants.Allows(codes, "shifts.cashmovement"),
        CorrectOpeningCommand => codes =>
            Authorization.OperatorGrants.Allows(codes, "shifts.cashmovement") &&
            Authorization.OperatorGrants.Allows(codes, "shifts.overridevariance"),
        CloseBusinessDayCommand => codes => Authorization.OperatorGrants.Allows(codes, "endofday.close"),
        CreatePaymentMethodCommand => codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.create"),
        RenamePaymentMethodCommand => codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.edit"),
        ActivatePaymentMethodCommand => codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.activate"),
        DeactivatePaymentMethodCommand => codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.deactivate"),
        SavePaymentMethodCommand cmd => cmd.Original is null
            ? codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.create")
            : codes => Authorization.OperatorGrants.Allows(codes, "paymentmethods.edit"),
        _ when Authorization.OperatorGrants.RequiredFeature(typeof(TRequest)) is string f =>
            codes => Authorization.OperatorGrants.Allows(codes, f),
        _ => null
    };
}
