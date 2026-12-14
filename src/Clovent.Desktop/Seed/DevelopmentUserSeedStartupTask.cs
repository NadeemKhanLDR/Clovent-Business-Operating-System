using Clovent.Authentication.Application;
using Clovent.Authentication.Credentials;
using Clovent.Authentication.Infrastructure.Persistence;
using Clovent.Desktop.Theming;
using Clovent.Identity.Infrastructure.Persistence;
using Clovent.Identity.Users;
using Clovent.Identity.Users.ValueObjects;
using Clovent.Platform.Bootstrap;
using Microsoft.Extensions.Options;

namespace Clovent.Desktop.Seed;

/// <summary>
/// Development-only convenience: creates one demo user ("admin") if no user with that username exists yet, so
/// <see cref="Forms.Identity.LoginForm"/> is demonstrable end-to-end without a
/// separate registration flow (out of scope for every milestone in this
/// solution so far). Gated by <see cref="DesktopOptions.SeedDevelopmentUser"/> -
/// disabling that configuration value is how a non-development environment
/// opts out. Not a substitute for a real user-provisioning feature.
/// </summary>
/// <remarks>
/// A new demo account requires a process-scoped CBOS_DEMO_PASSWORD.
/// Existing accounts retain their credentials and lockout state.
/// </remarks>
public sealed class DevelopmentUserSeedStartupTask(
    IUserRepository userRepository,
    IdentityDbContext identityDbContext,
    IUserCredentialsRepository credentialsRepository,
    AuthenticationDbContext authenticationDbContext,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IOptions<DesktopOptions> options) : IStartupTask
{
    private const string DemoUserName = "admin";

    /// <inheritdoc/>
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (!options.Value.SeedDevelopmentUser)
        {
            return;
        }

        var existing = await userRepository.GetByUserNameAsync(UserName.Create(DemoUserName), cancellationToken)
            ?? await userRepository.GetByEmailAsync(Email.Create("admin@clovent.local"), cancellationToken);
        if (existing is not null)
        {
            // Development seeding must never take over an existing administrator.
            return;
        }

        var password = Environment.GetEnvironmentVariable("CBOS_DEMO_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set CBOS_DEMO_PASSWORD for development user seeding or disable SeedDevelopmentUser.");

        var user = User.Create(
            Email.Create("admin@clovent.local"),
            UserName.Create(DemoUserName),
            DisplayName.Create("Administrator"));
        user.Activate();

        await userRepository.AddAsync(user, cancellationToken);
        await identityDbContext.SaveChangesAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        var credentials = UserCredentials.Create(user.Id, now);
        credentials.SetPassword(PasswordHash.Create(passwordHasher.Hash(password)), now);

        await credentialsRepository.AddAsync(credentials, cancellationToken);
        await authenticationDbContext.SaveChangesAsync(cancellationToken);
    }

}
