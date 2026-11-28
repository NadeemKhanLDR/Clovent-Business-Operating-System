using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Roles.Commands;
using Clovent.Identity.Application.Tests.TestSupport;
using Clovent.Identity.Application.Users.Commands;
using Clovent.Identity.Permissions;
using Clovent.Identity.Permissions.ValueObjects;
using Clovent.Identity.Roles;
using Clovent.Identity.Roles.ValueObjects;
using Clovent.Identity.Users;
using Clovent.Identity.Users.ValueObjects;
using Clovent.Platform.Execution;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Identity.Application.Tests.Authorization;

public sealed class IdentityAuthorizationTests
{
    private sealed class StubFeaturePolicy(HashSet<(Guid UserId, string Feature)> grants) : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(grants.Contains((userId, featureCode)));
    }

    [Fact]
    public async Task DirectMediator_AssignUserToRole_WithoutPermission_ThrowsUnauthorized()
    {
        var services = new ServiceCollection();
        var accessor = new ExecutionContextAccessor();
        var adminId = Guid.NewGuid();
        var unprivilegedId = Guid.NewGuid();

        var userRepo = new FakeUserRepository();
        var roleRepo = new FakeRoleRepository();
        var targetUser = User.Create(Email.Create("c1@example.com"), UserName.Create("cashier1"), DisplayName.Create("Cashier 1"));
        var role = Role.Create(RoleName.Create("Manager"));
        await userRepo.AddAsync(targetUser);
        await roleRepo.AddAsync(role);

        services.AddSingleton<IUserRepository>(userRepo);
        services.AddSingleton<IRoleRepository>(roleRepo);
        services.AddSingleton<IExecutionContextAccessor>(accessor);
        services.AddSingleton<IFeatureAuthorizationPolicy>(new StubFeaturePolicy([(adminId, "users.assignrole")]));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AssignUserToRoleCommand).Assembly));
        services.AddScopeEnforcement();

        using var sp = services.BuildServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        await Assert.ThrowsAsync<ScopeUnresolvedException>(() =>
            mediator.Send(new AssignUserToRoleCommand(targetUser.Id.Value, role.Id.Value)));

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = unprivilegedId }))
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new AssignUserToRoleCommand(targetUser.Id.Value, role.Id.Value)));
        }

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = adminId }))
        {
            var dto = await mediator.Send(new AssignUserToRoleCommand(targetUser.Id.Value, role.Id.Value));
            Assert.Contains(role.Id.Value, dto.RoleIds);
        }
    }

    [Fact]
    public async Task DirectMediator_AssignPermissionToRole_WithoutPermission_ThrowsUnauthorized()
    {
        var services = new ServiceCollection();
        var accessor = new ExecutionContextAccessor();
        var adminId = Guid.NewGuid();
        var unprivilegedId = Guid.NewGuid();

        var roleRepo = new FakeRoleRepository();
        var permRepo = new FakePermissionRepository();
        var role = Role.Create(RoleName.Create("Cashier"));
        var perm = Permission.Create(PermissionCode.Create("feature.pos.refund"), "Refund");
        await roleRepo.AddAsync(role);
        await permRepo.AddAsync(perm);

        services.AddSingleton<IRoleRepository>(roleRepo);
        services.AddSingleton<IPermissionRepository>(permRepo);
        services.AddSingleton<IExecutionContextAccessor>(accessor);
        services.AddSingleton<IFeatureAuthorizationPolicy>(new StubFeaturePolicy([(adminId, "roles.assignpermission")]));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(AssignPermissionToRoleCommand).Assembly));
        services.AddScopeEnforcement();

        using var sp = services.BuildServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = unprivilegedId }))
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                mediator.Send(new AssignPermissionToRoleCommand(role.Id.Value, perm.Id.Value)));
        }

        using (accessor.BeginScope(new PlatformExecutionContext { OrganizationId = Guid.NewGuid(), UserId = adminId }))
        {
            var dto = await mediator.Send(new AssignPermissionToRoleCommand(role.Id.Value, perm.Id.Value));
            Assert.Contains(perm.Id.Value, dto.PermissionIds);
        }
    }
}
