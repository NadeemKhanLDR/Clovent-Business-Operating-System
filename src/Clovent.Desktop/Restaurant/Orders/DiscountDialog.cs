using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.MasterData;
using Clovent.Restaurant.Discounts;

namespace Clovent.Desktop.Restaurant.Orders;

/// <summary>
/// Prompt for applying a discount to an order - type, value, quick-reason preset, and details.
/// Control tree lives in <c>DiscountDialog.Designer.cs</c>; this file holds
/// behavior only.
/// </summary>
public sealed partial class DiscountDialog : MasterDataEditFormBase
{
    /// <summary>Preset option requiring a detailed explanation in the details box.</summary>
    public const string OtherPreset = "Other (Enter details below)";

    /// <summary>Builds the dialog.</summary>
    public DiscountDialog() : base("Apply Discount")
    {
        InitializeComponent();
        SetFixedRowHeight(_reasonEdit, 68);
        _typeCombo.SelectedIndexChanged += (s, e) => UpdateValueMask();
        _reasonPresetCombo.SelectedIndexChanged += (s, e) => UpdateReasonPrompt();
        UpdateValueMask();
        UpdateReasonPrompt();
    }

    private void UpdateValueMask()
    {
        if (DiscountType == DiscountType.Percentage)
        {
            _valueEdit.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric;
            _valueEdit.Properties.Mask.EditMask = "n2";
            _valueEdit.Properties.Mask.UseMaskAsDisplayFormat = true;
        }
        else
        {
            _valueEdit.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric;
            _valueEdit.Properties.Mask.EditMask = "F" + CurrencyDisplay.DecimalPlaces;
            _valueEdit.Properties.Mask.UseMaskAsDisplayFormat = true;
        }
    }

    private void UpdateReasonPrompt()
    {
        bool isOther = IsOtherPresetSelected();
        label3.Text = isOther ? "Details: *" : "Details:";
        _reasonEdit.Properties.NullValuePrompt = isOther
            ? "Enter detailed reason (required for Other)..."
            : "Optional additional notes...";
    }

    private bool IsOtherPresetSelected()
    {
        var selected = _reasonPresetCombo.SelectedItem?.ToString();
        return string.IsNullOrWhiteSpace(selected) || string.Equals(selected, OtherPreset, StringComparison.Ordinal);
    }

    /// <summary>The selected discount type.</summary>
    public DiscountType DiscountType => Enum.Parse<DiscountType>((string)_typeCombo.SelectedItem);

    /// <summary>The entered value - a percentage (0-100) or a fixed amount, per <see cref="DiscountType"/>.</summary>
    public decimal Value => _valueEdit.Value;

    /// <summary>The selected quick-reason preset.</summary>
    public string SelectedReasonPreset => _reasonPresetCombo.SelectedItem?.ToString() ?? OtherPreset;

    /// <summary>The resolved audit reason combining the preset and any entered details.</summary>
    public string Reason
    {
        get
        {
            var details = _reasonEdit.Text.Trim();
            if (IsOtherPresetSelected())
            {
                return details;
            }

            return string.IsNullOrWhiteSpace(details)
                ? SelectedReasonPreset
                : $"{SelectedReasonPreset}: {details}";
        }
    }

    /// <inheritdoc/>
    protected override bool PersistWindowPlacement => false;

    /// <inheritdoc/>
    protected override bool ValidateFields(out string error)
    {
        if (Value <= 0)
        {
            error = "Value must be positive.";
            return false;
        }

        if (DiscountType == DiscountType.Percentage && Value > 100)
        {
            error = "A percentage discount cannot exceed 100.";
            return false;
        }

        if (IsOtherPresetSelected() && string.IsNullOrWhiteSpace(_reasonEdit.Text))
        {
            error = "Reason is required when 'Other' is selected.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
