using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.PaymentMethods;

namespace Clovent.Desktop.Forms.Restaurant.Setup;

internal sealed class PaymentMethodManagementAccess(
    ICurrentSession session, IMenuAuthorizationPolicy menu, IFeatureAuthorizationPolicy features)
    : IPaymentMethodManagementAccess
{
    public Task<bool> CanAsync(string operation, CancellationToken cancellationToken)
    {
        if (session.UserId is not { } userId)
            return Task.FromResult(false);

        return operation == "list"
            ? menu.CanViewMenuItemAsync(userId, "paymentmethods", cancellationToken)
            : features.CanUseFeatureAsync(userId, $"paymentmethods.{operation}", cancellationToken);
    }

    public async Task DemandAsync(string operation, CancellationToken cancellationToken)
    {
        if (!await CanAsync(operation, cancellationToken))
            throw new UnauthorizedAccessException($"You do not have permission to {operation switch
            {
                "list" => "view payment methods",
                "viewtransactions" => "view payment transactions",
                _ => $"{operation} payment methods"
            }}.");
    }
}
