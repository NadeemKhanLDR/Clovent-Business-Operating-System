using System;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;

namespace Clovent.Restaurant.Application.Tests.TestSupport;

internal sealed class PrivilegedOperationTestSession(string feature) : IFeatureAuthorizationPolicy
{
    public static PrivilegedOperationTestSession Void { get; } = new("pos.void");
    public static PrivilegedOperationTestSession PriceOverride { get; } = new("pos.priceoverride");

    public Guid UserId { get; } = Guid.NewGuid();
    public ExecutionContextAccessor Context { get; } = new();
    public IManagerApprovalTokenService Tokens { get; } = new ManagerApprovalTokenService();

    public IDisposable SignIn(Guid? userId = null) =>
        Context.BeginScope(new PlatformExecutionContext { UserId = userId ?? UserId });

    public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken) =>
        Task.FromResult(userId != Guid.Empty && featureCode == feature);
}
