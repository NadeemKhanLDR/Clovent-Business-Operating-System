using Clovent.Desktop.Forms.Base;
using Clovent.Restaurant.Application.Orders.Queries;
using DevExpress.XtraGrid.Views.Grid;

namespace Clovent.Desktop.Restaurant.Orders;

public sealed partial class RestaurantPosForm
{
    private readonly Dictionary<TableLayoutStyle, float> _logicalLayoutSizes = [];
    private int _lastLayoutDpi;

    private void CaptureLayoutMetrics(Control control)
    {
        if (control is TableLayoutPanel table)
        {
            foreach (RowStyle row in table.RowStyles)
            {
                if (row.SizeType == SizeType.Absolute)
                {
                    _logicalLayoutSizes.Add(row, row.Height);
                }
            }

            foreach (ColumnStyle column in table.ColumnStyles)
            {
                if (column.SizeType == SizeType.Absolute)
                {
                    _logicalLayoutSizes.Add(column, column.Width);
                }
            }
        }

        foreach (Control child in control.Controls)
        {
            CaptureLayoutMetrics(child);
        }
    }

    private void ScaleLayoutMetrics(int dpi)
    {
        if (_logicalLayoutSizes.Count == 0 || _lastLayoutDpi == dpi)
        {
            return;
        }

        _lastLayoutDpi = dpi;
        _rightPanelWidth = DesktopDpi.Scale((int)_logicalLayoutSizes[_tlpBody.ColumnStyles[2]], dpi);
        SuspendLayout();
        foreach (var (style, logical) in _logicalLayoutSizes)
        {
            var size = DesktopDpi.Scale((int)logical, dpi);
            if (style is RowStyle row)
            {
                row.Height = size;
            }
            else if (style is ColumnStyle column)
            {
                column.Width = size;
            }
        }
        LayoutOrderToolbar();
        LayoutCartHeader();
        ApplyQuickOrdersStripState();
        ApplyActiveOrdersState();
        ResumeLayout(true);
        RestaurantPosForm_Resize(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ScaleLayoutMetrics(DeviceDpi);
    }

    private void LayoutOrderToolbar(int? availableWidth = null)
    {
        if (IsDisposed || Disposing || _managedResourcesReleased || _headerTable is null || _headerTable.IsDisposed ||
            tlpMain is null || tlpMain.IsDisposed || _headerActions is null ||
            _orderStatusLabel is null || _cancelOrderButton is null || headerBorder is null)
        {
            return;
        }

        int width = availableWidth ?? _headerTable.ClientSize.Width;
        if (_logicalLayoutSizes.Count == 0 || width <= 0)
        {
            return;
        }

        int dpi = _lastLayoutDpi > 0 ? _lastLayoutDpi : DeviceDpi;
        int baseHeight = DesktopDpi.Scale((int)_logicalLayoutSizes[_headerTable.RowStyles[0]], dpi);
        int prefixWidth = 0;
        for (int column = 0; column < 4; column++)
        {
            var control = _headerTable.GetControlFromPosition(column, 0);
            if (control is null || control.IsDisposed) continue;
            prefixWidth += control.GetPreferredSize(Size.Empty).Width + control.Margin.Horizontal;
        }

        int cancelWidth = _currentOrder?.Status is "Open" or "Held"
            ? Math.Max(DesktopDpi.Scale((int)_logicalLayoutSizes[_headerTable.ColumnStyles[6]], dpi),
                _cancelOrderButton.GetPreferredSize(Size.Empty).Width + _cancelOrderButton.Margin.Horizontal)
            : 0;
        const TextFormatFlags singleLine = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        var caption = TextRenderer.MeasureText(_orderStatusLabel.Text, _orderStatusLabel.Appearance.Font, Size.Empty, singleLine);
        int badgeInsets = _orderStatusLabel.Padding.Horizontal + _orderStatusLabel.Margin.Horizontal + 2;
        int designerBadgeWidth = DesktopDpi.Scale((int)_logicalLayoutSizes[_headerTable.ColumnStyles[5]], dpi);
        int desiredBadgeWidth = Math.Max(designerBadgeWidth, caption.Width + badgeInsets);
        int spaceForSearchAndBadge = width - prefixWidth - cancelWidth;
        int searchAllowance = DesktopDpi.Scale(112, dpi);
        int actionsWidth = _headerActions.GetPreferredSize(Size.Empty).Width;
        bool wrapActions = width <= DesktopDpi.Scale(1100, dpi) ||
            spaceForSearchAndBadge < desiredBadgeWidth + searchAllowance + actionsWidth;
        int badgeWidth = Math.Max(0, Math.Min(desiredBadgeWidth, spaceForSearchAndBadge -
            (wrapActions ? DesktopDpi.Scale(64, dpi) : searchAllowance + actionsWidth)));
        // The header can briefly report a very small width during resize or DPI changes.
        // Size the toolbar for at most two status lines so wrapping cannot consume the body.
        int badgeLines = _currentOrder is not null && badgeWidth < caption.Width + badgeInsets ? 2 : 1;
        int badgeHeight = badgeLines * caption.Height + _orderStatusLabel.Margin.Vertical + _orderStatusLabel.Padding.Vertical + 2;
        int firstRow = Math.Max(baseHeight, badgeHeight);
        int secondRow = wrapActions ? baseHeight : 0;
        int designerToolbarHeight = DesktopDpi.Scale((int)_logicalLayoutSizes[tlpMain.RowStyles[0]], dpi);
        int toolbarHeight = Math.Max(designerToolbarHeight, firstRow + headerBorder.Height) + secondRow;
        int actionsRow = wrapActions ? 1 : 0;

        if (_headerTable.GetRow(_headerActions) == actionsRow &&
            _headerTable.RowStyles[0].Height == firstRow && _headerTable.RowStyles[1].Height == secondRow &&
            _headerTable.ColumnStyles[5].Width == badgeWidth && _headerTable.ColumnStyles[6].Width == cancelWidth &&
            tlpMain.RowStyles[0].Height == toolbarHeight)
        {
            return;
        }

        tlpMain.SuspendLayout();
        _headerTable.SuspendLayout();
        if (_headerTable.GetRow(_headerActions) != actionsRow)
        {
            _headerTable.SetColumnSpan(_headerActions, 1);
            _headerTable.SetCellPosition(_headerActions,
                new TableLayoutPanelCellPosition(wrapActions ? 0 : 7, actionsRow));
            if (wrapActions)
            {
                _headerTable.SetColumnSpan(_headerActions, 8);
            }
        }

        _headerTable.ColumnStyles[5].Width = badgeWidth;
        _headerTable.ColumnStyles[6].Width = cancelWidth;
        _headerTable.RowStyles[0].Height = firstRow;
        _headerTable.RowStyles[1].Height = secondRow;
        tlpMain.RowStyles[0].Height = toolbarHeight;
        _headerTable.ResumeLayout(true);
        tlpMain.ResumeLayout(true);
    }

    private void LayoutCartHeader()
    {
        if (IsDisposed || Disposing || pnlCartHeaderCombined is null || pnlCartHeaderCombined.IsDisposed ||
            _lblCartOrderNo is null || _tlpRightRows is null)
        {
            return;
        }

        var table = pnlCartHeaderCombined;
        int availableWidth = table.DisplayRectangle.Width - _lblCartOrderNo.Margin.Horizontal;
        if (availableWidth <= 0)
        {
            return;
        }

        int firstRowHeight = (int)table.RowStyles[0].Height;
        int inlineWidth = availableWidth - (int)(table.ColumnStyles[0].Width + table.ColumnStyles[2].Width);
        var font = _lblCartOrderNo.Appearance.Font;
        int textWidth = TextRenderer.MeasureText(_lblCartOrderNo.Text, font, Size.Empty,
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
        bool needsSecondRow = textWidth > inlineWidth;

        int secondRowHeight = needsSecondRow
            ? Math.Max(firstRowHeight, TextRenderer.MeasureText(_lblCartOrderNo.Text, font,
                new Size(availableWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix).Height
                + _lblCartOrderNo.Margin.Vertical)
            : 0;
        if (table.GetRow(_lblCartOrderNo) == (needsSecondRow ? 1 : 0) &&
            table.RowStyles[1].Height == secondRowHeight &&
            _tlpRightRows.RowStyles[1].Height == firstRowHeight + secondRowHeight)
        {
            return;
        }

        table.SuspendLayout();
        if (needsSecondRow)
        {
            table.SetCellPosition(_lblCartOrderNo, new TableLayoutPanelCellPosition(0, 1));
            table.SetColumnSpan(_lblCartOrderNo, 3);
        }
        else
        {
            table.SetColumnSpan(_lblCartOrderNo, 1);
            table.SetCellPosition(_lblCartOrderNo, new TableLayoutPanelCellPosition(1, 0));
        }
        table.RowStyles[1].Height = secondRowHeight;
        _tlpRightRows.RowStyles[1].Height = firstRowHeight + secondRowHeight;
        table.ResumeLayout(true);
    }

    private void InitializeLayoutBehavior()
    {
        _cancelOrderButton.Click += CancelOrderButton_Click;
        // The Operations button already has the full row as its minimum height.
        _operationsButton.Margin = new Padding(_operationsButton.Margin.Left, 0, _operationsButton.Margin.Right, 0);
        // Reserve both rows before the parent assigns bounds to its children.
        tlpMain.Layout += (_, _) => LayoutOrderToolbar(tlpMain.ClientSize.Width);
        _orderStatusLabel.TextChanged += (_, _) => LayoutOrderToolbar();
        _cashierLabel.TextChanged += (_, _) => LayoutOrderToolbar();

        pnlCartHeaderCombined.SizeChanged += (_, _) => LayoutCartHeader();
        _lblCartOrderNo.TextChanged += (_, _) => LayoutCartHeader();

        tlpSummary.CellPaint += (s, e) =>
        {
            if (e.Row == 2)
            {
                using var pen = new Pen(Color.FromArgb(226, 232, 240), 1.5F); // slate-200 line
                e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Top, e.CellBounds.Right, e.CellBounds.Top);
            }
        };
        _placeOrderButton.Click += async (s, e) =>
        {
            if (_currentOrder is null) return;
            if (_continuityCoordinator?.IsContinuityModeActive == true)
            {
                ShowPaymentDialog();
                return;
            }
            await EnsureOrderResumedIfHeldAsync();
            var totals = await _mediator.Send(new GetOrderSummaryQuery(_currentOrder.OrderId));
            if (totals.Balance > 0m)
            {
                ShowPaymentDialog();
            }
            else
            {
                await TryRunAsync(CompleteAsync, "complete this order");
            }
        };
        pnlOrderContext.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(203, 213, 225), 1F);
            int y = pnlOrderContext.Height - 1;
            e.Graphics.DrawLine(pen, 0, y, pnlOrderContext.Width, y);
        };
        _tlpRightRows.CellPaint += (s, e) =>
        {
            if (e.Row == 0 || e.Row == 1 || e.Row == 2 || e.Row == 3 || e.Row == 4 || e.Row == 5)
            {
                using var pen = new Pen(Color.FromArgb(203, 213, 225), 1F); // slate-300 line for clear separation
                e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            }
        };
        _btnGridView.Click += (s, e) => SetViewMode("Grid");
        _btnListView.Click += (s, e) => SetViewMode("List");
        _productViewport.Resize += (_, _) => SizeListRows();
        _paginationPanel.Paint += (s, e) =>
        {
            using var pen = new Pen(DividerColor);
            e.Graphics.DrawLine(pen, 0, 0, _paginationPanel.Width, 0);
        };
        _btnPrevPage.Click += (_, _) => ChangePage(_currentPage - 1);
        _btnNextPage.Click += (s, e) => ChangePage(_currentPage + 1);
        _btnToggleActiveOrders.Click += (s, e) =>
        {
            StartSidebarAnimation(!_activeOrdersExpanded);
        };
        _cboSidebarFilter.SelectedIndex = 0;
        _cboSidebarFilter.SelectedIndexChanged += async (s, e) =>
        {
            _activeOrdersFilter = _cboSidebarFilter.Text switch
            {
                "Take Away" => "TakeAway",
                "Closed" => "Closed",
                "Wait List" => "WaitList",
                _ => "ActiveOrders"
            };
            await RefreshActiveOrdersAsync();
        };
        _sidebarOrdersFlow.Resize += (_, _) => SizeSidebarOrderCards();
        _btnCategoriesScrollLeft.Click += (s, e) =>
        {
            _categoryButtonsPanel.HorizontalScroll.Value = Math.Max(0, _categoryButtonsPanel.HorizontalScroll.Value - 150);
            UpdateCategoryScrollButtons();
        };
        _btnCategoriesScrollRight.Click += (s, e) =>
        {
            _categoryButtonsPanel.HorizontalScroll.Value = Math.Min(_categoryButtonsPanel.HorizontalScroll.Maximum, _categoryButtonsPanel.HorizontalScroll.Value + 150);
            UpdateCategoryScrollButtons();
        };
        _categoryButtonsPanel.Resize += (s, e) => UpdateCategoryScrollButtons();

        _newDiningButton.Click += NewDiningButton_Click;
        _newDeliveryButton.Click += NewDeliveryButton_Click;
        _recallButton.Click += RecallButton_Click;
        _clearButton.Click += ClearButton_Click;
        _checkoutPrintButton.Click += PrintBillButton_Click;

        var memoEdit = new DevExpress.XtraEditors.Repository.RepositoryItemMemoEdit
        {
            WordWrap = true
        };
        _lineGrid.RepositoryItems.Add(memoEdit);
        _lineGridColumnName.ColumnEdit = memoEdit;

        _customerPicker.QueryPopUp += CustomerPicker_QueryPopUp;
        var popupView = _customerPicker.Properties.PopupView;
        if (popupView != null)
        {
            popupView.Columns.Clear();

            popupView.Columns.AddField("CustomerId").Visible = false;
            var colCode = popupView.Columns.AddField("CustomerCode");
            colCode.Caption = "Code";
            colCode.Visible = true;
            colCode.Width = 65;

            var colName = popupView.Columns.AddVisible("Name", "Name");
            colName.Width = 240;
            colName.MinWidth = 120;

            var colPhone = popupView.Columns.AddVisible("Phone", "Phone");
            colPhone.Width = 120;
            colPhone.MinWidth = 90;

            var colCreditAllowed = popupView.Columns.AddVisible("CreditAllowedDisplay", "Credit");
            colCreditAllowed.Width = 100;
            colCreditAllowed.MinWidth = 75;
            colCreditAllowed.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            colCreditAllowed.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

            var colBalance = popupView.Columns.AddVisible("BalanceDisplay", "Balance");
            colBalance.Width = 110;
            colBalance.MinWidth = 80;
            colBalance.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;
            colBalance.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;

            if (popupView is DevExpress.XtraGrid.Views.Grid.GridView gv)
            {
                gv.OptionsView.ShowGroupPanel = false;
                gv.OptionsView.ShowIndicator = false;
            }
        }

        _customerPicker.CustomDisplayText += (s, e) =>
        {
            if (e.Value is Guid custId && _customerPicker.Properties.DataSource is List<CustomerPickerRow> rows)
            {
                var match = rows.FirstOrDefault(r => r.CustomerId == custId);
                if (match != null)
                {
                    e.DisplayText = string.IsNullOrWhiteSpace(match.CustomerCode) || match.CustomerCode == "-"
                        ? match.Name
                        : $"[{match.CustomerCode}] {match.Name}";
                }
            }
        };

    }
}
