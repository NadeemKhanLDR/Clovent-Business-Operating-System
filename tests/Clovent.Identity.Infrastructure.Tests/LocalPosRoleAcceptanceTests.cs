using Clovent.Identity.Application.Authorization;
using Clovent.Identity.Infrastructure.Caching;
using Clovent.Identity.Infrastructure.Persistence;
using Clovent.Identity.Infrastructure.Repositories;
using Clovent.Identity.Users;
using Clovent.Identity.Users.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Xunit;
using Xunit.Abstractions;

namespace Clovent.Identity.Infrastructure.Tests;

public sealed class LocalPosRoleAcceptanceTests(ITestOutputHelper output)
{
    private sealed class LocalAcceptanceAttribute : FactAttribute
    {
        public LocalAcceptanceAttribute()
        {
            if (Environment.GetEnvironmentVariable("CBOS_QA_CHECK_POS_ROLES") != "1")
                Skip = "Explicit local QA check with rolled-back Owner fixture";
        }
    }

    [LocalAcceptance]
    public async Task CheckConfiguredRolesThroughFeaturePolicy()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer("Server=.;Database=Clovent_BusinessOperatingSystem;Integrated Security=true;TrustServerCertificate=true;Application Name=CBOS Role QA")
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking).Options;
        await using var db = new IdentityDbContext(options);
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var auth = new AuthorizationService(new UserRepository(db), new RoleRepository(db),
            new PermissionRepository(db), new MemoryPermissionCache(memory), new AuthorizationPolicyProvider());
        var features = new FeatureAuthorizationPolicy(auth);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var owner = Assert.Single(await db.Roles.ToListAsync(), r => r.Name.Value == "Owner");
        // No credentials, interactive login, or lasting user assignment.
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var probe = User.Create(Email.Create($"qa{suffix}@example.invalid"),
            UserName.Create($"qa{suffix}"), DisplayName.Create("QA Owner policy test"));
        probe.Activate();
        probe.AssignRole(owner.Id);
        db.Users.Add(probe);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var users = await db.Users.ToListAsync();
        var roles = await db.Roles.ToListAsync();
        string[] common = ["pos.create", "pos.additem", "pos.pay", "pos.complete", "pos.hold", "pos.resume",
            "pos.sendtokitchen", "shifts.open", "shifts.close", "shifts.viewdetails"];
        string[] restricted = ["pos.void", "pos.refund", "pos.priceoverride", "pos.discount", "pos.exceedcreditlimit",
            "shifts.overridevariance", "shifts.cashmovement", "shifts.history"];
        foreach (var role in new[] { "Administrator", "Cashier", "Owner" })
        {
            var configured = roles.Single(r => r.Name.Value == role);
            var assigned = users.Where(u => u.Status.ToString() == "Active" && u.RoleIds.Count == 1 &&
                u.RoleIds.Contains(configured.Id)).ToList();
            Assert.NotEmpty(assigned);
            foreach (var user in assigned)
            {
                var id = user.Id.Value;
                Assert.True(await auth.HasRoleAsync(id, role));
                Assert.True(await auth.HasPermissionAsync(id, "menu.pos"));
                foreach (var feature in common) Assert.True(await features.CanUseFeatureAsync(id, feature), feature);
                foreach (var feature in restricted)
                {
                    var allowed = await features.CanUseFeatureAsync(id, feature);
                    output.WriteLine($"{role} {feature} = {allowed}");
                    Assert.Equal(role != "Cashier", allowed);
                }
                if (role != "Administrator")
                    foreach (var denied in new[] { "menu.users", "menu.roles", "feature.endofday.close", "feature.businesssettings.edit" })
                        Assert.False(await auth.HasPermissionAsync(id, denied), denied);
                Assert.Equal(role != "Cashier", await features.CanUseFeatureAsync(id, "endofday.view"));
                Assert.False(await features.CanUseFeatureAsync(id, "pos.unmapped_qa_operation"));
            }
            output.WriteLine($"{role} active single-role users tested = {assigned.Count}");
        }
        await transaction.RollbackAsync();
        Assert.Null(await db.Users.SingleOrDefaultAsync(u => u.Id == probe.Id));
        output.WriteLine("Owner probe rolled back and verified absent.");
    }
}
