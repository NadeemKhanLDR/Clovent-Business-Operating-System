using Clovent.Authentication.Application;
using Clovent.Authentication.Application.Credentials.Commands;
using Clovent.Authentication.Application.Tests.TestSupport;
using Clovent.Authentication.Credentials;
using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Authentication.Application.Tests.Credentials;

public sealed class AuthenticationAuthorizationTests
{
    private sealed class StubFeaturePolicy(HashSet<(Guid UserId, string Feature)> grants) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, featureCode)));
    }

    private sealed class StubIdentityUserService : IIdentityUserService
    {
        public Task<bool> IsUserActiveAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task LockUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UnlockUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task DirectMediator_ResetPassword_WithoutPermissionOrContext_ThrowsUnauthorized()
    {
        var services = new ServiceCollection();
        var accessor = new ExecutionContextAccessor();
        var adminId = Guid.NewGuid();
        var unprivilegedId = Guid.NewGuid();
        var targetUserId = UserId.New();

        var credsRepo = new FakeUserCredentialsRepository();
        await credsRepo.AddAsync(UserCredentials.Create(targetUserId, DateTimeOffset.UtcNow));

        services.AddSingleton<IUserCredentialsRepository>(credsRepo);
        services.AddSingleton<IPasswordHasher>(new FakePasswordHasher());
        services.AddSingleton<IExecutionContextAccessor>(accessor);
        services.AddSingleton<IFeatureAuthorizationPolicy>(new StubFeaturePolicy([(adminId, "users.resetpassword")]));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ResetPasswordCommand).Assembly));
        services.AddScopeEnforcement();

        using var sp = services.BuildServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        // 1. Missing execution context -> fails closed
        await Assert.ThrowsAsync<ScopeUnresolvedException>(() =>
            mediator.Send(new ResetPasswordCommand(targetUserId.Value, "ValidPass1!")));

        // 2. Unprivileged user -> fails closed with UnauthorizedAccessException
        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = unprivilegedId }))
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new ResetPasswordCommand(targetUserId.Value, "ValidPass1!")));
        }

        // 3. Authorized admin -> succeeds
        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = adminId }))
        {
            await mediator.Send(new ResetPasswordCommand(targetUserId.Value, "ValidPass1!"));
        }
    }

    [Fact]
    public async Task DirectMediator_UnlockUser_WithoutPermission_ThrowsUnauthorized()
    {
        var services = new ServiceCollection();
        var accessor = new ExecutionContextAccessor();
        var adminId = Guid.NewGuid();
        var unprivilegedId = Guid.NewGuid();
        var targetUserId = UserId.New();

        var credsRepo = new FakeUserCredentialsRepository();
        await credsRepo.AddAsync(UserCredentials.Create(targetUserId, DateTimeOffset.UtcNow));

        services.AddSingleton<IUserCredentialsRepository>(credsRepo);
        services.AddSingleton<IIdentityUserService>(new StubIdentityUserService());
        services.AddSingleton<IExecutionContextAccessor>(accessor);
        services.AddSingleton<IFeatureAuthorizationPolicy>(new StubFeaturePolicy([(adminId, "users.unlock")]));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(UnlockUserCommand).Assembly));
        services.AddScopeEnforcement();

        using var sp = services.BuildServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = unprivilegedId }))
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new UnlockUserCommand(targetUserId.Value)));
        }

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = adminId }))
        {
            await mediator.Send(new UnlockUserCommand(targetUserId.Value));
        }
    }
}
