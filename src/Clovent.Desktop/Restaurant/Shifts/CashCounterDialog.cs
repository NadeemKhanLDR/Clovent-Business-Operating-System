using Clovent.Desktop.Forms.Base;
using DevExpress.XtraEditors;

namespace Clovent.Desktop.Restaurant.Shifts;

internal sealed class CashCounterDialog : XtraForm
{
    public decimal Total { get; private set; }

    public CashCounterDialog()
    {
        Text = $"Count cash ({CurrencyDisplay.SymbolOrCode})";
        StartPosition = FormStartPosition.CenterParent;
        DesktopDialogSizing.Apply(this, 460, 560, 380, 400, null, true);
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoScroll = true, Padding = new Padding(10) };
        for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        var apply = new SimpleButton { Dock = DockStyle.Bottom, DialogResult = DialogResult.OK, Height = DesktopDpi.Scale(42, this) };
        Controls.Add(grid);
        Controls.Add(apply);
        foreach (var title in new[] { "Denomination", "Quantity", "Total" })
            grid.Controls.Add(new LabelControl { Text = title });
        decimal[] values = CurrencyDisplay.CurrencyCode.Equals("PKR", StringComparison.OrdinalIgnoreCase)
            ? [5000, 1000, 500, 100, 50, 20, 10, 5, 2, 1]
            : [100, 50, 20, 10, 5, 2, 1, .5m, .25m, .1m, .05m, .01m];
        var lines = new List<(SpinEdit Face, SpinEdit Quantity, LabelControl Amount)>();
        void UpdateCount()
        {
            Total = 0;
            foreach (var line in lines)
            {
                var amount = line.Face.Value * line.Quantity.Value;
                line.Amount.Text = CurrencyDisplay.FormatPlain(amount);
                Total += amount;
            }
            apply.Text = $"Use count   {CurrencyDisplay.Format(Total)}";
        }
        foreach (var value in values)
        {
            var face = new SpinEdit { Value = value, Dock = DockStyle.Fill };
            var qty = new SpinEdit { Dock = DockStyle.Fill };
            face.Properties.MinValue = qty.Properties.MinValue = 0;
            face.Properties.MaxValue = qty.Properties.MaxValue = 1000000;
            face.Properties.Mask.EditMask = "n2";
            qty.Properties.IsFloatValue = false;
            var label = new LabelControl { Anchor = AnchorStyles.Right };
            lines.Add((face, qty, label));
            grid.Controls.Add(face);
            grid.Controls.Add(qty);
            grid.Controls.Add(label);
            face.ValueChanged += (_, _) => UpdateCount();
            qty.ValueChanged += (_, _) => UpdateCount();
        }
        UpdateCount();
    }
}
