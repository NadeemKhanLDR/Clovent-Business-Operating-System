using Clovent.Identity.Branches;
using Clovent.Identity.Companies;
using Clovent.Identity.Users;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.Customers.Commands;
using MediatR;

namespace Clovent.Desktop.Sessions;

internal sealed class RestaurantExecutionScope(
    ICurrentSession session,
    IExecutionContextAccessor contextAccessor,
    IUserRepository users,
    ICompanyRepository companies,
    IBranchRepository branches)
{
    public async Task<IExecutionContext?> ResolveAsync(CancellationToken cancellationToken)
    {
        if (!session.IsAuthenticated || session.UserId is not { } userId)
            return null;

        var sessionId = session.SessionId;
        var user = await users.GetByIdAsync(new UserId(userId), cancellationToken).ConfigureAwait(false);
        if (user is null || user.Status != UserStatus.Active || user.CompanyId is not { } companyId)
            return null;

        var company = await companies.GetByIdAsync(companyId, cancellationToken).ConfigureAwait(false);
        if (company is null || company.Status != CompanyStatus.Active)
            return null;

        if (user.BranchId is { } branchId)
        {
            var branch = await branches.GetByIdAsync(branchId, cancellationToken).ConfigureAwait(false);
            if (branch is null || branch.CompanyId != companyId || branch.Status != BranchStatus.Active)
                return null;
        }

        if (!session.IsAuthenticated || session.SessionId != sessionId || session.UserId != userId)
            return null;

        return new PlatformExecutionContext
        {
            UserId = userId,
            OrganizationId = company.OrganizationId.Value,
            CompanyId = companyId.Value,
            BranchId = user.BranchId?.Value
        };
    }

    public IDisposable Begin(IExecutionContext context) => contextAccessor.BeginScope(context);
}

internal sealed class RestaurantExecutionScopeBehavior<TRequest, TResponse>(
    RestaurantExecutionScope scope, IExecutionContextAccessor contextAccessor) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var reqAssembly = typeof(TRequest).Assembly;
        if ((reqAssembly != typeof(CreateCustomerCommand).Assembly &&
             reqAssembly != typeof(Clovent.Identity.Application.Roles.Commands.CreateRoleCommand).Assembly) ||
            contextAccessor.Current is not null)
            return await next().ConfigureAwait(false);

        var context = await scope.ResolveAsync(cancellationToken).ConfigureAwait(false);
        if (context is null && request is IRequireCompanyScope)
            throw new ScopeUnresolvedException("An active company assignment is required.");

        using var operation = context is null ? null : scope.Begin(context);
        return await next().ConfigureAwait(false);
    }
}
