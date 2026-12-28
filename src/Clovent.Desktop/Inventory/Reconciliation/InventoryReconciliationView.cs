using System.Globalization;
using Clovent.Catalog.Application.Variants.Queries;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.MasterData;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;
using Clovent.Inventory.Application.Adjustments.Reconciliation;
using Clovent.MasterData.Application.Warehouses.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Back Office Inventory Reconciliation screen: warehouse/SKU review of stored
/// <c>WarehouseStocks.QuantityOnHand</c> against the signed ledger sum, variance
/// filtering, physical-count entry with live signed-delta preview and validation,
/// owner-confirmed idempotent ledger adjustment, Excel export, and a before/after
/// audit history grid. Feature-gated per
/// <c>feature.inventoryreconciliation.view</c> (which also requires
/// <c>menu.inventoryreconciliation</c>) and <c>feature.inventoryreconciliation.adjust</c>,
/// fail-closed. Control tree lives in the Designer file; this file holds behavior only.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public sealed partial class InventoryReconciliationView : XtraUserControl
{
    private readonly IServiceScope _scope;
    private readonly ScreenOperationGate _gate = new();
    private readonly IMediator _mediator;
    private readonly IFeatureAuthorizationPolicy _featurePolicy;
    private readonly IMenuAuthorizationPolicy? _menuPolicy;
    private readonly IInventoryReconciliationWorkflow _workflow;
    private readonly IInventoryReconciliationHistoryStore _historyStore;
    private readonly ICurrentSession _currentSession;
    private readonly InventoryReconciliationAccess _access;

    private IReadOnlyList<(Guid Id, string Name)> _warehouses = [];
    private Dictionary<Guid, (string Sku, string Name)> _variantsById = [];
    private Dictionary<Guid, string> _warehouseNamesById = [];
    private List<InventoryReconciliationRow> _rows = [];

    private bool _canView;
    private bool _canAdjust;
    private bool _isBusy;
    private bool _suppressNavigationEvents;
    private Guid? _pendingConfirmationId;
    private string? _pendingConfirmationFingerprint;

    /// <summary>Builds the screen and starts its own DI scope for the scoped services it needs.</summary>
    public InventoryReconciliationView(IServiceScopeFactory scopeFactory, ICurrentSession currentSession)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(currentSession);

        _scope = scopeFactory.CreateScope();
        _mediator = new SerializedMediator(_scope.ServiceProvider.GetRequiredService<IMediator>(), _gate);
        _featurePolicy = new SerializedFeatureAuthorizationPolicy(
            _scope.ServiceProvider.GetRequiredService<IFeatureAuthorizationPolicy>(),
            _gate);
        var menuPolicy = _scope.ServiceProvider.GetService<IMenuAuthorizationPolicy>();
        _menuPolicy = menuPolicy is null ? null : new SerializedMenuAuthorizationPolicy(menuPolicy, _gate);
        _workflow = _scope.ServiceProvider.GetRequiredService<IInventoryReconciliationWorkflow>();
        _historyStore = _scope.ServiceProvider.GetRequiredService<IInventoryReconciliationHistoryStore>();
        _currentSession = currentSession;
        _access = new InventoryReconciliationAccess(_currentSession, _menuPolicy, _featurePolicy);

        InitializeComponent();
        ConfigureRuntimeStyling();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _scope.Dispose();
            _gate.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ConfigureRuntimeStyling()
    {
        DesktopStyle.ApplyGridTypography(_gridView);
        DesktopStyle.ApplyGridTypography(_historyGridView);
        DesktopIcons.Apply(_refreshButton, DesktopIcons.Refresh);
        DesktopIcons.Apply(_applyButton, DesktopIcons.ActivateIcon);
        DesktopIcons.Apply(_exportButton, "svgimages/export/exportfile.svg");

        _gridView.CustomColumnDisplayText += ReconciliationGrid_CustomColumnDisplayText;
        _historyGridView.CustomColumnDisplayText += ReconciliationGrid_CustomColumnDisplayText;
    }

    private void ReconciliationGrid_CustomColumnDisplayText(object? sender, CustomColumnDisplayTextEventArgs e)
    {
        if (e.Value is DateTimeOffset dto)
        {
            e.DisplayText = DateTimeDisplay.Format(dto);
        }
        else if (e.Value is decimal quantity)
        {
            e.DisplayText = QuantityDisplay.Format(quantity);
        }
    }

    private async void InventoryReconciliationView_Load(object? sender, EventArgs e)
    {
        if (DesignModeHelper.IsInDesignMode)
            return;

        try
        {
            await InitializeAsync();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowError("load inventory reconciliation", ex);
        }
    }

    /// <summary>Checks permissions, loads lookups, and refreshes rows/history. Testable without showing the control.</summary>
    internal async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _canView = await _access.CanViewAsync(cancellationToken);
        _canAdjust = _canView && await _access.CanAdjustAsync(cancellationToken);

        _suppressNavigationEvents = true;
        try
        {
            if (_canView)
            {
                await LoadLookupsAsync(cancellationToken);
                var pickerItems = new List<(Guid Id, string Name)> { (Guid.Empty, "All Warehouses") };
                pickerItems.AddRange(_warehouses.Select(w => (w.Id, w.Name)));
                _warehousePicker.LoadItems(pickerItems);
            }
            else
            {
                _warehousePicker.LoadItems([]);
            }
        }
        finally
        {
            _suppressNavigationEvents = false;
        }

        ApplyPermissionState();
        LoadHistoryRows();
        await RefreshRowsAsync(cancellationToken);
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        var warehouses = await _mediator.Send(new ListAllWarehousesQuery(), cancellationToken);
        _warehouseNamesById = warehouses.ToDictionary(w => w.WarehouseId, w => w.Name);
        _warehouses = [.. warehouses
            .OrderBy(w => w.Name, StringComparer.OrdinalIgnoreCase)
            .Select(w => (w.WarehouseId, w.Name))];

        var variants = await _mediator.Send(new ListProductVariantsQuery(), cancellationToken);
        _variantsById = variants.ToDictionary(
            v => v.ProductVariantId,
            v => (v.Sku, string.IsNullOrWhiteSpace(v.ProductName) ? v.Name : v.ProductName));
    }

    private async void WarehousePicker_SelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressNavigationEvents)
            return;

        await RefreshRowsAsync();
    }

    private async void FilterCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressNavigationEvents)
            return;

        await RefreshRowsAsync();
    }

    private void SearchEdit_EditValueChanged(object? sender, EventArgs e) => BindRows();

    private async void RefreshButton_Click(object? sender, EventArgs e)
    {
        await RefreshRowsAsync();
        LoadHistoryRows();
    }

    private void ExportButton_Click(object? sender, EventArgs e) => ExportToExcel();

    private void AdjustmentInput_EditValueChanged(object? sender, EventArgs e) => UpdatePreview();

    private void GridView_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        _pendingConfirmationId = null;
        _pendingConfirmationFingerprint = null;
        UpdatePreview();
    }

    private async void ApplyButton_Click(object? sender, EventArgs e) => await ApplyAsync();

    private void ApplyPermissionState()
    {
        _warehousePicker.Enabled = _canView;
        _searchEdit.Enabled = _canView;
        _filterCombo.Enabled = _canView;
        _refreshButton.Enabled = _canView && !_isBusy;
        _exportButton.Enabled = _canView && !_isBusy;
        _adjustmentPanel.Enabled = _canView;
        _physicalQuantityEdit.Enabled = _canView && _canAdjust && !_isBusy;
        _reasonEdit.Enabled = _canView && _canAdjust && !_isBusy;
        _applyButton.Visible = _canView && _canAdjust;

        if (!_canView || !_canAdjust || _isBusy)
        {
            _applyButton.Enabled = false;
        }
        else
        {
            UpdatePreview();
        }
    }

    /// <summary>Reloads reconciliation rows for the selected warehouse(s), always passing explicit warehouse IDs.</summary>
    internal async Task RefreshRowsAsync(CancellationToken cancellationToken = default)
    {
        if (!_canView)
        {
            _rows = [];
            BindRows();
            return;
        }

        var selectedId = _warehousePicker.SelectedId;
        if (selectedId is null)
        {
            _rows = [];
            BindRows();
            return;
        }

        IReadOnlyCollection<Guid> warehouseIds;
        if (selectedId.Value == Guid.Empty)
        {
            warehouseIds = [.. _warehouses.Select(w => w.Id)];
            if (warehouseIds.Count == 0)
            {
                _rows = [];
                BindRows();
                return;
            }
        }
        else
        {
            warehouseIds = [selectedId.Value];
        }

        var filter = InventoryReconciliationFilters.Parse(_filterCombo.EditValue as string ?? _filterCombo.SelectedItem as string);

        await ExecuteBusyAsync(async () =>
        {
            var snapshots = await _gate.RunAsync(
                () => _workflow.GetReconciliationsAsync(warehouseIds, null, filter, cancellationToken),
                cancellationToken);

            _rows =
            [
                .. snapshots.Select(snapshot =>
                {
                    var (sku, productName) = _variantsById.TryGetValue(snapshot.ProductVariantId.Value, out var variant)
                        ? variant
                        : (string.Empty, string.Empty);
                    var warehouseName = _warehouseNamesById.GetValueOrDefault(
                        snapshot.WarehouseId.Value,
                        snapshot.WarehouseId.Value.ToString("N"));
                    return InventoryReconciliationRow.Create(snapshot, warehouseName, sku, productName);
                }),
            ];

            BindRows();
        });
    }

    private void BindRows()
    {
        var visible = MasterDataFilter.Apply(
            _rows,
            _searchEdit.Text,
            row => $"{row.Sku} {row.ProductName} {row.WarehouseName}");

        _gridControl.DataSource = visible.ToList();
        _statusLabel.Text = _canView
            ? $"{visible.Count} of {_rows.Count} reconciliation row(s)"
            : "Inventory reconciliation access denied.";
        UpdatePreview();
    }

    /// <summary>Loads the before/after audit history into the history grid.</summary>
    internal void LoadHistoryRows()
    {
        if (!_canView)
        {
            _historyGridControl.DataSource = Array.Empty<InventoryReconciliationHistoryRow>();
            return;
        }

        var rows = _historyStore.GetAll()
            .OrderByDescending(audit => audit.ExecutedAtUtc)
            .Select(audit =>
            {
                var warehouseName = _warehouseNamesById.GetValueOrDefault(
                    audit.WarehouseId.Value,
                    audit.WarehouseId.Value.ToString("N"));
                var (sku, productName) = _variantsById.TryGetValue(audit.ProductVariantId.Value, out var variant)
                    ? variant
                    : (string.Empty, string.Empty);
                return InventoryReconciliationHistoryRow.Create(audit, warehouseName, sku, productName);
            })
            .ToList();

        _historyGridControl.DataSource = rows;
    }

    private InventoryReconciliationRow? GetFocusedRow() => _gridView.GetFocusedRow() as InventoryReconciliationRow;

    private decimal? ReadPhysicalQuantity()
    {
        var editValue = _physicalQuantityEdit.EditValue;
        if (editValue is null or DBNull)
            return null;

        if (editValue is decimal value)
            return value;

        return decimal.TryParse(
            Convert.ToString(editValue, CultureInfo.CurrentCulture),
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out var parsed)
            ? parsed
            : null;
    }

    private ReconciliationPreview? ComputePreview(InventoryReconciliationRow row) =>
        ReconciliationPreviewCalculator.Compute(row.Source, ReadPhysicalQuantity(), _reasonEdit.Text);

    private void UpdatePreview()
    {
        var row = GetFocusedRow();
        if (!_canView || row is null)
        {
            _selectedItemLabel.Text = _canView
                ? "Select a reconciliation row to review and adjust."
                : "Inventory reconciliation access denied.";
            _previewLabel.Text = string.Empty;
            _applyButton.Enabled = false;
            return;
        }

        var preview = ComputePreview(row)!;
        var legacySuffix = row.Source.HasLegacyAmbiguity
            ? $" | Legacy unqualified adjustments: {row.LegacyUnqualifiedAdjustmentCount}"
            : string.Empty;

        _selectedItemLabel.Text =
            $"{row.WarehouseName} | {row.Sku} - {row.ProductName} | Stored on-hand: {QuantityDisplay.Format(row.QuantityOnHand)} | Ledger sum: {QuantityDisplay.Format(row.RawLedgerSum)} | Variance: {QuantityDisplay.Format(row.Variance)}{legacySuffix}";

        _previewLabel.Text = preview.IsValid
            ? preview.Describe() + (preview.PhysicalDiffersFromStoredOnHand
                ? $" | Warning: physical differs from stored on-hand; ledger-only adjustment leaves stored variance of {QuantityDisplay.Format(preview.ProjectedVariance)}."
                : string.Empty)
            : preview.ValidationError;

        _applyButton.Enabled = _canView && _canAdjust && !_isBusy && preview.IsValid;
    }

    private Guid ResolveConfirmationId(ReconciliationPreview preview)
    {
        var fingerprint = string.Join(
            '|',
            preview.WarehouseId.ToString("N"),
            preview.ProductVariantId.ToString("N"),
            preview.SystemLedgerQuantity.ToString("0.############################", CultureInfo.InvariantCulture),
            preview.PhysicalQuantity.ToString("0.############################", CultureInfo.InvariantCulture),
            preview.Reason);

        if (_pendingConfirmationId is null
            || !string.Equals(_pendingConfirmationFingerprint, fingerprint, StringComparison.Ordinal))
        {
            _pendingConfirmationId = ReconciliationIdempotency.NewConfirmationId();
            _pendingConfirmationFingerprint = fingerprint;
        }

        return _pendingConfirmationId.Value;
    }

    private async Task ApplyAsync()
    {
        if (!_canView || !_canAdjust || _isBusy)
            return;

        var row = GetFocusedRow();
        if (row is null)
            return;

        var preview = ComputePreview(row);
        if (preview is null || !preview.IsValid)
        {
            XtraMessageBox.Show(
                this,
                preview?.ValidationError ?? "Select a reconciliation row.",
                "Validation Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var confirmationId = ResolveConfirmationId(preview);
        var reconciliationKey = preview.CreateIdempotencyKey(confirmationId);
        var amount = QuantityDisplay.Format(Math.Abs(preview.ProposedDelta));
        var direction = preview.IsIncrease ? $"increase the ledger by +{amount}" : $"decrease the ledger by -{amount}";
        var legacyWarning = row.Source.HasLegacyAmbiguity
            ? $"\n\nWarning: this item has {row.LegacyUnqualifiedAdjustmentCount} legacy unqualified adjustment(s). Review them before relying on the ledger balance."
            : string.Empty;
        var storedWarning = preview.PhysicalDiffersFromStoredOnHand
            ? $"\n\nWarning: physical quantity ({QuantityDisplay.Format(preview.PhysicalQuantity)}) differs from stored on-hand ({QuantityDisplay.Format(row.QuantityOnHand)}). This workflow adjusts the ledger only and leaves stored variance of {QuantityDisplay.Format(preview.ProjectedVariance)}."
            : string.Empty;

        var confirmMessage =
            "Apply owner-confirmed reconciliation adjustment?\n\n" +
            $"Warehouse: {row.WarehouseName}\n" +
            $"Product: {row.Sku} - {row.ProductName}\n" +
            $"System ledger: {QuantityDisplay.Format(row.RawLedgerSum)}\n" +
            $"Physical count: {QuantityDisplay.Format(preview.PhysicalQuantity)}\n" +
            $"Proposed adjustment: {direction}\n" +
            $"Projected ledger: {QuantityDisplay.Format(preview.ProjectedLedgerSum)}\n" +
            $"Projected variance: {QuantityDisplay.Format(preview.ProjectedVariance)}\n" +
            $"Reason: {preview.Reason}\n" +
            $"Idempotency key: {reconciliationKey}" +
            legacyWarning +
            storedWarning;

        var confirm = XtraMessageBox.Show(
            this,
            confirmMessage,
            "Confirm Inventory Reconciliation Adjustment",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);
        if (confirm != DialogResult.Yes)
            return;

        ReconciliationAuditRecordDto? audit = null;
        await ExecuteBusyAsync(async () =>
        {
            audit = await _gate.RunAsync(
                () => _workflow.ApplyOwnerConfirmedAdjustmentAsync(
                    row.Source.WarehouseId.Value,
                    row.Source.ProductVariantId.Value,
                    preview.ProposedDelta,
                    reconciliationKey,
                    preview.Reason),
                CancellationToken.None);
        });

        if (audit is null)
            return;

        _historyStore.Add(audit);
        _pendingConfirmationId = null;
        _pendingConfirmationFingerprint = null;
        _physicalQuantityEdit.EditValue = null;
        _reasonEdit.EditValue = null;

        LoadHistoryRows();
        await RefreshRowsAsync();

        var resultText = audit.AdjustmentResult.DuplicatePrevented
            ? "No new adjustment was recorded (duplicate confirmation prevented by the idempotency key)."
            : "Reconciliation adjustment applied.";
        XtraMessageBox.Show(
            this,
            $"{resultText}\n\nBefore ledger: {QuantityDisplay.Format(audit.Before.RawLedgerSum)} (variance {QuantityDisplay.Format(audit.Before.Variance)})\nAfter ledger: {QuantityDisplay.Format(audit.After.RawLedgerSum)} (variance {QuantityDisplay.Format(audit.After.Variance)})",
            "Inventory Reconciliation",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private async Task ExecuteBusyAsync(Func<Task> action)
    {
        if (_isBusy)
            return;

        _isBusy = true;
        ApplyPermissionState();
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowError("execute inventory reconciliation operation", ex);
        }
        finally
        {
            _isBusy = false;
            ApplyPermissionState();
        }
    }

    /// <summary>Exports the reconciliation grid to Excel (.xlsx) using DevExpress's built-in exporter.</summary>
    internal void ExportToExcel()
    {
        if (!_canView || _isBusy)
            return;

        using var dialog = new SaveFileDialog
        {
            Filter = "Excel files (*.xlsx)|*.xlsx",
            FileName = $"InventoryReconciliation_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _gridControl.ExportToXlsx(dialog.FileName, new DevExpress.XtraPrinting.XlsxExportOptionsEx
            {
                ExportType = DevExpress.Export.ExportType.WYSIWYG,
                TextExportMode = DevExpress.XtraPrinting.TextExportMode.Text
            });
            XtraMessageBox.Show(
                this,
                "Inventory reconciliation exported to Excel successfully.",
                "Export Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowError("export inventory reconciliation to Excel", ex);
        }
    }

    private void ShowError(string action, Exception ex)
    {
        if (IsDisposed || Disposing)
            return;

        XtraMessageBox.Show(
            this,
            $"Unable to {action}.\n\nReason:\n{ex.Message}",
            "Inventory Reconciliation",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
