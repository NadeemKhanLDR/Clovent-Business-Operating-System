using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Roles.Dtos;
using Clovent.Identity.Permissions;
using Clovent.Identity.Roles;
using Clovent.Platform.Execution;
using MediatR;

namespace Clovent.Identity.Application.Roles.Commands;

/// <summary>Grants a permission to a role.</summary>
public sealed record AssignPermissionToRoleCommand(Guid RoleId, Guid PermissionId) : IRequest<RoleDto>, IRequireOrganizationScope;

/// <summary>Handles <see cref="AssignPermissionToRoleCommand"/>.</summary>
public sealed class AssignPermissionToRoleCommandHandler(
    IRoleRepository roleRepository,
    IPermissionRepository permissionRepository,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null)
    : IRequestHandler<AssignPermissionToRoleCommand, RoleDto>
{
    /// <inheritdoc/>
    public async Task<RoleDto> Handle(AssignPermissionToRoleCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty ||
                !await featureAuthorizationPolicy.CanUseFeatureAsync(actorId.Value, "roles.assignpermission", cancellationToken))
            {
                throw new UnauthorizedAccessException("Caller is not authorized to assign permissions to roles (missing 'roles.assignpermission').");
            }
        }

        var role = await roleRepository.GetByIdAsync(new RoleId(request.RoleId), cancellationToken)
            ?? throw new NotFoundException(nameof(Role), request.RoleId);

        var permissionId = new PermissionId(request.PermissionId);
        _ = await permissionRepository.GetByIdAsync(permissionId, cancellationToken)
            ?? throw new NotFoundException(nameof(Permission), request.PermissionId);

        role.AddPermission(permissionId);

        return RoleDto.FromDomain(role);
    }
}
