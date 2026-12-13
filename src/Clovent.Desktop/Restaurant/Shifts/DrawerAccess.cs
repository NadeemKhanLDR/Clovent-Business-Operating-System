using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Restaurant.Application.Shifts.Services;

namespace Clovent.Desktop.Restaurant.Shifts;

internal sealed class DrawerAccess(ICurrentSession session, IFeatureAuthorizationPolicy policy) : IDrawerAccess
{
    public Guid OperatorId => session.UserId ?? throw new UnauthorizedAccessException("Sign in before accessing a drawer.");

    public async Task DemandAsync(string action, CancellationToken token)
    {
        if (!await policy.CanUseFeatureAsync(OperatorId, $"shifts.{action}", token))
            throw new UnauthorizedAccessException($"Permission required: shifts.{action}. Contact a manager.");
    }
}
