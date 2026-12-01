using Clovent.Identity.Application.Authorization;
using Clovent.Platform.Execution;
using Clovent.Restaurant.Application.Refunds.Commands;
using Clovent.Restaurant.Application.Refunds.Dtos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clovent.Restaurant.Infrastructure.Tests.TestSupport;

internal sealed class RefundTestAuthorization : IFeatureAuthorizationPolicy
{
    internal static readonly Guid ManagerId = Guid.NewGuid();

    internal static void Register(IServiceCollection services)
    {
        services.TryAddSingleton<IExecutionContextAccessor, ExecutionContextAccessor>();
        services.AddSingleton<IFeatureAuthorizationPolicy, RefundTestAuthorization>();
        services.AddSingleton<IManagerApprovalTokenService, ManagerApprovalTokenService>();
    }

    internal static async Task<RefundDto> SendRefundAsync(IServiceProvider services, ProcessRefundCommand command)
    {
        var accessor = services.GetRequiredService<IExecutionContextAccessor>();
        var interactive = services.GetService<IInteractiveScopeProvider>()?.GetCurrentContext();
        using var session = interactive is null && accessor.Current is null
            ? accessor.BeginScope(new PlatformExecutionContext { UserId = command.CashierId })
            : null;
        var tokens = services.GetRequiredService<IManagerApprovalTokenService>();
        return await services.GetRequiredService<IMediator>().Send(command with
        {
            ApprovingUserId = ManagerId,
            ApprovalToken = tokens.IssueApprovalToken(command.CashierId, ManagerId, ProcessRefundCommand.ApprovalFeature, command.GetApprovalTarget())
        });
    }

    public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken) =>
        Task.FromResult(userId == ManagerId && featureCode == ProcessRefundCommand.ApprovalFeature);
}
