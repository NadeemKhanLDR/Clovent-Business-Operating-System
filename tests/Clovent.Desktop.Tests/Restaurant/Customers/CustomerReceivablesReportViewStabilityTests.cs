using System.Runtime.ExceptionServices;
using Clovent.Desktop.Forms.Base.Appearance;
using Clovent.Desktop.Restaurant.Customers;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Customers;

public sealed class CustomerReceivablesReportViewStabilityTests
{
    private sealed class SlowOrEmptyMediator : IMediator
    {
        public bool Started { get; private set; }
        public bool Cancelled { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request.GetType().Name != "GetCustomerReceivablesReportQuery")
                return Task.FromResult(default(TResponse)!);

            Started = true;
            var pending = new TaskCompletionSource<TResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            cancellationToken.Register(() =>
            {
                Cancelled = true;
                pending.TrySetCanceled(cancellationToken);
            });
            return pending.Task;
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest =>
            Task.CompletedTask;

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            Task.FromResult<object?>(null);

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task Publish(object notification, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification =>
            Task.CompletedTask;
    }

    private sealed class AllowAllFeaturePolicy : IFeatureAuthorizationPolicy
    {
        public Task<bool> CanUseFeatureAsync(Guid userId, string featureCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    [Fact]
    public void CustomerReceivablesReportView_ImmediateDisposeAndAppearanceChange_DoesNotThrowObjectDisposed()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var services = new ServiceCollection();
                var mediator = new SlowOrEmptyMediator();
                services.AddSingleton<IMediator>(mediator);
                services.AddScoped<IFeatureAuthorizationPolicy>(_ => new AllowAllFeaturePolicy());
                using var provider = services.BuildServiceProvider();
                var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
                var session = new CurrentSession();
                session.SignIn(Guid.NewGuid(), Guid.NewGuid(), "Manager", "mgr");

                var view = new CustomerReceivablesReportView(scopeFactory, session);
                view.CreateControl();
                Assert.True(mediator.Started);
                view.Dispose();
                Assert.True(mediator.Cancelled);

                // Raising AppearanceManager.Save after Dispose must not hit a disposed view
                AppearanceManager.Save(AppearanceManager.Rules);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
