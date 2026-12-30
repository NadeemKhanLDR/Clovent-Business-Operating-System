using Clovent.Desktop.Forms.Base;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>Preview of a formatted receipt (see <see cref="ReceiptFormatter"/>), with a Print action backed by <see cref="ReceiptPrintDocument"/>. Control tree lives in <c>ReceiptPreviewForm.Designer.cs</c>; this file holds behavior only.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class ReceiptPreviewForm : DevExpress.XtraEditors.XtraForm
{
    private const string PlacementKey = nameof(ReceiptPreviewForm);

    private readonly string _receiptText;
    private Func<int, CancellationToken, Task<bool>>? _simulatedPrintHandler;
    private bool _usesCopyAwareHandler;
    private Func<int, string, string?, Task>? _printAttemptCompletedHandler;
    private CancellationTokenSource? _printCts;
    private bool _isPrinting;
    private int _nextCopyNumber = 1;
    private long _lastClickCompletedTick;
    private const long RapidDoubleClickCooldownMs = 350;

    internal bool DidPrintSucceed { get; private set; }
    internal string AuditAction { get; private set; } = "Receipt Preview";
    internal string? LastPrintError { get; private set; }
    internal int SuccessfulPrintCount { get; private set; }
    internal int LastCopyNumber { get; private set; }
    internal int NextCopyNumber => _nextCopyNumber;

    internal void SetStartingCopyNumber(int startingCopyNumber)
    {
        if (startingCopyNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(startingCopyNumber), "Starting copy number must be at least 1.");
        _nextCopyNumber = startingCopyNumber;
    }

    internal void SetSimulatedPrintHandler(Func<CancellationToken, Task<bool>>? simulatedPrintHandler)
    {
        _usesCopyAwareHandler = false;
        _simulatedPrintHandler = simulatedPrintHandler is null
            ? null
            : (_, ct) => simulatedPrintHandler(ct);
    }

    internal void SetSimulatedPrintHandler(Func<int, CancellationToken, Task<bool>>? simulatedPrintHandler)
    {
        _usesCopyAwareHandler = simulatedPrintHandler is not null;
        _simulatedPrintHandler = simulatedPrintHandler;
    }

    internal void SetPrintAttemptCompletedHandler(Func<int, string, string?, Task>? handler)
    {
        _printAttemptCompletedHandler = handler;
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

        // Measure the longest monospace line. Narrow screens and unusually long
        // descriptions wrap in the preview only, leaving the print text intact.
        var longestLine = _receiptText.Split('\n').MaxBy(line => line.Length) ?? string.Empty;
        var lineWidth = TextRenderer.MeasureText(longestLine.TrimEnd('\r'), _textEdit.Font,
            Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
        var desiredWidth = Math.Max(DesktopDpi.Scale(416, this),
            lineWidth + SystemInformation.VerticalScrollBarWidth + DesktopDpi.Scale(24, this));
        var workArea = Screen.FromControl(this).WorkingArea.Size;
        var frame = Size - ClientSize;
        MinimumSize = new Size(
            Math.Min(DesktopDpi.Scale(360, this), workArea.Width),
            Math.Min(DesktopDpi.Scale(420, this), workArea.Height));
        ClientSize = new Size(
            Math.Min(desiredWidth, workArea.Width - frame.Width),
            Math.Min(DesktopDpi.Scale(481, this), workArea.Height - frame.Height));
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

    private async void PrintButton_Click(object? sender, EventArgs e)
    {
        if (_isPrinting)
            return;

        if (_lastClickCompletedTick != 0 &&
            Environment.TickCount64 - _lastClickCompletedTick < RapidDoubleClickCooldownMs)
            return;

        await PrintAsync();
    }

    internal async Task PrintAsync(CancellationToken cancellationToken = default)
    {
        if (_isPrinting || !_printButton.Enabled)
            return;

        _isPrinting = true;
        SetPrintButtonEnabled(false);
        using var printCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _printCts = printCts;

        var attemptCopyNumber = _nextCopyNumber;
        var completedAction = "Print Cancelled";
        string? completedError = null;
        var reportedCopyNumber = 0;

        try
        {
            var simulatedHandler = _simulatedPrintHandler;
            if (simulatedHandler is not null)
            {
                var succeeded = await simulatedHandler(attemptCopyNumber, printCts.Token);
                if (succeeded)
                {
                    _nextCopyNumber = attemptCopyNumber + 1;
                    SuccessfulPrintCount++;
                    LastCopyNumber = attemptCopyNumber;
                    reportedCopyNumber = attemptCopyNumber;
                    DidPrintSucceed = true;
                    AuditAction = "Print Submitted";
                    completedAction = "Print Submitted";
                    LastPrintError = null;
                    ShowStatus(
                        _usesCopyAwareHandler
                            ? $"Print submitted to simulated printer (Copy #{attemptCopyNumber})."
                            : "Print submitted to simulated printer.",
                        Color.DarkGreen);
                }
                else
                {
                    if (!DidPrintSucceed)
                        AuditAction = "Print Cancelled";
                    completedAction = "Print Cancelled";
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
                _nextCopyNumber = attemptCopyNumber + 1;
                SuccessfulPrintCount++;
                LastCopyNumber = attemptCopyNumber;
                reportedCopyNumber = attemptCopyNumber;
                DidPrintSucceed = true;
                AuditAction = "Print Submitted";
                completedAction = "Print Submitted";
                LastPrintError = null;
                ShowStatus(
                    SuccessfulPrintCount > 1
                        ? $"Print submitted (Copy #{attemptCopyNumber})."
                        : "Print submitted.",
                    Color.DarkGreen);
            }
            else
            {
                if (!DidPrintSucceed)
                    AuditAction = "Print Cancelled";
                completedAction = "Print Cancelled";
                LastPrintError = null;
                ShowStatus("Print cancelled.", SystemColors.GrayText);
            }
        }
        catch (OperationCanceledException)
        {
            if (!DidPrintSucceed)
                AuditAction = "Print Cancelled";
            completedAction = "Print Cancelled";
            LastPrintError = null;
            ShowStatus("Print cancelled.", SystemColors.GrayText);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (!DidPrintSucceed)
                AuditAction = "Print Failed";
            completedAction = "Print Failed";
            completedError = ex.Message;
            LastPrintError = ex.Message;
            ShowStatus($"Print failed: {ex.Message}", Color.Firebrick);
        }
        finally
        {
            var attemptHandler = _printAttemptCompletedHandler;
            if (attemptHandler is not null)
            {
                try
                {
                    await attemptHandler(reportedCopyNumber, completedAction, completedError);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    System.Diagnostics.Trace.TraceWarning("Print attempt audit handler failed: {0}", ex.Message);
                }
            }

            if (ReferenceEquals(_printCts, printCts))
                _printCts = null;

            _lastClickCompletedTick = Environment.TickCount64;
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
        _statusLabel.MinimumSize = new Size(0,
            _statusLabel.Font.Height + _statusLabel.Padding.Vertical + DesktopDpi.Scale(6, this));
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
