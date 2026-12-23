using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.OrderLines.Commands;

namespace Clovent.Desktop.Authorization;

internal sealed class LineChangeOperator(ICurrentSession session, IAuthorizationService authorization) : ILineChangeOperator
{
    public async Task<string> RequireVoidPermissionAsync(CancellationToken cancellationToken)
    {
        if (!session.IsAuthenticated || session.UserId is not { } id)
            throw new UnauthorizedAccessException("Sign in before changing order lines.");
        var codes = await authorization.GetPermissionCodesAsync(id, cancellationToken);
        if (!session.IsAuthenticated || session.UserId != id ||
            !OperatorGrants.Allows(new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase), "pos.void"))
            throw new UnauthorizedAccessException("Void permission is required.");
        return $"{id} {session.DisplayName}";
    }
}
