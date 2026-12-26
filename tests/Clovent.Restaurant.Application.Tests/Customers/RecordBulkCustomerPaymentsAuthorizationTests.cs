using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Clovent.Identity.Application.Authorization;
using Clovent.MasterData.Shared.ValueObjects;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.Customers.Commands;
using Clovent.Restaurant.Application.Tests.TestSupport;
using Clovent.Restaurant.Customers;
using Xunit;

namespace Clovent.Restaurant.Application.Tests.Customers;

public sealed class RecordBulkCustomerPaymentsAuthorizationTests
{
    [Theory]
    [InlineData("menu.customerreceivables", "feature.customerreceivables.view", "feature.customerreceivables.export")]
    [InlineData("feature.pos.collect", "feature.customers.payment")]
    [InlineData("menu.customerreceivables", "feature.customerreceivables.view")]
    [InlineData("menu.customerreceivables")]
    public async Task Handle_DeniedPermissions_ThrowsUnauthorizedAndLeavesZeroPostings(params string[] grantedCodes)
    {
        var customerRepo = new FakeCustomerRepository();
        var ledgerRepo = new FakeCustomerLedgerEntryRepository();
        var customerA = CreateActiveCustomer("CUST-A", "Alpha Foods", 500m);
        var customerB = CreateActiveCustomer("CUST-B", "Beta Grill", 300m);
        await customerRepo.AddAsync(customerA);
        await customerRepo.AddAsync(customerB);

        var userId = Guid.NewGuid();
        var auth = new StubAuthorizationService(userId, grantedCodes);
        var ctx = new StubExecutionContextAccessor(userId);

        var handler = new RecordBulkCustomerPaymentsCommandHandler(
            customerRepo,
            ledgerRepo,
            new FakeOrderRepository(),
            new FakePaymentRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            executionContext: ctx,
            authorizationService: auth);

        var cmd = new RecordBulkCustomerPaymentsCommand(
            [
                new BulkCustomerPaymentItem(customerA.Id.Value, 100m, "Card", "REF-1", "Note 1"),
                new BulkCustomerPaymentItem(customerB.Id.Value, 50m, "Bank Transfer", "REF-2", "Note 2")
            ],
            BatchReference: "BATCH-DENIED-01");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(cmd, CancellationToken.None));

        Assert.Empty(await ledgerRepo.GetByCustomerIdAsync(customerA.Id));
        Assert.Empty(await ledgerRepo.GetByCustomerIdAsync(customerB.Id));
        Assert.Equal(500m, (await customerRepo.GetByIdAsync(customerA.Id))!.OutstandingBalance);
        Assert.Equal(300m, (await customerRepo.GetByIdAsync(customerB.Id))!.OutstandingBalance);
    }

    [Fact]
    public async Task Handle_UnauthenticatedUser_ThrowsUnauthorizedAndLeavesZeroPostings()
    {
        var customerRepo = new FakeCustomerRepository();
        var ledgerRepo = new FakeCustomerLedgerEntryRepository();
        var customer = CreateActiveCustomer("CUST-U", "Unauth Test", 250m);
        await customerRepo.AddAsync(customer);

        var auth = new StubAuthorizationService(Guid.NewGuid(), ["menu.customerreceivables", "feature.pos.collect"]);
        var ctx = new StubExecutionContextAccessor(userId: null);

        var handler = new RecordBulkCustomerPaymentsCommandHandler(
            customerRepo,
            ledgerRepo,
            new FakeOrderRepository(),
            new FakePaymentRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            executionContext: ctx,
            authorizationService: auth);

        var cmd = new RecordBulkCustomerPaymentsCommand(
            [new BulkCustomerPaymentItem(customer.Id.Value, 100m, "Card")],
            BatchReference: "BATCH-UNAUTH-01");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(cmd, CancellationToken.None));

        Assert.Empty(await ledgerRepo.GetByCustomerIdAsync(customer.Id));
        Assert.Equal(250m, (await customerRepo.GetByIdAsync(customer.Id))!.OutstandingBalance);
    }

    [Theory]
    [InlineData("feature.pos.collect")]
    [InlineData("feature.customers.payment")]
    public async Task Handle_ReceivablesMenuAndCollectOrPaymentPermission_SucceedsAndPreservesAuditIdentity(string collectionPermission)
    {
        var customerRepo = new FakeCustomerRepository();
        var ledgerRepo = new FakeCustomerLedgerEntryRepository();
        var customerA = CreateActiveCustomer("CUST-A", "Alpha Foods", 500m);
        var customerB = CreateActiveCustomer("CUST-B", "Beta Grill", 300m);
        await customerRepo.AddAsync(customerA);
        await customerRepo.AddAsync(customerB);

        var userId = Guid.NewGuid();
        var auth = new StubAuthorizationService(userId, ["menu.customerreceivables", collectionPermission]);
        var ctx = new StubExecutionContextAccessor(userId);

        var handler = new RecordBulkCustomerPaymentsCommandHandler(
            customerRepo,
            ledgerRepo,
            new FakeOrderRepository(),
            new FakePaymentRepository(),
            new FakePaymentMethodRepository(),
            new FakeCustomerPaymentAllocationRepository(),
            executionContext: ctx,
            authorizationService: auth);

        var cmd = new RecordBulkCustomerPaymentsCommand(
            [
                new BulkCustomerPaymentItem(customerA.Id.Value, 200m, "Card", "REF-A", "Partial payment"),
                new BulkCustomerPaymentItem(customerB.Id.Value, 300m, "Bank Transfer", "REF-B", "Full settlement")
            ],
            BatchReference: "BATCH-OK-01");

        var result = await handler.Handle(cmd, CancellationToken.None);

        Assert.Equal("BATCH-OK-01", result.BatchReference);
        Assert.Equal(2, result.TotalPayments);
        Assert.Equal(500m, result.TotalReceived);
        Assert.Equal(500m, result.TotalAppliedToReceivables);
        Assert.Equal(0m, result.TotalNewAdvances);

        var entriesA = await ledgerRepo.GetByCustomerIdAsync(customerA.Id);
        var entryA = Assert.Single(entriesA);
        Assert.Equal("REF-A", entryA.Reference);
        Assert.Equal(200m, entryA.Credit);
        Assert.Contains("[Batch BATCH-OK-01]", entryA.Description);

        var entriesB = await ledgerRepo.GetByCustomerIdAsync(customerB.Id);
        var entryB = Assert.Single(entriesB);
        Assert.Equal("REF-B", entryB.Reference);
        Assert.Equal(300m, entryB.Credit);
        Assert.Contains("[Batch BATCH-OK-01]", entryB.Description);

        Assert.Equal(300m, (await customerRepo.GetByIdAsync(customerA.Id))!.OutstandingBalance);
        Assert.Equal(0m, (await customerRepo.GetByIdAsync(customerB.Id))!.OutstandingBalance);

        // Verify authorization was evaluated strictly against the authenticated user identity,
        // including forwarding into nested RecordCustomerPaymentCommandHandler checks.
        Assert.NotEmpty(auth.CheckedUserIds);
        Assert.All(auth.CheckedUserIds, id => Assert.Equal(userId, id));
        Assert.Contains(collectionPermission, auth.CheckedPermissions, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("menu.customerreceivables", auth.CheckedPermissions, StringComparer.OrdinalIgnoreCase);
    }

    private static Customer CreateActiveCustomer(string code, string name, decimal openingBalance)
    {
        return Customer.Create(
            EntityCode.Create(code),
            name,
            "0300-0000000",
            "Test Street",
            null,
            openingBalance,
            10000m,
            "RC19 auth test");
    }

    private sealed class StubExecutionContextAccessor(Guid? userId) : IExecutionContextAccessor
    {
        public IExecutionContext? Current { get; } = new StubExecutionContext(userId);
    }

    private sealed class StubExecutionContext(Guid? userId) : IExecutionContext
    {
        public Guid? UserId { get; } = userId;
        public Guid? TenantId => null;
        public Guid? OrganizationId => null;
        public Guid? CompanyId => null;
        public Guid? BranchId => null;
        public string? Language => "en";
        public string? Currency => "PKR";
        public TimeZoneInfo? TimeZone => TimeZoneInfo.Utc;
        public CultureInfo? Culture => CultureInfo.InvariantCulture;
        public Guid CorrelationId { get; } = Guid.NewGuid();
        public Guid RequestId { get; } = Guid.NewGuid();
        public DateTimeOffset ExecutionTimestamp { get; } = DateTimeOffset.UtcNow;
    }

    private sealed class StubAuthorizationService(Guid expectedUserId, IEnumerable<string> grantedCodes) : IAuthorizationService
    {
        private readonly HashSet<string> _granted = new(grantedCodes, StringComparer.OrdinalIgnoreCase);
        public List<Guid> CheckedUserIds { get; } = [];
        public List<string> CheckedPermissions { get; } = [];

        public Task<IReadOnlyCollection<string>> GetPermissionCodesAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            CheckedUserIds.Add(userId);
            IReadOnlyCollection<string> codes = userId == expectedUserId ? _granted : [];
            return Task.FromResult(codes);
        }

        public Task<bool> HasPermissionAsync(Guid userId, string permissionCode, CancellationToken cancellationToken = default)
        {
            CheckedUserIds.Add(userId);
            CheckedPermissions.Add(permissionCode);
            return Task.FromResult(userId == expectedUserId && _granted.Contains(permissionCode));
        }

        public Task<bool> HasRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<bool> SatisfiesPolicyAsync(Guid userId, string policyName, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}
