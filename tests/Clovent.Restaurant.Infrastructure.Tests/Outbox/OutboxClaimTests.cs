using Clovent.Restaurant.Infrastructure.Repositories;
using Clovent.Restaurant.Infrastructure.Tests.TestSupport;
using Clovent.Restaurant.Outbox;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clovent.Restaurant.Infrastructure.Tests.Outbox;

public sealed class OutboxClaimTests : SqliteTestBase
{
    [Fact]
    public async Task LosingWorkerDoesNotDispatchRolledBackBatch()
    {
        await using var first = CreateContext();
        var message = OutboxMessage.Create("AnalyticsEvent", "Order", "test", "qa", "{}");
        first.OutboxMessages.Add(message);
        await first.SaveChangesAsync();
        await using var other = CreateContext();
        var contender = new OutboxRepository(other);
        // Simulate a competing claim between reading candidates and saving them.
        other.SavingChanges += (_, _) =>
        {
            message.MarkProcessing(DateTimeOffset.UtcNow);
            first.SaveChanges();
        };
        Assert.Empty(await contender.ClaimMessagesAsync(1));
        Assert.Empty(other.ChangeTracker.Entries<OutboxMessage>());
        await using var check = CreateContext();
        Assert.Equal(OutboxMessageStatus.Processing, (await check.OutboxMessages.SingleAsync()).Status);
    }
}
