using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Restaurant.Setup;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.ActivityLogs.Commands;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Application.PaymentMethods.Commands;
using Clovent.Restaurant.Application.PaymentMethods.Dtos;
using Clovent.Restaurant.Application.PaymentMethods.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clovent.Desktop.Tests.MasterData;

public sealed class PaymentMethodsViewTests
{
    [Fact]
    public void NewUsesTheGridAndCancelDiscardsTheUnsavedRow()
    {
        OnSta(() =>
        {
            var mediator = new PaymentMediator();
            using var services = BuildServices(mediator);
            using var screen = new PaymentMethodsView(
                services.GetRequiredService<IServiceScopeFactory>(), new CurrentSession(), NullLogger<PaymentMethodsView>.Instance);
            using var host = new Form { ClientSize = new System.Drawing.Size(950, 470) };
            host.Controls.Add(screen);
            host.Show();

            var grid = Assert.IsType<GridView>(Assert.Single(screen.Controls.OfType<GridControl>()).MainView);
            var toolbar = Assert.Single(screen.Controls.OfType<TableLayoutPanel>());
            SimpleButton Button(string caption) => Assert.Single(toolbar.Controls.OfType<SimpleButton>(), button => button.Text == caption);

            Button("New").PerformClick();
            Assert.Equal(1, grid.DataRowCount);
            Assert.True((bool)grid.GetFocusedRowCellValue("Active"));
            Assert.True(Button("Save").Enabled);
            Assert.Empty(host.OwnedForms);
            Assert.IsAssignableFrom<TextEdit>(grid.ActiveEditor).EditValue = "QA Voucher";
            Button("Cancel").PerformClick();
            Assert.Equal(0, grid.DataRowCount);
            Assert.Empty(mediator.Saves);

            Button("New").PerformClick();
            Assert.IsAssignableFrom<TextEdit>(grid.ActiveEditor).EditValue = "QA Wallet";
            CaptureEvidence(screen, "PaymentMethods-New.png");
            Button("Save").PerformClick();
            var save = Assert.Single(mediator.Saves);
            Assert.Equal("QA Wallet", save.Name);
            Assert.True(save.Active);
            Assert.Equal("QA Wallet", grid.GetRowCellValue(0, "Name"));
            Assert.False(Button("Save").Enabled);
            CaptureEvidence(screen, "PaymentMethods-Saved.png");

            var edit = typeof(PaymentMethodsView).GetMethod("BeginInlineEdit",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            edit.Invoke(screen, [grid.GetFocusedRow(), false]);
            Assert.Equal("QA Wallet", Assert.IsAssignableFrom<TextEdit>(grid.ActiveEditor).EditValue);
            grid.ActiveEditor.EditValue = "QA Revised Wallet";
            CaptureEvidence(screen, "PaymentMethods-Edit.png");
            Button("Save").PerformClick();

            Assert.Equal(2, mediator.Saves.Count);
            Assert.Equal("QA Wallet", mediator.Saves[1].Original!.Name);
            Assert.Equal("QA Revised Wallet", grid.GetRowCellValue(0, "Name"));
            Assert.Equal(1, grid.DataRowCount);
        });
    }

    private static void CaptureEvidence(Control screen, string fileName)
    {
        var directory = Environment.GetEnvironmentVariable("CBOS_UI_EVIDENCE_DIR");
        if (string.IsNullOrWhiteSpace(directory))
            return;

        using var image = new System.Drawing.Bitmap(screen.Width, screen.Height);
        screen.DrawToBitmap(image, screen.ClientRectangle);
        image.Save(Path.Combine(directory, fileName), System.Drawing.Imaging.ImageFormat.Png);
    }

    private static ServiceProvider BuildServices(PaymentMediator mediator) => new ServiceCollection()
        .AddSingleton<IMediator>(mediator)
        .AddSingleton<IPaymentMethodManagementAccess>(new AllowAccess())
        .BuildServiceProvider();

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ex; }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "The payment methods window did not finish.");
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class AllowAccess : IPaymentMethodManagementAccess
    {
        public Task<bool> CanAsync(string operation, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task DemandAsync(string operation, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class PaymentMediator : IMediator
    {
        private readonly List<PaymentMethodManagementRow> _items = [];
        public List<SavePaymentMethodCommand> Saves { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is ListPaymentMethodManagementQuery)
                return Task.FromResult((TResponse)(object)(IReadOnlyList<PaymentMethodManagementRow>)_items.ToArray());
            if (request is SavePaymentMethodCommand save)
            {
                Saves.Add(save);
                var method = new PaymentMethodDto(save.Original?.PaymentMethodId ?? Guid.NewGuid(),
                    save.Name, save.Active ? "Active" : "Inactive", save.Original?.CreatedAtUtc ?? DateTimeOffset.UtcNow);
                _items.RemoveAll(row => row.Method.PaymentMethodId == method.PaymentMethodId);
                _items.Add(new PaymentMethodManagementRow(method, 0));
                return Task.FromResult((TResponse)(object)method);
            }
            if (request is RecordActivityCommand)
                return Task.FromResult(default(TResponse)!);
            throw new NotSupportedException(request.GetType().Name);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest =>
            throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish(object notification, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
