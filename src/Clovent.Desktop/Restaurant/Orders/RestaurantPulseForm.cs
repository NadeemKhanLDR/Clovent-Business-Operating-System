using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Restaurant.Application.RestaurantPulse.Dtos;
using Clovent.Restaurant.Application.RestaurantPulse.Queries;
using DevExpress.XtraEditors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>
/// The Restaurant Pulse dashboard: today's headline sales figures, best
/// sellers, service speed and beverage upsell opportunity as a compact
/// read-only tile layout. All aggregation happens in the backend query -
/// this form only renders <see cref="RestaurantPulseDto"/>. Metrics the
/// backend could not compute render an explicit "Not available" state
/// instead of a misleading zero.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed class RestaurantPulseForm : XtraForm
{
    private const string NotAvailable = "Not available";

    private static readonly Color PageBack = Color.FromArgb(241, 245, 249);
    private static readonly Color TileBack = Color.White;
    private static readonly Color TileBorder = Color.FromArgb(226, 232, 240);
    private static readonly Color Accent = Color.FromArgb(13, 148, 136);
    private static readonly Color Muted = Color.FromArgb(100, 116, 139);
    private static readonly Color Dark = Color.FromArgb(15, 23, 42);

    private readonly IMediator _mediator;
    private readonly ILogger _logger;

    private LabelControl _heroLabel = null!;
    private LabelControl _heroSubLabel = null!;
    private TableLayoutPanel _tiles = null!;
    private LabelControl _statusLabel = null!;

    /// <summary>Design-time-only constructor - never used at runtime.</summary>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    [Obsolete("Designer only", true)]
    public RestaurantPulseForm()
    {
        _mediator = null!;
        _logger = null!;
        InitializeComponent();
    }

    /// <summary>Initializes a new instance of <see cref="RestaurantPulseForm"/>.</summary>
    public RestaurantPulseForm(IMediator mediator, ILogger logger)
    {
        _mediator = mediator;
        _logger = logger;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "Restaurant Pulse";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = PageBack;
        MinimizeBox = false;
        Size = new Size(DesktopDpi.Scale(920, this), DesktopDpi.Scale(580, this));
        MinimumSize = new Size(DesktopDpi.Scale(760, this), DesktopDpi.Scale(480, this));

        int s(int value) => DesktopDpi.Scale(value, this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(s(16), s(16), s(16), s(12)),
            BackColor = PageBack
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // hero
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // tiles
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // status bar

        var hero = new DevExpress.XtraEditors.PanelControl
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, s(12)),
            Padding = new Padding(s(22), s(16), s(22), s(16)),
            BackColor = Dark
        };
        hero.Appearance.BackColor = Dark;
        hero.Appearance.Options.UseBackColor = true;
        hero.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        var heroLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            BackColor = Dark
        };
        heroLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        heroLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        heroLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _heroLabel = new LabelControl
        {
            Text = "Loading today's pulse…",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, s(4))
        };
        _heroLabel.Appearance.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
        _heroLabel.Appearance.ForeColor = Color.White;
        _heroLabel.Appearance.Options.UseFont = true;
        _heroLabel.Appearance.Options.UseForeColor = true;
        _heroLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _heroLabel.Appearance.Options.UseTextOptions = true;

        _heroSubLabel = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0)
        };
        _heroSubLabel.Appearance.Font = new Font("Segoe UI", 9.5F);
        _heroSubLabel.Appearance.ForeColor = Color.FromArgb(203, 213, 225);
        _heroSubLabel.Appearance.Options.UseFont = true;
        _heroSubLabel.Appearance.Options.UseForeColor = true;
        _heroSubLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _heroSubLabel.Appearance.Options.UseTextOptions = true;

        heroLayout.Controls.Add(_heroLabel, 0, 0);
        heroLayout.Controls.Add(_heroSubLabel, 0, 1);
        hero.Controls.Add(heroLayout);

        _tiles = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, s(12)),
            BackColor = PageBack
        };
        for (int c = 0; c < 3; c++)
        {
            _tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333F));
        }
        for (int r = 0; r < 2; r++)
        {
            _tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        }

        _statusLabel = new LabelControl
        {
            Text = "Restaurant Pulse refreshes each time it is opened.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, s(4), s(12), s(4))
        };
        _statusLabel.Appearance.Font = new Font("Segoe UI", 8.5F);
        _statusLabel.Appearance.ForeColor = Muted;
        _statusLabel.Appearance.Options.UseFont = true;
        _statusLabel.Appearance.Options.UseForeColor = true;
        _statusLabel.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _statusLabel.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _statusLabel.Appearance.Options.UseTextOptions = true;

        var refreshButton = new SimpleButton
        {
            Text = "Refresh",
            AutoSize = true,
            MinimumSize = new Size(s(100), s(34)),
            Padding = new Padding(s(12), s(4), s(12), s(4)),
            Anchor = AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom,
            Margin = new Padding(0),
            Cursor = Cursors.Hand
        };
        refreshButton.Click += async (_, _) => await LoadPulseAsync();

        var statusPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = PageBack,
            Margin = new Padding(0)
        };
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        statusPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        statusPanel.Controls.Add(_statusLabel, 0, 0);
        statusPanel.Controls.Add(refreshButton, 1, 0);

        root.Controls.Add(hero, 0, 0);
        root.Controls.Add(_tiles, 0, 1);
        root.Controls.Add(statusPanel, 0, 2);
        Controls.Add(root);

        Load += async (_, _) => await LoadPulseAsync();
    }

    private async Task LoadPulseAsync()
    {
        UseWaitCursor = true;
        _statusLabel.Text = "Loading…";
        try
        {
            var pulse = await _mediator.Send(new GetRestaurantPulseQuery());
            Render(pulse);
            _statusLabel.Text = $"Loaded {BusinessTimeFormatter.Format(DateTimeOffset.UtcNow)}. Figures are computed from today's completed orders (business day).";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load Restaurant Pulse");
            _heroLabel.Text = "Restaurant Pulse unavailable";
            _heroSubLabel.Text = "Could not load today's figures. Please try again.";
            _statusLabel.Text = "Load failed.";
            XtraMessageBox.Show(this, "Unable to load the Restaurant Pulse data. Please try again.", "Restaurant Pulse", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void Render(RestaurantPulseDto pulse)
    {
        var salesVsYesterday = pulse.SalesVsYesterdayPercent is { } pct
            ? $"{(pct >= 0 ? "▲ +" : "▼ ")}{pct:0.0}% vs yesterday"
            : $"{NotAvailable} (no sales yesterday)";

        _heroLabel.Text = $"Today: {CurrencyDisplay.FormatPlain(pulse.TodaySales)}";
        _heroSubLabel.Text =
            $"{pulse.TodayOrderCount} orders  •  Avg order {CurrencyDisplay.FormatPlain(pulse.AverageOrderValue)}  •  {salesVsYesterday}  •  Yesterday {CurrencyDisplay.FormatPlain(pulse.YesterdaySales)}";

        _tiles.SuspendLayout();
        _tiles.Controls.Clear();

        AddTile(0, 0, "BEST SELLER", pulse.BestSellerName is { } name ? name : NotAvailable,
            pulse.BestSellerName is null ? null : $"{pulse.BestSellerQuantity:0.##} sold today");

        AddTile(1, 0, "HIGHEST REVENUE", pulse.HighestRevenueProductName is { } top ? top : NotAvailable,
            pulse.HighestRevenueProductName is null ? null : CurrencyDisplay.FormatPlain(pulse.HighestRevenueAmount));

        AddTile(2, 0, "AVG ORDER TIME", pulse.AverageOrderTimeSeconds is { } secs
            ? $"{TimeSpan.FromSeconds(secs):hh\\:mm\\:ss}"
            : NotAvailable,
            pulse.AverageOrderTimeSeconds is null ? "No completed orders today" : "From open to completion");

        AddTile(0, 1, "REVENUE OPPORTUNITY",
            pulse.BeverageInfoAvailable ? CurrencyDisplay.FormatPlain(pulse.BeverageAddOnRevenueOpportunity ?? 0m) : NotAvailable,
            pulse.BeverageInfoAvailable
                ? $"{pulse.OrdersWithoutBeverageCount} orders without a beverage"
                : "No beverage category configured");

        AddTile(1, 1, "LOW STOCK", pulse.InventoryAvailable ? FormatLowStock(pulse) : "No inventory tracking configured",
            pulse.InventoryAvailable ? null : "Connect the Inventory module to see low-stock items");

        AddTile(2, 1, "ORDERS TODAY", pulse.TodayOrderCount.ToString("N0"), "Completed sales");

        _tiles.ResumeLayout(true);
    }

    private static string FormatLowStock(RestaurantPulseDto pulse)
    {
        if (pulse.LowStockItems.Count == 0)
        {
            return "All stocked";
        }

        return string.Join(Environment.NewLine, pulse.LowStockItems.Take(3).Select(i => $"{i.ProductName}: {i.QuantityOnHand:0.##}"));
    }

    private void AddTile(int column, int row, string caption, string value, string? footnote)
    {
        int s(int v) => DesktopDpi.Scale(v, this);

        var tile = new DevExpress.XtraEditors.PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(s(6)),
            Padding = new Padding(s(16), s(14), s(16), s(14)),
            BackColor = TileBack
        };
        tile.Appearance.BackColor = TileBack;
        tile.Appearance.Options.UseBackColor = true;
        tile.Appearance.BorderColor = TileBorder;
        tile.Appearance.Options.UseBorderColor = true;
        tile.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0),
            BackColor = TileBack
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblCaption = new LabelControl
        {
            Text = caption,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, s(6))
        };
        lblCaption.Appearance.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblCaption.Appearance.ForeColor = Muted;
        lblCaption.Appearance.Options.UseFont = true;
        lblCaption.Appearance.Options.UseForeColor = true;
        lblCaption.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lblCaption.Appearance.Options.UseTextOptions = true;

        var lblValue = new LabelControl
        {
            Text = value,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(0, 0, 0, s(6))
        };
        lblValue.Appearance.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        lblValue.Appearance.ForeColor = Accent;
        lblValue.Appearance.Options.UseFont = true;
        lblValue.Appearance.Options.UseForeColor = true;
        lblValue.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lblValue.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        lblValue.Appearance.Options.UseTextOptions = true;

        var lblFootnote = new LabelControl
        {
            Text = footnote ?? string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0),
            Visible = footnote is not null
        };
        lblFootnote.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblFootnote.Appearance.ForeColor = Muted;
        lblFootnote.Appearance.Options.UseFont = true;
        lblFootnote.Appearance.Options.UseForeColor = true;
        lblFootnote.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lblFootnote.Appearance.Options.UseTextOptions = true;

        layout.Controls.Add(lblCaption, 0, 0);
        layout.Controls.Add(lblValue, 0, 1);
        layout.Controls.Add(lblFootnote, 0, 2);
        tile.Controls.Add(layout);

        _tiles.Controls.Add(tile, column, row);
    }
}
