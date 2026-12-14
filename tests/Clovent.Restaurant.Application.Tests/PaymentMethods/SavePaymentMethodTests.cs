using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.Application.PaymentMethods.Queries;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.PaymentMethods;
using Clovent.Restaurant.PaymentMethods.ValueObjects;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.PaymentMethods;

public sealed class SavePaymentMethodTests
{
    [Fact]
    public async Task CreateDefaultsAndExplicitInactiveSaveKeepTheNormalizedName()
    {
        var repository = new FakePaymentMethodRepository();
        var handler = new SavePaymentMethodCommandHandler(repository, new Access("create", "deactivate"));

        var active = await handler.Handle(new(null, "QA Voucher", true), default);
        var inactive = await handler.Handle(new(null, "  QA Gift Card  ", false), default);

        Assert.Equal("Active", active.Status);
        Assert.Equal("Inactive", inactive.Status);
        Assert.Equal("QA Gift Card", inactive.Name);
    }

    [Fact]
    public async Task DuplicateNameIsRejectedAcrossActiveAndInactiveMethods()
    {
        var repository = new FakePaymentMethodRepository();
        var handler = new SavePaymentMethodCommandHandler(repository, new Access("create", "deactivate"));
        await handler.Handle(new(null, "QA Voucher", false), default);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(null, " qa voucher ", true), default));
        Assert.Single(await repository.GetAllAsync());
    }

    [Fact]
    public async Task EditingStatusWithoutPermissionDoesNotPartiallyRename()
    {
        var repository = new FakePaymentMethodRepository();
        var existing = PaymentMethod.Create(PaymentMethodName.Create("QA Voucher"));
        repository.Add(existing);
        var handler = new SavePaymentMethodCommandHandler(repository, new Access("edit"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new(PaymentMethodDto.FromDomain(existing), "Renamed voucher", false), default));

        Assert.Equal("QA Voucher", existing.Name.Value);
    }

    [Fact]
    public async Task ReactivatingKeepsIdentityAndRejectsAStaleEdit()
    {
        var repository = new FakePaymentMethodRepository();
        var existing = PaymentMethod.Create(PaymentMethodName.Create("QA Voucher"));
        existing.Deactivate();
        repository.Add(existing);
        var handler = new SavePaymentMethodCommandHandler(repository, new Access("edit", "activate"));
        var original = PaymentMethodDto.FromDomain(existing);
        var updated = await handler.Handle(new(original, "QA Voucher", true), default);

        Assert.Equal(original.PaymentMethodId, updated.PaymentMethodId);
        Assert.Equal("Active", updated.Status);
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(original, "QA Renamed", true), default));
    }

    [Fact]
    public async Task RequiredMethodsCannotBeRenamedOrDeactivated()
    {
        var repository = new FakePaymentMethodRepository();
        var method = PaymentMethod.Create(PaymentMethodName.Create(PaymentMethod.RequiredCoreNames[0]));
        repository.Add(method);
        var handler = new SavePaymentMethodCommandHandler(repository, new Access("edit", "deactivate"));
        var original = PaymentMethodDto.FromDomain(method);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(original, "Custom cash", true), default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new(original, original.Name, false), default));
        Assert.Equal(original, PaymentMethodDto.FromDomain(method));
    }

    [Fact]
    public async Task TransactionHistoryRequiresPermissionBeforeReadingFinancialRows()
    {
        var reader = new Reader();
        var handler = new ListPaymentMethodTransactionsQueryHandler(reader, new Access());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(new(Guid.NewGuid(), 0), default));
        Assert.Empty(reader.Requests);
    }

    [Fact]
    public async Task HistoryUsesStableMethodIdAndDoesNotChangeSplitLegAmounts()
    {
        var reader = new Reader();
        var handler = new ListPaymentMethodTransactionsQueryHandler(reader, new Access("viewtransactions"));
        var methodId = Guid.NewGuid();
        var rows = await handler.Handle(new(methodId, 2), default);

        Assert.Equal((methodId, 100, 51), Assert.Single(reader.Requests));
        Assert.Equal(12.37m, Assert.Single(rows).Amount);
    }

    private sealed class Access(params string[] allowed) : IPaymentMethodManagementAccess
    {
        public Task<bool> CanAsync(string operation, CancellationToken cancellationToken) =>
            Task.FromResult(allowed.Contains(operation));

        public async Task DemandAsync(string operation, CancellationToken cancellationToken)
        {
            if (!await CanAsync(operation, cancellationToken))
                throw new UnauthorizedAccessException(operation);
        }
    }

    private sealed class Reader : IPaymentMethodTransactionReader
    {
        public List<(Guid, int, int)> Requests { get; } = [];

        public Task<IReadOnlyDictionary<Guid, int>> CountAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int>());

        public Task<IReadOnlyList<PaymentMethodTransaction>> ReadAsync(PaymentMethodId methodId, int skip, int take, CancellationToken cancellationToken)
        {
            Requests.Add((methodId.Value, skip, take));
            return Task.FromResult<IReadOnlyList<PaymentMethodTransaction>>(
                [new(Guid.NewGuid(), "QA-1001", 12.37m, false, DateTimeOffset.UtcNow)]);
        }
    }
}
