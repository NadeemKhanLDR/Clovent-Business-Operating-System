using System.Windows.Forms;
using Clovent.Platform.Configuration;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Commissioning.UI;

/// <summary>
/// System and Support Information dialog showing non-sensitive diagnostics.
/// Implements Requirement 38. Safe for export and clipboard sharing with technical support engineers.
/// </summary>
public partial class SupportDiagnosticsForm : XtraForm
{
    private readonly SystemDiagnosticsService _diagnosticsService = new(
        circuitBreakerRegistry: Clovent.Desktop.Program.Services?.GetService(typeof(Clovent.Platform.CircuitBreakers.ICircuitBreakerRegistry)) as Clovent.Platform.CircuitBreakers.ICircuitBreakerRegistry,
        printQuarantineStore: Clovent.Desktop.Program.Services?.GetService(typeof(Clovent.Platform.Printing.IPrintJobQuarantineStore)) as Clovent.Platform.Printing.IPrintJobQuarantineStore);

    private readonly Func<int, CancellationToken, Task<string>> _buildDiagnosticsReportAsync;
    private readonly CancellationTokenSource _refreshLifetime = new();
    private readonly CancellationToken _refreshCancellation;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportDiagnosticsForm"/> class.
    /// </summary>
    public SupportDiagnosticsForm() : this(null)
    {
    }

    internal SupportDiagnosticsForm(Func<int, CancellationToken, Task<string>>? buildDiagnosticsReportAsync)
    {
        _refreshCancellation = _refreshLifetime.Token;
        _buildDiagnosticsReportAsync = buildDiagnosticsReportAsync ?? _diagnosticsService.BuildDiagnosticsReportAsync;
        InitializeComponent();

        if (DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
        {
            return;
        }

        Load += SupportDiagnosticsForm_Load;
        btnCopy.Click += BtnCopy_Click;
        btnSave.Click += BtnSave_Click;
        btnRefresh.Click += BtnRefresh_Click;
    }

    private async void SupportDiagnosticsForm_Load(object? sender, EventArgs e)
    {
        await RefreshDiagnosticsAsync();
    }

    private async void BtnRefresh_Click(object? sender, EventArgs e)
    {
        await RefreshDiagnosticsAsync();
    }

    private async void BtnSave_Click(object? sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(memoDiagnostics.Text))
            {
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "Export Support Bundle or Diagnostics Report",
                Filter = "Support Bundle (*.zip)|*.zip|Text Report (*.txt)|*.txt|All Files (*.*)|*.*",
                FileName = $"cbos-support-bundle-{DateTime.UtcNow:yyyyMMdd-HHmmss}.zip"
            };

            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                if (sfd.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    await _diagnosticsService.ExportSupportBundleAsync(sfd.FileName, DeviceDpi);
                }
                else
                {
                    AtomicFileWriter.WriteStringAtomic(sfd.FileName, memoDiagnostics.Text);
                }

                XtraMessageBox.Show(
                    this,
                    $"Diagnostics exported to:\n{sfd.FileName}",
                    "Export Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                this,
                $"Unable to export diagnostics report: {ex.Message}",
                "Export Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void BtnCopy_Click(object? sender, EventArgs e)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(memoDiagnostics.Text))
            {
                Clipboard.SetText(memoDiagnostics.Text);
                lblCopiedNotice.Visible = true;

                // Reset notice after a short delay
                var timer = new System.Windows.Forms.Timer { Interval = 3000 };
                timer.Tick += (s, args) =>
                {
                    lblCopiedNotice.Visible = false;
                    timer.Stop();
                    timer.Dispose();
                };
                timer.Start();
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                this,
                $"Unable to copy diagnostics to clipboard: {ex.Message}",
                "Clipboard Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Compiles and displays all non-sensitive system diagnostics.
    /// </summary>
    public void RefreshDiagnostics()
    {
        _ = RefreshDiagnosticsAsync();
    }

    /// <summary>
    /// Asynchronously compiles and displays all non-sensitive system diagnostics.
    /// </summary>
    public async Task RefreshDiagnosticsAsync()
    {
        if (!CanUpdateDiagnostics)
        {
            return;
        }

        try
        {
            if (InvokeRequired)
            {
                await InvokeAsync(RefreshDiagnosticsOnUiThreadAsync, _refreshCancellation);
                return;
            }

            await RefreshDiagnosticsOnUiThreadAsync(_refreshCancellation);
        }
        catch (OperationCanceledException) when (_refreshCancellation.IsCancellationRequested)
        {
            // The form closed while the refresh was pending.
        }
        catch (InvalidOperationException) when (!CanUpdateDiagnostics)
        {
            // The handle was destroyed before the refresh could be marshaled.
        }
    }

    private bool CanUpdateDiagnostics =>
        !IsDisposed && !Disposing && IsHandleCreated && !_refreshCancellation.IsCancellationRequested;

    private async ValueTask RefreshDiagnosticsOnUiThreadAsync(CancellationToken cancellationToken)
    {
        if (!CanUpdateDiagnostics || btnRefresh.IsDisposed)
        {
            return;
        }

        btnRefresh.Enabled = false;
        try
        {
            var report = await _buildDiagnosticsReportAsync(DeviceDpi, cancellationToken);
            if (!CanUpdateDiagnostics || memoDiagnostics.IsDisposed || !memoDiagnostics.IsHandleCreated)
            {
                return;
            }

            memoDiagnostics.Text = report;
            memoDiagnostics.SelectionStart = 0;
            memoDiagnostics.SelectionLength = 0;
        }
        finally
        {
            if (CanUpdateDiagnostics && !btnRefresh.IsDisposed)
            {
                btnRefresh.Enabled = true;
            }
        }
    }
}
