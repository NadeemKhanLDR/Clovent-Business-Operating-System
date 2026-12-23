using System.Drawing;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Printing;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Platform.Printing;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Forms.Settings;

/// <summary>
/// Administrative dialog for configuring logical printer profiles, paper roll widths,
/// document role assignments, and executing authorized diagnostic test prints.
/// Strictly Designer-loadable and DPI-aware under PerMonitorV2.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public partial class PrinterSettingsForm : XtraUserControl
{
    private readonly PrinterManagementService? _service;
    private PrinterConfiguration _configuration = new();
    private PrinterProfile? _selectedProfile;

    /// <summary>Backwards-compatibility property for legacy form tests.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public bool MaximizeBox => false;

    /// <summary>Backwards-compatibility property for legacy form tests.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public bool MinimizeBox => false;

    /// <summary>Parameterless constructor for Visual Studio WinForms Designer.</summary>
    public PrinterSettingsForm() : this(null)
    {
    }

    /// <summary>Constructs the form with the specified printer management coordinator service.</summary>
    public PrinterSettingsForm(PrinterManagementService? service)
    {
        InitializeComponent();

        _service = service;

        if (DesignModeHelper.IsInDesignMode)
        {
            return;
        }

        BuildPrinterLayout();
        Load += PrinterSettingsForm_Load;
        btnRefreshQueues.Click += async (s, e) => await LoadSystemQueuesAsync();
        cmbInstalledPrinters.SelectedIndexChanged += CmbInstalledPrinters_SelectedIndexChanged;
        lstProfiles.SelectedIndexChanged += LstProfiles_SelectedIndexChanged;
        btnAddProfile.Click += BtnAddProfile_Click;
        btnSaveProfile.Click += BtnSaveProfile_Click;
        btnDeleteProfile.Click += BtnDeleteProfile_Click;
        btnSetDefault.Click += BtnSetDefault_Click;
        btnPreviewTest.Click += BtnPreviewTest_Click;
        btnTestPrint.Click += BtnTestPrint_Click;
        btnClose.Click += BtnClose_Click;

        chkCustomerCopy.CheckedChanged += (s, e) =>
        {
            spinCustomerCopies.Enabled = chkCustomerCopy.Checked;
        };

        chkMerchantCopy.CheckedChanged += (s, e) =>
        {
            var isMerchant = chkMerchantCopy.Checked;
            spinMerchantCopies.Enabled = isMerchant;
            cmbMerchantTrigger.Enabled = isMerchant;
            chkMerchantSignature.Enabled = isMerchant;
        };
    }

    private void BtnClose_Click(object? sender, EventArgs e)
    {
        var form = FindForm();
        if (form is Shell.MainForm mainForm)
        {
            mainForm.CloseDocument(this);
        }
        else if (form != null)
        {
            form.DialogResult = DialogResult.OK;
            form.Close();
        }
    }

    private async void PrinterSettingsForm_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode)
        {
            return;
        }

        PopulateDropdowns();
        await LoadSystemQueuesAsync();
        if (IsDisposed || Disposing) return;

        if (_service != null)
        {
            try
            {
                _configuration = await _service.GetConfigurationAsync();
                if (!IsDisposed && !Disposing) RefreshProfileList();
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing) lblStatus.Text = $"Error loading configuration: {ex.Message}";
            }
        }
    }

    private void BuildPrinterLayout()
    {
        SuspendLayout();
        int Px(int value) => DesktopDpi.Scale(value, this);
        int gap = Px(5);

        // Zero denotes a content-sized column. Positive weights share remaining space.
        TableLayoutPanel Grid(params int[] weights)
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, ColumnCount = weights.Length
            };
            foreach (int weight in weights)
                grid.ColumnStyles.Add(weight == 0 ? new ColumnStyle(SizeType.AutoSize)
                    : new ColumnStyle(SizeType.Percent, weight));
            return grid;
        }

        void Row(TableLayoutPanel grid, params Control[] items)
        {
            int row = grid.RowCount++;
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            for (int col = 0; col < items.Length; col++)
            {
                var item = items[col];
                item.Margin = new Padding(gap);
                if (item is SimpleButton button)
                {
                    button.AutoSize = true;
                    button.MinimumSize = new Size(Px(100), Px(36));
                    button.Padding = new Padding(Px(10), 0, Px(10), 0);
                    button.Dock = DockStyle.Fill;
                }
                else if (item is LabelControl or CheckEdit)
                {
                    if (item is CheckEdit check) check.Properties.AutoWidth = true;
                    item.Anchor = AnchorStyles.Left;
                }
                else
                {
                    item.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                    item.MinimumSize = new Size(Px(item is SpinEdit ? 82 : 200), 0);
                }
                grid.Controls.Add(item, col, row);
            }
        }

        lblTitle.Text = "Printer && Hardware Management";
        btnAddProfile.Text = "New";
        var queues = Grid(0, 100, 0);
        Row(queues, lblInstalled, cmbInstalledPrinters, btnRefreshQueues);
        var profiles = Grid(50, 50);
        Row(profiles, btnAddProfile, btnDeleteProfile);
        Row(profiles, btnSetDefault);
        profiles.SetColumnSpan(btnSetDefault, 2);
        profiles.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lstProfiles.Dock = DockStyle.Fill;
        lstProfiles.Margin = new Padding(gap);
        profiles.Controls.Add(lstProfiles, 0, profiles.RowCount++);
        profiles.SetColumnSpan(lstProfiles, 2);

        var details = Grid(0, 50, 0, 50);
        Row(details, lblProfileName, txtProfileName, lblQueue, txtQueueName);
        Row(details, lblRole, cmbRole, lblPaperWidth, cmbPaperWidth);
        Row(details, lblColumns, spinColumns, chkCutter, chkDrawer);
        Row(details, chkCustomerCopy, spinCustomerCopies, chkMerchantCopy, spinMerchantCopies);
        chkCustomerCopy.Properties.Caption = "Customer copies";
        chkMerchantCopy.Properties.Caption = "Merchant copies";
        lblCustomerCopies.Visible = lblMerchantCopies.Visible = false;
        Row(details, lblMerchantTrigger, cmbMerchantTrigger, chkMerchantSignature);
        details.SetColumnSpan(chkMerchantSignature, 2);
        var actions = Grid(0, 0, 0);
        Row(actions, btnSaveProfile, btnPreviewTest, btnTestPrint);
        actions.AutoSize = true;
        actions.Anchor = AnchorStyles.Left;
        actions.Dock = DockStyle.None;
        details.Controls.Add(actions, 0, details.RowCount++);
        details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        details.SetColumnSpan(actions, 4);
        details.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        details.RowCount++;

        var page = Grid(24, 76);
        page.Padding = new Padding(Px(12));
        Row(page, lblTitle);
        Row(page, lblSubtitle);
        page.SetColumnSpan(lblTitle, 2);
        page.SetColumnSpan(lblSubtitle, 2);
        page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowCount = 4;
        page.Controls.Add(grpInstalled, 0, 2);
        page.SetColumnSpan(grpInstalled, 2);
        page.Controls.Add(grpProfiles, 0, 3);
        page.Controls.Add(grpProfileDetails, 1, 3);

        void Install(GroupControl group, TableLayoutPanel grid)
        {
            group.Dock = DockStyle.Fill;
            group.Margin = new Padding(gap);
            grid.Padding = new Padding(gap);
            group.Controls.Add(grid);
        }
        Install(grpInstalled, queues);
        Install(grpProfiles, profiles);
        Install(grpProfileDetails, details);

        var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        viewport.Controls.Add(page);
        Controls.Add(viewport);
        viewport.BringToFront();
        lblStatus.AutoSizeMode = LabelAutoSizeMode.None;
        lblStatus.Dock = DockStyle.Fill;
        panelBottom.Padding = new Padding(Px(16), 0, Px(16), 0);

        void MeasurePage()
        {
            // Include the active skin's group caption and borders in the scroll extent.
            int HeightFor(GroupControl group, TableLayoutPanel grid) =>
                grid.GetPreferredSize(Size.Empty).Height + group.Height - group.DisplayRectangle.Height;
            int queueHeight = HeightFor(grpInstalled, queues);
            page.RowStyles[2] = new RowStyle(SizeType.Absolute, queueHeight + 2 * gap);
            int width = page.Padding.Horizontal + Math.Max(
                (profiles.PreferredSize.Width + Px(16)) * 100 / 24,
                (details.PreferredSize.Width + Px(16)) * 100 / 76);
            width = Math.Max(width, Px(1060));
            int height = page.Padding.Vertical + lblTitle.Height + lblSubtitle.Height + 8 * gap
                + queueHeight + HeightFor(grpProfileDetails, details);
            viewport.AutoScrollMinSize = new Size(width, height);
            panelBottom.Height = Math.Max(Px(34), lblStatus.Font.Height + 2 * gap);
        }
        Load += (_, _) => MeasurePage();
        FontChanged += (_, _) => MeasurePage();
        DpiChangedAfterParent += (_, _) => MeasurePage();
        MeasurePage();
        ResumeLayout(true);
    }

    private void PopulateDropdowns()
    {
        cmbRole.Properties.Items.Clear();
        foreach (var role in Enum.GetValues<PrinterRole>())
        {
            cmbRole.Properties.Items.Add(role);
        }
        cmbRole.SelectedIndex = 0;

        cmbPaperWidth.Properties.Items.Clear();
        cmbPaperWidth.Properties.Items.Add("80 mm Standard");
        cmbPaperWidth.Properties.Items.Add("58 mm Narrow");
        cmbPaperWidth.Properties.Items.Add("A4 Document");
        cmbPaperWidth.SelectedIndex = 0;

        cmbMerchantTrigger.Properties.Items.Clear();
        cmbMerchantTrigger.Properties.Items.Add("Card & Digital Only");
        cmbMerchantTrigger.Properties.Items.Add("All Payments");
        cmbMerchantTrigger.SelectedIndex = 0;
    }

    private async Task LoadSystemQueuesAsync()
    {
        if (!btnRefreshQueues.Enabled) return;
        btnRefreshQueues.Enabled = false;
        try
        {
            // Windows spooler enumeration is synchronous underneath the service API.
            var printers = _service is null
                ? await Task.Run(() => new WindowsPrinterQueueProvider().GetInstalledPrinters())
                : await Task.Run(_service.GetInstalledPrintersAsync);
            if (IsDisposed || Disposing) return;

            cmbInstalledPrinters.Properties.Items.Clear();
            foreach (var p in printers)
            {
                cmbInstalledPrinters.Properties.Items.Add(p.IsDefault ? $"{p.Name} (Default)" : p.Name);
            }

            if (printers.Count > 0) cmbInstalledPrinters.SelectedIndex = 0;
            lblStatus.Text = printers.Count > 0
                ? $"Found {printers.Count} print queues."
                : "No Windows print queues detected.";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (!IsDisposed && !Disposing) lblStatus.Text = $"Error loading print queues: {ex.Message}";
        }
        finally
        {
            if (!IsDisposed && !Disposing) btnRefreshQueues.Enabled = true;
        }
    }

    private void CmbInstalledPrinters_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cmbInstalledPrinters.SelectedItem is string selected)
        {
            var cleanName = selected.Replace(" (Default)", string.Empty);
            txtQueueName.Text = cleanName;
            if (string.IsNullOrWhiteSpace(txtProfileName.Text))
            {
                txtProfileName.Text = cleanName;
            }
        }
    }

    private void RefreshProfileList()
    {
        lstProfiles.Items.Clear();
        foreach (var profile in _configuration.Profiles)
        {
            var isDef = profile.Id == _configuration.DefaultReceiptProfileId;
            var display = isDef ? $"* {profile.ProfileName} [Default]" : profile.ProfileName;
            lstProfiles.Items.Add(display);
        }

        if (_configuration.Profiles.Count > 0 && lstProfiles.SelectedIndex < 0)
        {
            lstProfiles.SelectedIndex = 0;
        }
    }

    private void LstProfiles_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstProfiles.SelectedIndex >= 0 && lstProfiles.SelectedIndex < _configuration.Profiles.Count)
        {
            _selectedProfile = _configuration.Profiles[lstProfiles.SelectedIndex];
            LoadProfileToEditors(_selectedProfile);
        }
    }

    private void LoadProfileToEditors(PrinterProfile profile)
    {
        txtProfileName.Text = profile.ProfileName;
        txtQueueName.Text = profile.SystemPrinterName;
        cmbRole.SelectedItem = profile.Role;

        cmbPaperWidth.SelectedIndex = profile.PaperWidth switch
        {
            PaperWidth.Width58mm => 1,
            PaperWidth.A4Custom => 2,
            _ => 0
        };

        spinColumns.Value = profile.CharactersPerLine;
        spinCopies.Value = profile.PrintCopies;
        chkCutter.Checked = profile.SupportsCutter;
        chkDrawer.Checked = profile.SupportsCashDrawer;

        chkCustomerCopy.Checked = profile.PrintCustomerCopy;
        spinCustomerCopies.Value = Math.Clamp(profile.CustomerCopies, 1, 10);
        chkMerchantCopy.Checked = profile.PrintMerchantCopy;
        spinMerchantCopies.Value = Math.Clamp(profile.MerchantCopies, 1, 10);
        cmbMerchantTrigger.SelectedIndex = profile.MerchantCopyTrigger == MerchantCopyTrigger.Always ? 1 : 0;
        chkMerchantSignature.Checked = profile.MerchantIncludeSignature;

        spinCustomerCopies.Enabled = chkCustomerCopy.Checked;
        spinMerchantCopies.Enabled = chkMerchantCopy.Checked;
        cmbMerchantTrigger.Enabled = chkMerchantCopy.Checked;
        chkMerchantSignature.Enabled = chkMerchantCopy.Checked;

        lblStatus.Text = $"Selected profile: {profile.ProfileName}";
    }

    private void BtnAddProfile_Click(object? sender, EventArgs e)
    {
        _selectedProfile = null;
        txtProfileName.Text = "New Receipt Printer";
        txtQueueName.Text = cmbInstalledPrinters.SelectedItem?.ToString()?.Replace(" (Default)", string.Empty) ?? string.Empty;
        cmbRole.SelectedItem = PrinterRole.Receipt;
        cmbPaperWidth.SelectedIndex = 0;
        spinColumns.Value = 42;
        spinCopies.Value = 1;
        chkCutter.Checked = true;
        chkDrawer.Checked = true;

        chkCustomerCopy.Checked = true;
        spinCustomerCopies.Value = 1;
        chkMerchantCopy.Checked = false;
        spinMerchantCopies.Value = 1;
        cmbMerchantTrigger.SelectedIndex = 0;
        chkMerchantSignature.Checked = true;

        spinCustomerCopies.Enabled = true;
        spinMerchantCopies.Enabled = false;
        cmbMerchantTrigger.Enabled = false;
        chkMerchantSignature.Enabled = false;

        txtProfileName.Focus();
        lblStatus.Text = "Enter details for new printer profile.";
    }

    private async void BtnSaveProfile_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtProfileName.Text))
        {
            XtraMessageBox.Show("Profile name is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(txtQueueName.Text))
        {
            XtraMessageBox.Show("Windows printer queue name is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var profile = _selectedProfile ?? new PrinterProfile { Id = Guid.NewGuid() };
        profile.ProfileName = txtProfileName.Text.Trim();
        profile.SystemPrinterName = txtQueueName.Text.Trim();
        profile.Role = cmbRole.SelectedItem is PrinterRole role ? role : PrinterRole.Receipt;

        profile.PaperWidth = cmbPaperWidth.SelectedIndex switch
        {
            1 => PaperWidth.Width58mm,
            2 => PaperWidth.A4Custom,
            _ => PaperWidth.Width80mm
        };

        profile.CharactersPerLine = (int)spinColumns.Value;
        profile.PrintCopies = (int)spinCopies.Value;
        profile.SupportsCutter = chkCutter.Checked;
        profile.SupportsCashDrawer = chkDrawer.Checked;

        profile.PrintCustomerCopy = chkCustomerCopy.Checked;
        profile.CustomerCopies = (int)spinCustomerCopies.Value;
        profile.PrintMerchantCopy = chkMerchantCopy.Checked;
        profile.MerchantCopies = (int)spinMerchantCopies.Value;
        profile.MerchantCopyTrigger = cmbMerchantTrigger.SelectedIndex == 1
            ? MerchantCopyTrigger.Always
            : MerchantCopyTrigger.CardAndDigitalOnly;
        profile.MerchantIncludeSignature = chkMerchantSignature.Checked;

        if (_service != null)
        {
            try
            {
                await _service.SaveProfileAsync(profile);
                _configuration = await _service.GetConfigurationAsync();
                RefreshProfileList();
                lblStatus.Text = $"Profile '{profile.ProfileName}' saved successfully.";
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Failed to save profile: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private async void BtnDeleteProfile_Click(object? sender, EventArgs e)
    {
        if (_selectedProfile == null) return;

        var confirm = XtraMessageBox.Show(
            $"Are you sure you want to delete profile '{_selectedProfile.ProfileName}'?",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm == DialogResult.Yes && _service != null)
        {
            await _service.DeleteProfileAsync(_selectedProfile.Id);
            _configuration = await _service.GetConfigurationAsync();
            _selectedProfile = null;
            RefreshProfileList();
            lblStatus.Text = "Profile deleted.";
        }
    }

    private async void BtnSetDefault_Click(object? sender, EventArgs e)
    {
        if (_selectedProfile == null) return;

        if (_service != null)
        {
            await _service.SetDefaultReceiptPrinterAsync(_selectedProfile.Id);
            _configuration = await _service.GetConfigurationAsync();
            RefreshProfileList();
            lblStatus.Text = $"Profile '{_selectedProfile.ProfileName}' set as default receipt printer.";
        }
    }

    private void BtnPreviewTest_Click(object? sender, EventArgs e)
    {
        if (_selectedProfile == null)
        {
            XtraMessageBox.Show("Please select a printer profile to preview.", "No Profile Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var slipText = ReceiptSnapshotFormatter.FormatTestPrintSlip(_selectedProfile, "Administrator", instant => Clovent.Desktop.Forms.Base.DateTimeDisplay.Format(instant));
        using var previewForm = new ReceiptPreviewForm(slipText);
        previewForm.ShowDialog(this);
    }

    private async void BtnTestPrint_Click(object? sender, EventArgs e)
    {
        if (_selectedProfile == null)
        {
            XtraMessageBox.Show("Please select a printer profile before testing.", "No Profile Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Prompt invariant: Explicit authorization required before actuating hardware
        var confirm = XtraMessageBox.Show(
            $"Are you sure you want to send a test print to physical queue '{_selectedProfile.SystemPrinterName}'?",
            "Authorize Hardware Test Print",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            lblStatus.Text = "Test print cancelled by operator.";
            return;
        }

        if (_service != null)
        {
            lblStatus.Text = "Sending test print to Windows spooler...";
            var result = await _service.ExecuteTestPrintAsync(_selectedProfile.Id, "Administrator");

            if (result.Success)
            {
                lblStatus.Text = $"Test print successfully submitted to spooler for '{_selectedProfile.SystemPrinterName}'.";
                XtraMessageBox.Show(
                    $"Test print accepted by Windows Print Spooler for '{_selectedProfile.SystemPrinterName}'.\n\nNote: Spooler acceptance confirms job submission. Please verify paper output physically on the device.",
                    "Spooler Accepted",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                lblStatus.Text = $"Test print failed: {result.ErrorMessage}";
                XtraMessageBox.Show(
                    $"Failed to print to '{_selectedProfile.SystemPrinterName}':\n\n{result.ErrorMessage}",
                    "Print Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
