namespace Clovent.Desktop.Restaurant.Orders;

partial class OrderCompletedDialog
{
    private System.ComponentModel.IContainer components = null;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.lblHeader = new DevExpress.XtraEditors.LabelControl();
        this.lblOrderNumber = new DevExpress.XtraEditors.LabelControl();
        this.lblInvoiceNumber = new DevExpress.XtraEditors.LabelControl();
        this.grpSummary = new DevExpress.XtraEditors.GroupControl();
        this.lblGrandTotal = new DevExpress.XtraEditors.LabelControl();
        this.lblTendered = new DevExpress.XtraEditors.LabelControl();
        this.lblChangeDue = new DevExpress.XtraEditors.LabelControl();
        this.grpPrintStatus = new DevExpress.XtraEditors.GroupControl();
        this.lblPrintStatus = new DevExpress.XtraEditors.LabelControl();
        this.lblSpoolerNotice = new DevExpress.XtraEditors.LabelControl();
        this.lblReprintInfo = new DevExpress.XtraEditors.LabelControl();
        this.panelBottom = new System.Windows.Forms.Panel();
        this.btnPrintReceipt = new DevExpress.XtraEditors.SimpleButton();
        this.btnReprintReceipt = new DevExpress.XtraEditors.SimpleButton();
        this.btnDone = new DevExpress.XtraEditors.SimpleButton();
        this._rootLayout = new System.Windows.Forms.TableLayoutPanel();
        this._orderMetaLayout = new System.Windows.Forms.TableLayoutPanel();
        this._summaryLayout = new System.Windows.Forms.TableLayoutPanel();
        this._printLayout = new System.Windows.Forms.TableLayoutPanel();
        this._buttonLayout = new System.Windows.Forms.TableLayoutPanel();

        ((System.ComponentModel.ISupportInitialize)(this.grpSummary)).BeginInit();
        this.grpSummary.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.grpPrintStatus)).BeginInit();
        this.grpPrintStatus.SuspendLayout();
        this.panelBottom.SuspendLayout();
        this._rootLayout.SuspendLayout();
        this._orderMetaLayout.SuspendLayout();
        this._summaryLayout.SuspendLayout();
        this._printLayout.SuspendLayout();
        this._buttonLayout.SuspendLayout();
        this.SuspendLayout();

        //
        // lblHeader
        //
        this.lblHeader.Appearance.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
        this.lblHeader.Appearance.ForeColor = System.Drawing.Color.FromArgb(21, 128, 61);
        this.lblHeader.Appearance.Options.UseFont = true;
        this.lblHeader.Appearance.Options.UseForeColor = true;
        this.lblHeader.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblHeader.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblHeader.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
        this.lblHeader.Name = "lblHeader";
        this.lblHeader.TabIndex = 0;
        this.lblHeader.Text = "✓ Order Completed";

        //
        // lblOrderNumber
        //
        this.lblOrderNumber.Appearance.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
        this.lblOrderNumber.Appearance.Options.UseFont = true;
        this.lblOrderNumber.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblOrderNumber.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblOrderNumber.Name = "lblOrderNumber";
        this.lblOrderNumber.TabIndex = 1;
        this.lblOrderNumber.Text = "Order: #ORD-0000";

        //
        // lblInvoiceNumber
        //
        this.lblInvoiceNumber.Appearance.Font = new System.Drawing.Font("Segoe UI", 9F);
        this.lblInvoiceNumber.Appearance.ForeColor = System.Drawing.Color.Gray;
        this.lblInvoiceNumber.Appearance.Options.UseFont = true;
        this.lblInvoiceNumber.Appearance.Options.UseForeColor = true;
        this.lblInvoiceNumber.Appearance.Options.UseTextOptions = true;
        this.lblInvoiceNumber.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
        this.lblInvoiceNumber.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        this.lblInvoiceNumber.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblInvoiceNumber.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblInvoiceNumber.Name = "lblInvoiceNumber";
        this.lblInvoiceNumber.TabIndex = 2;
        this.lblInvoiceNumber.Text = "Sale / Invoice #: --";

        //
        // _orderMetaLayout
        //
        this._orderMetaLayout.AutoSize = true;
        this._orderMetaLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._orderMetaLayout.ColumnCount = 2;
        this._orderMetaLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 55F));
        this._orderMetaLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 45F));
        this._orderMetaLayout.Controls.Add(this.lblOrderNumber, 0, 0);
        this._orderMetaLayout.Controls.Add(this.lblInvoiceNumber, 1, 0);
        this._orderMetaLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._orderMetaLayout.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
        this._orderMetaLayout.Name = "_orderMetaLayout";
        this._orderMetaLayout.RowCount = 1;
        this._orderMetaLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        //
        // lblGrandTotal
        //
        this.lblGrandTotal.Appearance.Font = new System.Drawing.Font("Segoe UI", 10F);
        this.lblGrandTotal.Appearance.Options.UseFont = true;
        this.lblGrandTotal.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblGrandTotal.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblGrandTotal.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
        this.lblGrandTotal.Name = "lblGrandTotal";
        this.lblGrandTotal.TabIndex = 0;
        this.lblGrandTotal.Text = "Grand Total: 0.00";

        //
        // lblTendered
        //
        this.lblTendered.Appearance.Font = new System.Drawing.Font("Segoe UI", 10F);
        this.lblTendered.Appearance.Options.UseFont = true;
        this.lblTendered.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblTendered.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblTendered.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
        this.lblTendered.Name = "lblTendered";
        this.lblTendered.TabIndex = 1;
        this.lblTendered.Text = "Total Tendered: 0.00";

        //
        // lblChangeDue
        //
        this.lblChangeDue.Appearance.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        this.lblChangeDue.Appearance.ForeColor = System.Drawing.Color.FromArgb(30, 58, 138);
        this.lblChangeDue.Appearance.Options.UseFont = true;
        this.lblChangeDue.Appearance.Options.UseForeColor = true;
        this.lblChangeDue.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblChangeDue.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblChangeDue.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
        this.lblChangeDue.Name = "lblChangeDue";
        this.lblChangeDue.TabIndex = 2;
        this.lblChangeDue.Text = "Change Due: 0.00";

        //
        // _summaryLayout
        //
        this._summaryLayout.AutoSize = true;
        this._summaryLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._summaryLayout.ColumnCount = 1;
        this._summaryLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._summaryLayout.Controls.Add(this.lblGrandTotal, 0, 0);
        this._summaryLayout.Controls.Add(this.lblTendered, 0, 1);
        this._summaryLayout.Controls.Add(this.lblChangeDue, 0, 2);
        this._summaryLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._summaryLayout.Name = "_summaryLayout";
        this._summaryLayout.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
        this._summaryLayout.RowCount = 3;
        this._summaryLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._summaryLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._summaryLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        //
        // grpSummary
        //
        this.grpSummary.AutoSize = true;
        this.grpSummary.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.grpSummary.Controls.Add(this._summaryLayout);
        this.grpSummary.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grpSummary.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
        this.grpSummary.Name = "grpSummary";
        this.grpSummary.TabIndex = 3;
        this.grpSummary.Text = "Payment Breakdown";

        //
        // lblPrintStatus
        //
        this.lblPrintStatus.Appearance.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.lblPrintStatus.Appearance.Options.UseFont = true;
        this.lblPrintStatus.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        this.lblPrintStatus.Appearance.Options.UseTextOptions = true;
        this.lblPrintStatus.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblPrintStatus.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblPrintStatus.Margin = new System.Windows.Forms.Padding(0, 2, 0, 6);
        this.lblPrintStatus.Name = "lblPrintStatus";
        this.lblPrintStatus.TabIndex = 0;
        this.lblPrintStatus.Text = "Status: Configured receipt copies dispatched to Windows Spooler.";

        //
        // lblSpoolerNotice
        //
        this.lblSpoolerNotice.Appearance.Font = new System.Drawing.Font("Segoe UI", 8.25F);
        this.lblSpoolerNotice.Appearance.ForeColor = System.Drawing.Color.Gray;
        this.lblSpoolerNotice.Appearance.Options.UseFont = true;
        this.lblSpoolerNotice.Appearance.Options.UseForeColor = true;
        this.lblSpoolerNotice.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        this.lblSpoolerNotice.Appearance.Options.UseTextOptions = true;
        this.lblSpoolerNotice.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblSpoolerNotice.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblSpoolerNotice.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
        this.lblSpoolerNotice.Name = "lblSpoolerNotice";
        this.lblSpoolerNotice.TabIndex = 1;
        this.lblSpoolerNotice.Text = "Note: Spooler submission confirms background job acceptance. Physical delivery depends on printer paper and hardware condition. Printer failure does not reverse committed sales.";

        //
        // lblReprintInfo
        //
        this.lblReprintInfo.Appearance.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Italic);
        this.lblReprintInfo.Appearance.ForeColor = System.Drawing.Color.DimGray;
        this.lblReprintInfo.Appearance.Options.UseFont = true;
        this.lblReprintInfo.Appearance.Options.UseForeColor = true;
        this.lblReprintInfo.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.lblReprintInfo.Dock = System.Windows.Forms.DockStyle.Fill;
        this.lblReprintInfo.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
        this.lblReprintInfo.Name = "lblReprintInfo";
        this.lblReprintInfo.TabIndex = 2;
        this.lblReprintInfo.Text = "Historical Reprints: 0 copies";

        //
        // _printLayout
        //
        this._printLayout.AutoSize = true;
        this._printLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._printLayout.ColumnCount = 1;
        this._printLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._printLayout.Controls.Add(this.lblPrintStatus, 0, 0);
        this._printLayout.Controls.Add(this.lblSpoolerNotice, 0, 1);
        this._printLayout.Controls.Add(this.lblReprintInfo, 0, 2);
        this._printLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._printLayout.Name = "_printLayout";
        this._printLayout.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
        this._printLayout.RowCount = 3;
        this._printLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._printLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._printLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        //
        // grpPrintStatus
        //
        this.grpPrintStatus.Controls.Add(this._printLayout);
        this.grpPrintStatus.Dock = System.Windows.Forms.DockStyle.Fill;
        this.grpPrintStatus.Margin = new System.Windows.Forms.Padding(0);
        this.grpPrintStatus.Name = "grpPrintStatus";
        this.grpPrintStatus.TabIndex = 4;
        this.grpPrintStatus.Text = "Receipt Printing & Spooler Reliability";

        //
        // _rootLayout
        //
        this._rootLayout.ColumnCount = 1;
        this._rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._rootLayout.Controls.Add(this.lblHeader, 0, 0);
        this._rootLayout.Controls.Add(this._orderMetaLayout, 0, 1);
        this._rootLayout.Controls.Add(this.grpSummary, 0, 2);
        this._rootLayout.Controls.Add(this.grpPrintStatus, 0, 3);
        this._rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._rootLayout.Name = "_rootLayout";
        this._rootLayout.Padding = new System.Windows.Forms.Padding(16, 14, 16, 12);
        this._rootLayout.RowCount = 4;
        this._rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        this._rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._rootLayout.TabIndex = 0;

        //
        // btnPrintReceipt
        //
        this.btnPrintReceipt.AutoSize = true;
        this.btnPrintReceipt.Dock = System.Windows.Forms.DockStyle.Fill;
        this.btnPrintReceipt.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
        this.btnPrintReceipt.MinimumSize = new System.Drawing.Size(120, 32);
        this.btnPrintReceipt.Name = "btnPrintReceipt";
        this.btnPrintReceipt.TabIndex = 0;
        this.btnPrintReceipt.Text = "Print Receipt";

        //
        // btnReprintReceipt
        //
        this.btnReprintReceipt.AutoSize = true;
        this.btnReprintReceipt.Dock = System.Windows.Forms.DockStyle.Fill;
        this.btnReprintReceipt.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
        this.btnReprintReceipt.MinimumSize = new System.Drawing.Size(130, 32);
        this.btnReprintReceipt.Name = "btnReprintReceipt";
        this.btnReprintReceipt.TabIndex = 1;
        this.btnReprintReceipt.Text = "Reprint Receipt...";

        //
        // btnDone
        //
        this.btnDone.Appearance.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        this.btnDone.Appearance.Options.UseFont = true;
        this.btnDone.AutoSize = true;
        this.btnDone.DialogResult = System.Windows.Forms.DialogResult.OK;
        this.btnDone.Dock = System.Windows.Forms.DockStyle.Fill;
        this.btnDone.Margin = new System.Windows.Forms.Padding(0);
        this.btnDone.MinimumSize = new System.Drawing.Size(140, 32);
        this.btnDone.Name = "btnDone";
        this.btnDone.TabIndex = 2;
        this.btnDone.Text = "Next Order (Enter)";

        //
        // _buttonLayout
        //
        this._buttonLayout.AutoSize = true;
        this._buttonLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this._buttonLayout.ColumnCount = 4;
        this._buttonLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._buttonLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._buttonLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        this._buttonLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
        this._buttonLayout.Controls.Add(this.btnPrintReceipt, 0, 0);
        this._buttonLayout.Controls.Add(this.btnReprintReceipt, 1, 0);
        this._buttonLayout.Controls.Add(this.btnDone, 3, 0);
        this._buttonLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this._buttonLayout.Name = "_buttonLayout";
        this._buttonLayout.RowCount = 1;
        this._buttonLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        //
        // panelBottom
        //
        this.panelBottom.AutoSize = true;
        this.panelBottom.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
        this.panelBottom.BackColor = System.Drawing.Color.FromArgb(245, 245, 247);
        this.panelBottom.Controls.Add(this._buttonLayout);
        this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.panelBottom.Name = "panelBottom";
        this.panelBottom.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
        this.panelBottom.TabIndex = 5;

        //
        // OrderCompletedDialog
        //
        this.AcceptButton = this.btnDone;
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
        this.CancelButton = this.btnDone;
        this.ClientSize = new System.Drawing.Size(580, 420);
        this.Controls.Add(this._rootLayout);
        this.Controls.Add(this.panelBottom);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "OrderCompletedDialog";
        this.ShowInTaskbar = false;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Order Completed";

        ((System.ComponentModel.ISupportInitialize)(this.grpSummary)).EndInit();
        this.grpSummary.ResumeLayout(false);
        this.grpSummary.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.grpPrintStatus)).EndInit();
        this.grpPrintStatus.ResumeLayout(false);
        this.grpPrintStatus.PerformLayout();
        this.panelBottom.ResumeLayout(false);
        this.panelBottom.PerformLayout();
        this._rootLayout.ResumeLayout(false);
        this._rootLayout.PerformLayout();
        this._orderMetaLayout.ResumeLayout(false);
        this._orderMetaLayout.PerformLayout();
        this._summaryLayout.ResumeLayout(false);
        this._summaryLayout.PerformLayout();
        this._printLayout.ResumeLayout(false);
        this._printLayout.PerformLayout();
        this._buttonLayout.ResumeLayout(false);
        this._buttonLayout.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private DevExpress.XtraEditors.LabelControl lblHeader;
    private DevExpress.XtraEditors.LabelControl lblOrderNumber;
    private DevExpress.XtraEditors.LabelControl lblInvoiceNumber;
    private DevExpress.XtraEditors.GroupControl grpSummary;
    private DevExpress.XtraEditors.LabelControl lblGrandTotal;
    private DevExpress.XtraEditors.LabelControl lblTendered;
    private DevExpress.XtraEditors.LabelControl lblChangeDue;
    private DevExpress.XtraEditors.GroupControl grpPrintStatus;
    private DevExpress.XtraEditors.LabelControl lblPrintStatus;
    private DevExpress.XtraEditors.LabelControl lblSpoolerNotice;
    private DevExpress.XtraEditors.LabelControl lblReprintInfo;
    private System.Windows.Forms.Panel panelBottom;
    private DevExpress.XtraEditors.SimpleButton btnPrintReceipt;
    private DevExpress.XtraEditors.SimpleButton btnReprintReceipt;
    private DevExpress.XtraEditors.SimpleButton btnDone;
    private System.Windows.Forms.TableLayoutPanel _rootLayout;
    private System.Windows.Forms.TableLayoutPanel _orderMetaLayout;
    private System.Windows.Forms.TableLayoutPanel _summaryLayout;
    private System.Windows.Forms.TableLayoutPanel _printLayout;
    private System.Windows.Forms.TableLayoutPanel _buttonLayout;
}
