using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.Payments.Commands;
using Clovent.Restaurant.Customers;

namespace Clovent.Restaurant.Application.Tests.TestSupport;

internal sealed class CreditPaymentTestApproval : IFeatureAuthorizationPolicy
{
    public Guid ActorId { get; } = Guid.NewGuid();
    public Guid ManagerId { get; } = Guid.NewGuid();
    public Guid SessionId { get; } = Guid.NewGuid();
    public ExecutionContextAccessor Context { get; } = new();
    public AdjustableClock Clock { get; } = new();
    public IManagerApprovalTokenService Tokens { get; }
    public FakeActivityLogEntryRepository Audit { get; } = new();

    public CreditPaymentTestApproval() =>
        Tokens = new ManagerApprovalTokenService(new EphemeralApprovalSigningKeyProvider(), Clock);

    public IDisposable SignIn(Guid? actor = null, Guid? session = null) =>
        Context.BeginScope(new PlatformExecutionContext
        {
            UserId = actor ?? ActorId,
            CorrelationId = session ?? SessionId
        });

    public RecordPaymentCommand Approve(RecordPaymentCommand command, Customer customer)
    {
        command = command with { IdempotencyKey = command.IdempotencyKey ?? Guid.NewGuid().ToString("N") };
        return command with
        {
            ApprovingUserId = ManagerId,
            ApprovalToken = Tokens.IssueApprovalToken(ActorId, ManagerId, RecordPaymentCommand.CreditApprovalFeature,
                command.GetCreditApprovalTarget(customer.Id.Value, customer.OutstandingBalance, customer.CreditLimit, SessionId))
        };
    }

    public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken) =>
        Task.FromResult(userId == ManagerId && featureCode == RecordPaymentCommand.CreditApprovalFeature);

    public sealed class AdjustableClock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now += duration;
    }
}
