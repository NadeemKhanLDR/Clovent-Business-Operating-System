using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Application.Users.Dtos;
using Clovent.Identity.Roles;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using MediatR;

namespace Clovent.Identity.Application.Users.Commands;

/// <summary>Assigns a role to a user.</summary>
public sealed record AssignUserToRoleCommand(Guid UserId, Guid RoleId) : IRequest<UserDto>, IRequireOrganizationScope;

/// <summary>Handles <see cref="AssignUserToRoleCommand"/>.</summary>
public sealed class AssignUserToRoleCommandHandler(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    IFeatureAuthorizationPolicy? featureAuthorizationPolicy = null,
    IExecutionContextAccessor? executionContextAccessor = null)
    : IRequestHandler<AssignUserToRoleCommand, UserDto>
{
    /// <inheritdoc/>
    public async Task<UserDto> Handle(AssignUserToRoleCommand request, CancellationToken cancellationToken)
    {
        if (featureAuthorizationPolicy is not null)
        {
            var actorId = executionContextAccessor?.Current?.UserId;
            if (!actorId.HasValue || actorId.Value == Guid.Empty ||
                !await featureAuthorizationPolicy.CanUseFeatureAsync(actorId.Value, "users.assignrole", cancellationToken))
            {
                throw new UnauthorizedAccessException("Caller is not authorized to assign roles to users (missing 'users.assignrole').");
            }
        }

        var user = await userRepository.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var roleId = new RoleId(request.RoleId);
        _ = await roleRepository.GetByIdAsync(roleId, cancellationToken)
            ?? throw new NotFoundException(nameof(Role), request.RoleId);

        user.AssignRole(roleId);

        return UserDto.FromDomain(user);
    }
}
