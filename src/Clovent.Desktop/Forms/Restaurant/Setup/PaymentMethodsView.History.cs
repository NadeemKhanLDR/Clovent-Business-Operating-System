using Clovent.Desktop.Forms.Base;
using System.Text.Json;
using Clovent.Restaurant.Application.PaymentMethods;
using Clovent.Restaurant.Orders;

namespace Clovent.Desktop.Forms.Restaurant.Setup;

partial class PaymentMethodsView
{
    private static ReceiptSnapshot? Receipt(MethodTransaction row)
    {
        if (string.IsNullOrWhiteSpace(row.Snapshot)) return null;
        try { return JsonSerializer.Deserialize<ReceiptSnapshot>(row.Snapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
        catch (JsonException) { return null; }
    }

    private async Task History(MethodRow item, bool inUse)
    {
        var area = Screen.FromControl(this).WorkingArea;
        // Keep the controls proportional on high-DPI displays with limited working space.
        int dpi = Math.Clamp(Math.Min(DeviceDpi, area.Width * 96 / 1360), 96, 192);
        int Px(int value) => DesktopDpi.Scale(value, dpi);
        using var body = new Font("Segoe UI", Px(18), GraphicsUnit.Pixel);
        using var heading = new Font("Segoe UI", Px(24), FontStyle.Bold, GraphicsUnit.Pixel);
        using var bold = new Font(body, FontStyle.Bold);
        using var form = new Form
        {
            Text = inUse ? "Payment Method in Use" : "Payment Transactions",
            StartPosition = FormStartPosition.CenterParent, Font = body,
            BackColor = Color.White, Padding = new Padding(Px(18)),
            MinimumSize = new Size(Math.Min(area.Width, Px(980)), Math.Min(area.Height, Px(560))),
            Size = new Size(area.Width * 96 / 100, area.Height * 92 / 100)
        };
        var title = new Label { Dock = DockStyle.Top, Height = Px(44), Font = heading, ForeColor = Accent, AutoEllipsis = true };
        var note = new Label { Dock = DockStyle.Top, Height = Px(54), ForeColor = Color.FromArgb(65,83,93), Text = inUse
            ? "Financial records are linked to this method. Deactivation preserves history and prevents new payments."
            : "Only transactions in your scope are shown. Voided payments contribute zero to the total." };
        var term = new TextBox { PlaceholderText = "Invoice or reference", Width = Px(210) };
        var start = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = BusinessDateFormatter.EditorPattern, Value = BusinessDateTimeService.Instance.Today.ToDateTime(TimeOnly.MinValue), ShowCheckBox = true, Checked = false, Width = Px(182) };
        var end = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = BusinessDateFormatter.EditorPattern, Value = BusinessDateTimeService.Instance.Today.ToDateTime(TimeOnly.MinValue), ShowCheckBox = true, Checked = false, Width = Px(182) };
        var type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Px(145) };
        type.Font = body;
        type.Height = type.PreferredHeight;
        type.Items.AddRange(["All types","Sale","Refund","Collection"]); type.SelectedIndex = 0;

        TableLayoutPanel Toolbar(params Control[] controls)
        {
            var bar = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = controls.Length,
                RowCount = 1, Padding = new Padding(0,Px(8),0,Px(8)) };
            foreach (var control in controls)
            {
                bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                control.Anchor = AnchorStyles.Left;
                control.Margin = new Padding(0,0,Px(8),0);
                if (control is Button button)
                {
                    button.AutoSize = true;
                    button.MinimumSize = new Size(Px(84),Px(42));
                    button.Padding = new Padding(Px(8),0,Px(8),0);
                }
                bar.Controls.Add(control);
            }
            return bar;
        }

        var apply = Command("Apply",true);
        var filters = Toolbar(new Label { Text="Invoice", AutoSize=true },term,new Label {Text="From",AutoSize=true},start,new Label {Text="To",AutoSize=true},end,type,apply);
        var table = CreateGrid();
        table.ReadOnly = true;
        table.ColumnHeadersDefaultCellStyle.Font = bold;
        table.ColumnHeadersHeight = Px(48);
        table.RowTemplate.Height = Px(50);
        table.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247,250,250);
        table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        foreach (var (caption,width) in new (string,int)[]{("Invoice / Ref.",160),("Date and time",192),("Customer",155),("Type",105),("Invoice total",135),("Method amount",168),("Status",125),("Cashier",165),("Branch",165)})
        {
            var col = table.Columns.Add("c"+table.Columns.Count,caption);
            var column = table.Columns[col];
            column.FillWeight = width;
            column.MinimumWidth = Math.Max(Px(width), TextRenderer.MeasureText(caption,bold).Width + Px(18));
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (col is 4 or 5) column.HeaderCell.Style.Alignment = column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        var previous = Command("‹ Previous");
        var next = Command("Next ›");
        var page = new Label { AutoSize=true };
        var invoice = Command("View Invoice");
        var expand = Command("View Transactions"); expand.Visible = inUse;
        var deactivate = Command("Deactivate"); deactivate.Visible = inUse && item.Active && !item.Required;
        if (inUse && item.Required) note.Text = "This system tender is required for payments, refunds or customer balances. Its history is read-only.";
        else if (inUse && !item.Active) note.Text = "This method is inactive. Its financial history is preserved.";
        var close = Command("Cancel"); close.DialogResult = DialogResult.Cancel;
        deactivate.ForeColor = Color.Firebrick;
        var footer = Toolbar(previous,page,next,invoice,expand,deactivate,close);
        Panel ScrollableBar(TableLayoutPanel bar, DockStyle dock)
        {
            bar.Dock = DockStyle.None;
            bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var panel = new Panel { Dock = dock, AutoScroll = true };
            panel.Controls.Add(bar);
            void Fit() => panel.Height = bar.Height + (bar.Width > panel.Width ? SystemInformation.HorizontalScrollBarHeight : 0);
            bar.SizeChanged += (_,_) => Fit();
            panel.SizeChanged += (_,_) => Fit();
            Fit();
            return panel;
        }
        form.Controls.AddRange([table,ScrollableBar(footer,DockStyle.Bottom),ScrollableBar(filters,DockStyle.Top),note,title]);
        form.CancelButton = close; form.AcceptButton = apply;
        HistoryFilter filter = new(item.Id,"",null,null,"",0);
        async Task LoadPage(HistoryFilter requested)
        {
            filters.Enabled = footer.Enabled = false;
            try
            {
                var result = await Send(new(History:requested));
                if (form.IsDisposed) return;
                filter = requested;
                title.Text = $"{item.Name}    •    {(item.Active ? "Active" : "Inactive")}   |   {result.Count:N0} transactions   |   Rs. {result.Total:N2}";
                table.Rows.Clear();
                foreach (var row in result.Rows!)
                {
                    var bill = Receipt(row);
                    var i = table.Rows.Add(row.Reference,DateTimeDisplay.Format(row.Posted),row.Customer??"—",row.Kind,
                        bill?.GrandTotal.ToString("N2")??"—",row.Amount.ToString("N2"),row.Status,row.Cashier??bill?.CashierName??"—",row.Branch??"—");
                    table.Rows[i].Tag = row;
                }
                invoice.Enabled = table.CurrentRow?.Tag is MethodTransaction first && Receipt(first)!=null;
                page.Text = $"Page {filter.Page+1} of {Math.Max(1,(result.Count+49)/50)}";
                previous.Enabled = filter.Page>0;
                next.Enabled = (filter.Page+1)*50 < result.Count;
            }
            catch when (form.Visible) { MessageBox.Show(form,"Unable to load transactions. Check the filters and try again."); }
            finally { if (!form.IsDisposed) filters.Enabled = footer.Enabled = true; }
        }
        apply.Click += async (_,_) => await LoadPage(new(item.Id,term.Text.Trim(),start.Checked?start.Value:null,
            end.Checked?end.Value:null,type.SelectedIndex==0?"":type.Text,0));
        previous.Click += async (_,_) => await LoadPage(filter with {Page=filter.Page-1});
        next.Click += async (_,_) => await LoadPage(filter with {Page=filter.Page+1});
        expand.Click += (_,_) => { form.WindowState=FormWindowState.Maximized; expand.Visible=false; };
        deactivate.Click += (_,_) => form.DialogResult=DialogResult.Yes;
        invoice.Enabled = false;
        table.SelectionChanged += (_,_) => invoice.Enabled = table.CurrentRow?.Tag is MethodTransaction t && Receipt(t)!=null;
        invoice.Click += (_,_) =>
        {
            if (table.CurrentRow?.Tag is not MethodTransaction t || Receipt(t) is not { } bill) return;
            using var detail = new Form { Text = "Invoice  " + bill.OrderNumber, ClientSize = new Size(620,460),
                StartPosition = FormStartPosition.CenterParent, Font=form.Font, Padding = new Padding(14) };
            detail.Controls.Add(new TextBox { Dock=DockStyle.Fill, Multiline=true, ReadOnly=true, ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White, Lines = [$"Invoice {bill.OrderNumber}     {DateTimeDisplay.Format(bill.CompletedAtUtc)}",t.Customer??"", "",
                ..bill.Items.Select(x=>$"{x.Name}    {x.Quantity:G29} × {x.UnitPrice:N2}    {x.LineTotal:N2}"),
                "",$"Tax {bill.TaxTotal:N2}    Discount {bill.DiscountTotal:N2}    Service {bill.ServiceChargeTotal:N2}",
                $"Total Rs. {bill.GrandTotal:N2}", "", ..bill.Payments.Select(x=>$"{x.PaymentMethodName}    {x.Amount:N2}")] });
            detail.Shown += (_,_) => ((TextBox)detail.Controls[0]).Select(0,0);
            detail.ShowDialog(form);
        };
        form.FormClosing += (_,e) => { if (!footer.Enabled) e.Cancel = true; };
        await LoadPage(filter);
        if (!IsDisposed && form.ShowDialog(this)==DialogResult.Yes)
        {
            CheckDefault(item);
            await Send(new(Change:new(item,item.Name,false)));
            await Committed(item.Id);
        }
    }
    private static void CheckDefault(MethodRow item)
    {
        if (string.Equals(PosSettingsStore.LoadDefaultPaymentMethod(),item.Name,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose another default in Restaurant Setup before changing this payment method.");
    }

    private async Task Delete(MethodRow item, int index)
    {
        if ((await Send(new(Check:item.Id))).Referenced || item.Transactions > 0)
        {
            await History(item,true);
            return;
        }
        if (item.Required) { _notice.Text = "This system tender is required for payments, refunds or customer balances."; return; }
        CheckDefault(item);
        using var confirm = new Form { Text = "Delete Payment Method", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(460,145), Font = new Font("Segoe UI",15,GraphicsUnit.Pixel), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox=false, MinimizeBox=false, Padding=new Padding(14) };
        var yes = Command("Delete"); yes.ForeColor = Color.Firebrick; yes.DialogResult = DialogResult.OK;
        var no = Command("Cancel"); no.DialogResult = DialogResult.Cancel;
        confirm.CancelButton = no;
        var bar = Bar(no,yes); bar.Dock = DockStyle.Bottom;
        confirm.Controls.Add(new Label { Dock = DockStyle.Fill, Text = $"Are you sure you want to delete the payment method \"{item.Name}\"?" });
        confirm.Controls.Add(bar);
        if (confirm.ShowDialog(this) != DialogResult.OK) return;
        Guid? next = _methodView.GetRow(index+1) is PaymentMethodRow after ? after.Id :
            _methodView.GetRow(index-1) is PaymentMethodRow before ? before.Id : null;
        await Send(new(Change:new(item,item.Name,item.Active,true)));
        await Committed(next);
    }
    private static readonly Color Accent = Color.FromArgb(19, 112, 86);
    private static DataGridViewButtonColumn ActionColumn(string caption, int width) => new()
    {
        HeaderText = "", Name = caption, ToolTipText = caption, Width = width, ReadOnly = true,
        FlatStyle = FlatStyle.Flat, DefaultCellStyle = new() { ForeColor = caption == "Delete" ? Color.Firebrick : Accent,
            BackColor = Color.White, Padding = new Padding(3), Alignment = DataGridViewContentAlignment.MiddleCenter }
    };

    private static FlowLayoutPanel Bar(params Control[] items)
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 3, 0, 10) };
        foreach (var item in items)
        {
            item.Margin = new Padding(0, item is Button ? 0 : 5, 9, 4);
            bar.Controls.Add(item);
        }
        return bar;
    }

    private static Button Command(string text, bool primary = false) => new()
    {
        Text = text, FlatStyle = FlatStyle.Flat, AutoSize = false,
        Size = new Size(Math.Max(84, 28 + text.Length * 8), 38),
        ForeColor = primary ? Color.White : Accent, BackColor = primary ? Accent : Color.White,
        Cursor = Cursors.Hand, MinimumSize = new Size(78, 36)
    };

    private static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackgroundColor = Color.White,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2, AutoGenerateColumns = false,
        RowTemplate = { Height = 44 }, EnableHeadersVisualStyles = false, ColumnHeadersHeight = 42,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
        ColumnHeadersDefaultCellStyle = new() { BackColor = Color.FromArgb(234,241,241), ForeColor = Color.FromArgb(42,64,73), Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel) },
        GridColor = Color.FromArgb(225,233,235), CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        DefaultCellStyle = new() { SelectionBackColor = Color.FromArgb(218,243,234), SelectionForeColor = Color.FromArgb(12,70,58),
            ForeColor = Color.FromArgb(40,55,65), Padding = new Padding(4,0,4,0), NullValue = "—" }
    };
}
