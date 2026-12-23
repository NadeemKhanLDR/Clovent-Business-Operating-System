using Clovent.Desktop.Forms.Base;
using Clovent.Restaurant.Application.Customers.Queries;
using Clovent.Restaurant.Application.Orders.Commands;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.Orders;

public sealed partial class RestaurantPosForm
{
    private bool _selectingCustomer;

    private void CustomerPicker_QueryPopUp(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_continuityCoordinator?.IsContinuityModeActive == true) return;
        e.Cancel = true;
        if (_selectingCustomer || _isRefreshingOrder || _currentOrder is not { } order) return;
        _selectingCustomer = true;
        // Leave the lookup's focus/close event sequence before opening the selector.
        BeginInvoke(new Action(async () =>
        {
            try
            {
                await TryRunAsync(() => ChooseOrderCustomerAsync(order.OrderId), "select the order customer");
            }
            finally { _selectingCustomer = false; }
        }));
    }

    internal static bool CustomerMatches(string code, string name, string? phone, string input)
    {
        var term = input.Trim();
        return code.Contains(term, StringComparison.OrdinalIgnoreCase)
            || name.Contains(term, StringComparison.OrdinalIgnoreCase)
            || phone?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
    }

    private async Task ChooseOrderCustomerAsync(Guid orderId)
    {
        bool CanAssign() => !IsDisposed && !Disposing && _currentOrder?.OrderId == orderId
            && _customerPicker.Enabled && _continuityCoordinator?.IsContinuityModeActive != true;
        if (!CanAssign()) return;
        var customers = (await _mediator.Send(new ListCustomersQuery())).Where(c => c.IsActive)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name).Select(c => new CustomerPickerRow(
                c.CustomerId, c.Code, c.Name, c.MobileNumber, c.IsCreditAllowed ? "Yes" : "No",
                CurrencyDisplay.FormatPlain(c.OutstandingBalance))).ToList();
        if (!CanAssign()) return;

        using var dialog = new XtraForm { Text = $"Select customer for {_currentOrder!.OrderNumber}" };
        DesktopDialogSizing.Apply(dialog, 780, 490, 480, 340, this, resizable: true);
        var search = new TextEdit { Dock = DockStyle.Top, AccessibleName = "Find customer" };
        search.Properties.NullValuePrompt = "Find by code, name or phone";
        var grid = new GridControl { Dock = DockStyle.Fill, AccessibleName = "Active customers" };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.AutoPopulateColumns = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.RowHeight = DesktopDpi.Scale(36, this);
        view.Columns.AddVisible(nameof(CustomerPickerRow.CustomerCode), "Code").Width = 85;
        view.Columns.AddVisible(nameof(CustomerPickerRow.Name), "Customer").Width = 240;
        view.Columns.AddVisible(nameof(CustomerPickerRow.Phone), "Phone").Width = 145;
        view.Columns.AddVisible(nameof(CustomerPickerRow.CreditAllowedDisplay), "Credit").Width = 75;
        view.Columns.AddVisible(nameof(CustomerPickerRow.BalanceDisplay), "Balance").Width = 110;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new SimpleButton { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var select = new SimpleButton { Text = "Use customer", AutoSize = true, Enabled = false };
        var clear = new SimpleButton { Text = "Clear customer", AutoSize = true };
        actions.Controls.AddRange([cancel, select, clear]);
        dialog.Controls.AddRange([grid, search, actions]);
        dialog.CancelButton = cancel;
        dialog.AcceptButton = select;
        Guid? selected = null;
        void UpdateSelection()
        {
            var row = view.GetFocusedRow() as CustomerPickerRow;
            select.Enabled = row != null;
            select.Text = row == null ? "Use customer" : $"Use {row.CustomerCode}";
        }
        void Filter()
        {
            grid.DataSource = customers.Where(c => CustomerMatches(c.CustomerCode, c.Name, c.Phone, search.Text)).ToList();
            view.FocusedRowHandle = view.DataRowCount == 0 ? GridControl.InvalidRowHandle : 0;
            UpdateSelection();
        }
        search.EditValueChanged += (_, _) => Filter();
        view.FocusedRowChanged += (_, _) => UpdateSelection();
        dialog.Shown += (_, _) => { Filter(); search.Focus(); };
        select.Click += (_, _) =>
        {
            if (view.GetFocusedRow() is not CustomerPickerRow row) return;
            selected = row.CustomerId;
            dialog.DialogResult = DialogResult.OK;
        };
        clear.Click += (_, _) => dialog.DialogResult = DialogResult.OK;
        if (dialog.ShowDialog(this) != DialogResult.OK || !CanAssign()) return;
        if (selected != _currentOrder!.CustomerId)
            await RunOrderActionAsync(new SetOrderCustomerCommand(orderId, selected));
        if (CanAssign()) SetSelectedCustomerId(_currentOrder!.CustomerId ?? Guid.Empty, customers);
    }
}
