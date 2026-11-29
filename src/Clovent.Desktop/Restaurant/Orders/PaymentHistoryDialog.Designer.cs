using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Base.Appearance;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>
/// Visual structure of <see cref="PaymentHistoryDialog"/>: a payments grid
/// filling the dialog, with Void Payment/Receipt Preview/Close along the
/// bottom - the same grid/action shape the old <c>PaymentForm</c> modal's
/// history column used, just as its own small standalone dialog now that the
/// tender strip itself is a separate, always-visible, fixed-height control.
/// Data loading/business logic and every handler body live in
/// <c>PaymentHistoryDialog.cs</c>; this file only builds controls, lays them
/// out, and wires each control to its named handler.
/// </summary>
partial class PaymentHistoryDialog
{
    private System.ComponentModel.IContainer components = null;

    private readonly LabelControl _completedPolicyBanner = new()
    {
        Dock = DockStyle.Fill,
        AutoSizeMode = LabelAutoSizeMode.Vertical,
        Visible = false,
        Name = "_completedPolicyBanner",
        Padding = new Padding(8, 6, 8, 8)
    };
    private readonly GridControl _paymentsGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _paymentsGridView = new();
    private readonly SimpleButton _voidButton = new() { Text = "Void Payment" };
    private readonly SimpleButton _receiptButton = new() { Text = "Receipt Preview", Name = "ReceiptButton" };
    private readonly SimpleButton _closeButton = new() { Text = "Close", DialogResult = DialogResult.OK };

    /// <summary>Standard Designer-generated disposal of <c>components</c> (<c>PaymentHistoryDialog.Designer.cs</c>) and unsubscription from <c>AppearanceManager.Changed</c>.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AppearanceManager.Changed -= AppearanceManager_Changed;
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        Text = "Payment History";
        MinimumSize = new Size(640, 420);
        Size = new Size(680, 460);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = false;
        ShowInTaskbar = false;
        Name = "PaymentHistoryDialog";

        BuildLayout();
        WireEvents();

        AppearanceManager.Changed += AppearanceManager_Changed;
        Load += PaymentHistoryDialog_Load;
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        // AutoSize action row, not a fixed 52px - the DPI-grown AutoSize
        // buttons (40px minimum + margins) overflowed the fixed row and
        // clipped into the grid at above-100% DPI.
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _completedPolicyBanner.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _completedPolicyBanner.Appearance.ForeColor = Color.FromArgb(148, 72, 0);
        _completedPolicyBanner.Appearance.Options.UseFont = true;
        _completedPolicyBanner.Appearance.Options.UseForeColor = true;

        _paymentsGrid.MainView = _paymentsGridView;
        _paymentsGrid.ViewCollection.Add(_paymentsGridView);
        _paymentsGridView.OptionsBehavior.Editable = false;
        _paymentsGridView.OptionsSelection.MultiSelect = false;
        _paymentsGridView.OptionsView.ShowGroupPanel = false;
        _paymentsGridView.OptionsView.ColumnAutoWidth = true;
        _paymentsGridView.RowHeight = 32;
        _paymentsGridView.Appearance.Row.Font = new Font("Segoe UI", 10.5F);
        _paymentsGridView.Appearance.Row.Options.UseFont = true;
        _paymentsGridView.Columns.AddVisible("MethodName", "Method");
        _paymentsGridView.Columns.AddVisible("Amount", "Amount");
        _paymentsGridView.Columns.AddVisible("Status", "Status");
        _paymentsGridView.Columns.AddVisible("CreatedAtUtc", "Recorded (UTC)");
        _paymentsGridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == "Amount" && e.Value is decimal amount)
            {
                e.DisplayText = CurrencyDisplay.FormatPlain(amount);
            }
        };

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        _closeButton.AutoSize = true;
        _closeButton.MinimumSize = new Size(120, 40);
        _closeButton.Margin = new Padding(6, 4, 0, 4);
        actionPanel.Controls.Add(_closeButton);

        _receiptButton.AutoSize = true;
        _receiptButton.MinimumSize = new Size(120, 40);
        _receiptButton.Margin = new Padding(6, 4, 0, 4);
        actionPanel.Controls.Add(_receiptButton);

        _voidButton.AutoSize = true;
        _voidButton.MinimumSize = new Size(120, 40);
        _voidButton.Margin = new Padding(6, 4, 0, 4);
        actionPanel.Controls.Add(_voidButton);

        root.Controls.Add(_completedPolicyBanner, 0, 0);
        root.Controls.Add(_paymentsGrid, 0, 1);
        root.Controls.Add(actionPanel, 0, 2);

        AcceptButton = _closeButton;
        CancelButton = _closeButton;
        Controls.Add(root);
    }

    private void WireEvents()
    {
        _voidButton.Click += VoidButton_Click;
        _receiptButton.Click += ReceiptButton_Click;
    }
}
