using Clovent.Desktop.Forms.Base;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>Preview of a formatted receipt (see <see cref="ReceiptFormatter"/>), with a Print action backed by <see cref="ReceiptPrintDocument"/>. Control tree lives in <c>ReceiptPreviewForm.Designer.cs</c>; this file holds behavior only.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class ReceiptPreviewForm : DevExpress.XtraEditors.XtraForm
{
    private const string PlacementKey = nameof(ReceiptPreviewForm);

    private readonly string _receiptText;
    private Func<CancellationToken, Task<bool>>? _simulatedPrintHandler;
    private CancellationTokenSource? _printCts;
    private bool _isPrinting;

    internal bool DidPrintSucceed { get; private set; }
    internal string AuditAction { get; private set; } = "Receipt Preview";
    internal string? LastPrintError { get; private set; }

    internal void SetSimulatedPrintHandler(Func<CancellationToken, Task<bool>>? simulatedPrintHandler)
    {
        _simulatedPrintHandler = simulatedPrintHandler;
    }

    internal static ReceiptPreviewForm ForInvoice(string number, string text)
    {
        var form = new ReceiptPreviewForm(text) { Text = $"Invoice {number} — original sale" };
        form._printButton.Enabled = form._printButton.Visible = false;
        form.AcceptButton = form._closeButton;
        return form;
    }

    /// <summary>Builds the preview.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public ReceiptPreviewForm()
    {
        _receiptText = null!;

        InitializeComponent();
    }

    /// <summary>Builds the preview for <paramref name="receiptText"/> (the already-formatted receipt body).</summary>
    public ReceiptPreviewForm(string receiptText) : base()
    {
        InitializeComponent();

        _receiptText = receiptText;

        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
            return;

        _textEdit.Text = receiptText;
        WindowPlacementStore.Restore(this, PlacementKey);
    }

    /// <summary>
    /// The Designer's ClientSize/MinimumSize are 96-DPI logical values - this
    /// app has no AutoScaleMode, so the DPI-grown monospace text and AutoSize
    /// buttons need the form scaled by its actual device DPI or they clip.
    /// </summary>
    private void ReceiptPreviewForm_Load(object? sender, EventArgs e)
    {
        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
            return;

        ClientSize = new Size(
            Clovent.Desktop.Forms.Base.DesktopDpi.Scale(416, this),
            Clovent.Desktop.Forms.Base.DesktopDpi.Scale(481, this));
        MinimumSize = new Size(
            Clovent.Desktop.Forms.Base.DesktopDpi.Scale(360, this),
            Clovent.Desktop.Forms.Base.DesktopDpi.Scale(420, this));
    }
    private void ReceiptPreviewForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        try
        {
            _printCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        if (Clovent.Desktop.Forms.Base.DesignModeHelper.IsInDesignMode)
            return;
        WindowPlacementStore.Save(this, PlacementKey);
    }

    private async void PrintButton_Click(object? sender, EventArgs e) => await PrintAsync();

    internal async Task PrintAsync(CancellationToken cancellationToken = default)
    {
        if (_isPrinting || !_printButton.Enabled)
            return;

        _isPrinting = true;
        SetPrintButtonEnabled(false);
        using var printCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _printCts = printCts;

        try
        {
            var simulatedHandler = _simulatedPrintHandler;
            if (simulatedHandler is not null)
            {
                var succeeded = await simulatedHandler(printCts.Token);
                if (succeeded)
                {
                    DidPrintSucceed = true;
                    AuditAction = "Print Submitted";
                    LastPrintError = null;
                    ShowStatus("Print submitted to simulated printer.", Color.DarkGreen);
                }
                else
                {
                    if (!DidPrintSucceed)
                        AuditAction = "Print Cancelled";
                    LastPrintError = null;
                    ShowStatus("Print cancelled.", SystemColors.GrayText);
                }

                return;
            }

            using var document = new ReceiptPrintDocument(_receiptText);
            _printDialog.Document = document;

            if (_printDialog.ShowDialog(this) == DialogResult.OK)
            {
                document.Print();
                DidPrintSucceed = true;
                AuditAction = "Print Submitted";
                LastPrintError = null;
                ShowStatus("Print submitted.", Color.DarkGreen);
            }
            else
            {
                if (!DidPrintSucceed)
                    AuditAction = "Print Cancelled";
                LastPrintError = null;
                ShowStatus("Print cancelled.", SystemColors.GrayText);
            }
        }
        catch (OperationCanceledException)
        {
            if (!DidPrintSucceed)
                AuditAction = "Print Cancelled";
            LastPrintError = null;
            ShowStatus("Print cancelled.", SystemColors.GrayText);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (!DidPrintSucceed)
                AuditAction = "Print Failed";
            LastPrintError = ex.Message;
            ShowStatus($"Print failed: {ex.Message}", Color.Firebrick);
        }
        finally
        {
            if (ReferenceEquals(_printCts, printCts))
                _printCts = null;

            _isPrinting = false;
            SetPrintButtonEnabled(true);
        }
    }

    private void ShowStatus(string message, Color color)
    {
        if (IsDisposed || Disposing)
            return;

        if (IsHandleCreated && InvokeRequired)
        {
            BeginInvoke(() => ShowStatus(message, color));
            return;
        }

        _statusLabel.Text = message;
        _statusLabel.Appearance.ForeColor = color;
        _statusLabel.Visible = true;
    }

    private void SetPrintButtonEnabled(bool enabled)
    {
        if (IsDisposed || Disposing)
            return;

        if (IsHandleCreated && InvokeRequired)
        {
            BeginInvoke(() => SetPrintButtonEnabled(enabled));
            return;
        }

        _printButton.Enabled = enabled;
    }
}
