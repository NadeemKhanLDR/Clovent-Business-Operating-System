using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;

namespace Clovent.Restaurant.Application.Tests.TestSupport;

internal sealed class CommandAuthorizationFixture(string grantedFeature, Guid? userId = null)
    : IFeatureAuthorizationPolicy, IExecutionContextAccessor
{
    public IExecutionContext Current { get; } = new PlatformExecutionContext { UserId = userId ?? Guid.NewGuid() };

    public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(userId == Current.UserId && featureCode == grantedFeature);
}
