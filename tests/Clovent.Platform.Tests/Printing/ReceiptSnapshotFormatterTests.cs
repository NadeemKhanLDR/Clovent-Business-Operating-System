using Clovent.Platform.Printing;
using Xunit;

namespace Clovent.Platform.Tests.Printing;

public class ReceiptSnapshotFormatterTests
{
    [Theory]
    [InlineData(50, false)]
    [InlineData(30, true)]
    public void DeliveryFeeIsSeparatedFromInclusiveServiceTotal(int fee, bool hasService)
    {
        var data = CreateSampleData() with { OrderType = "Delivery", DeliveryFee = fee };
        var text = ReceiptSnapshotFormatter.Format(data, new ReceiptRenderOptions()).FormattedText;
        Assert.Contains("Delivery Fee:", text);
        Assert.Contains(fee.ToString("N2"), text.Split("Delivery Fee:")[1].Split('\n')[0]);
        Assert.Equal(hasService, text.Contains("Service Charge:"));
        if (hasService) Assert.Contains(20m.ToString("N2"), text.Split("Service Charge:")[1].Split('\n')[0]);
    }

    private PrintableReceiptData CreateSampleData(string? notes = null, string? itemName = null)
    {
        return new PrintableReceiptData(
            OrderId: Guid.NewGuid(),
            OrderNumber: "ORD-2026-0001",
            DailySalesNumber: 42,
            OrderType: "DineIn",
            CompletedAtUtc: new DateTimeOffset(2026, 10, 8, 14, 30, 0, TimeSpan.Zero),
            Items:
            [
                new PrintableReceiptItem(itemName ?? "Chicken Biryani Special", "SKU-001", 2.0m, 650.00m, 1300.00m, notes),
                new PrintableReceiptItem("Mineral Water 500ml", "SKU-002", 2.0m, 80.00m, 160.00m)
            ],
            Subtotal: 1460.00m,
            TaxTotal: 233.60m,
            DiscountTotal: 100.00m,
            ServiceChargeTotal: 50.00m,
            GrandTotal: 1643.60m,
            Balance: 0.00m,
            Payments:
            [
                new PrintableReceiptPayment("Cash", 1643.60m)
            ],
            CashierName: "Ahmad Raza",
            TerminalName: "POS-01",
            BranchName: "Gulberg Main",
            OrganizationName: "Clovent Hospitality Ltd",
            TaxRegistrationNumber: "STRN-1234567-8");
    }

    [Fact]
    public void Format_80mmWidth_ProducesTabularLayoutAndPreservesExactTotals()
    {
        // Arrange
        var data = CreateSampleData();
        var options = new ReceiptRenderOptions(PaperWidth.Width80mm, CharactersPerLine: 42);

        // Act
        var result = ReceiptSnapshotFormatter.Format(data, options);

        // Assert
        Assert.NotNull(result.FormattedText);
        Assert.Contains("ORD-2026-0001", result.FormattedText);
        Assert.Contains("Chicken Biryani Special", result.FormattedText);
        Assert.Contains("Subtotal:", result.FormattedText);
        Assert.Contains("1,460.00", result.FormattedText);
        Assert.Contains("Tax:", result.FormattedText);
        Assert.Contains("233.60", result.FormattedText);
        Assert.Contains("Discount:", result.FormattedText);
        Assert.Contains("-100.00", result.FormattedText);
        Assert.Contains("Grand Total:", result.FormattedText);
        Assert.Contains("1,643.60", result.FormattedText);
        Assert.Contains("Cashier:", result.FormattedText);
        Assert.Contains("Ahmad Raza", result.FormattedText);
        Assert.False(result.ContainsComplexScript);
    }

    [Fact]
    public void Format_58mmNarrowWidth_WrapsLongLinesWithoutError()
    {
        // Arrange
        var data = CreateSampleData(itemName: "Very Long Specialty Dish Name Exceeding Narrow Roll Width");
        var options = new ReceiptRenderOptions(PaperWidth.Width58mm, CharactersPerLine: 32);

        // Act
        var result = ReceiptSnapshotFormatter.Format(data, options);

        // Assert
        Assert.NotNull(result.FormattedText);
        Assert.Contains("ORD-2026-0001", result.FormattedText);
        Assert.Contains("Grand Total:", result.FormattedText);
        Assert.Contains("1,643.60", result.FormattedText);
    }

    [Fact]
    public void Format_ReprintRequest_IncludesReprintAuditBanner()
    {
        // Arrange
        var data = CreateSampleData();
        var options = new ReceiptRenderOptions(
            PaperWidth.Width80mm,
            CharactersPerLine: 42,
            IsReprint: true,
            ReprintCount: 2,
            ReprintReason: "Customer requested receipt copy");

        // Act
        var result = ReceiptSnapshotFormatter.Format(data, options);

        // Assert
        Assert.Contains("*** REPRINT (COPY #2) ***", result.FormattedText);
        Assert.Contains("Reason: Customer requested receipt copy", result.FormattedText);
    }

    [Fact]
    public void Format_UrduScriptDetected_FlagsComplexScriptForRasterFallback()
    {
        // Arrange
        var data = CreateSampleData(itemName: "چکن بریانی اسپیشل");
        var options = new ReceiptRenderOptions(PaperWidth.Width80mm, CharactersPerLine: 42);

        // Act
        var result = ReceiptSnapshotFormatter.Format(data, options);

        // Assert
        Assert.True(result.ContainsComplexScript);
        Assert.Contains("چکن بریانی اسپیشل", result.FormattedText);
    }

    [Fact]
    public void FormatTestPrintSlip_IncludesDiagnosticDetailsAndCharacterRuler()
    {
        // Arrange
        var profile = new PrinterProfile
        {
            ProfileName = "Front Counter 80mm",
            SystemPrinterName = "POS-80",
            Role = PrinterRole.Receipt,
            PaperWidth = PaperWidth.Width80mm,
            CharactersPerLine = 42,
            SupportsCutter = true,
            SupportsCashDrawer = true
        };

        // Act
        var testSlip = ReceiptSnapshotFormatter.FormatTestPrintSlip(profile, "Lead Cashier");

        // Assert
        Assert.Contains("*** PRINTER DIAGNOSTIC TEST SLIP ***", testSlip);
        Assert.Contains("Front Counter 80mm", testSlip);
        Assert.Contains("CHARACTER RULER", testSlip);
        Assert.Contains("URDU SCRIPT TEST:", testSlip);
        Assert.Contains("HARDWARE TEST SUCCESSFUL", testSlip);
    }

    [Fact]
    public void Format_CustomerCopy_IncludesCustomerCopyBanner()
    {
        var data = CreateSampleData();
        var options = new ReceiptRenderOptions(CopyType: ReceiptCopyType.CustomerCopy);

        var result = ReceiptSnapshotFormatter.Format(data, options);

        Assert.Contains("*** CUSTOMER COPY ***", result.FormattedText);
    }

    [Fact]
    public void Format_MerchantCopy_IncludesMerchantCopyBannerAndSignatureLine()
    {
        var data = CreateSampleData();
        var options = new ReceiptRenderOptions(CopyType: ReceiptCopyType.MerchantCopy, IncludeSignatureLine: true);

        var result = ReceiptSnapshotFormatter.Format(data, options);

        Assert.Contains("*** MERCHANT COPY ***", result.FormattedText);
        Assert.Contains("CUSTOMER / CARDHOLDER SIGNATURE", result.FormattedText);
        Assert.Contains("I agree to pay the above total amount", result.FormattedText);
    }

    [Fact]
    public void FormatTestPrintSlip_IncludesCopyPolicies()
    {
        var profile = new PrinterProfile
        {
            ProfileName = "Front Counter 80mm",
            SystemPrinterName = "POS-80",
            Role = PrinterRole.Receipt,
            PrintCustomerCopy = true,
            CustomerCopies = 2,
            PrintMerchantCopy = true,
            MerchantCopies = 1,
            MerchantCopyTrigger = MerchantCopyTrigger.CardAndDigitalOnly,
            MerchantIncludeSignature = true
        };

        var testSlip = ReceiptSnapshotFormatter.FormatTestPrintSlip(profile, "Admin");

        Assert.Contains("Customer Copy:", testSlip);
        Assert.Contains("2 Copy", testSlip);
        Assert.Contains("Merchant Copy:", testSlip);
        Assert.Contains("1 Copy (CardAndDigitalOnly)", testSlip);
        Assert.Contains("Signature Line:", testSlip);
        Assert.Contains("Enabled", testSlip);
    }

    [Fact]
    public void Format_WithTaxBreakdown_RendersIndividualTaxLines()
    {
        var data = CreateSampleData() with
        {
            TaxBreakdown =
            [
                new PrintableReceiptTax("GST 16%", 16m, 200.00m),
                new PrintableReceiptTax("PRA 5%", 5m, 33.60m)
            ]
        };

        var result = ReceiptSnapshotFormatter.Format(data, new ReceiptRenderOptions(PaperWidth.Width80mm, CharactersPerLine: 42));

        Assert.Contains("Tax (GST 16%):", result.FormattedText);
        Assert.Contains("200.00", result.FormattedText);
        Assert.Contains("Tax (PRA 5%):", result.FormattedText);
        Assert.Contains("33.60", result.FormattedText);
        Assert.DoesNotContain("\nTax:", result.FormattedText);
    }

    [Fact]
    public void Format_WithEmptyTaxBreakdown_FallsBackToTaxTotalLine()
    {
        var data = CreateSampleData() with { TaxBreakdown = [] };

        var result = ReceiptSnapshotFormatter.Format(data, new ReceiptRenderOptions(PaperWidth.Width80mm, CharactersPerLine: 42));

        Assert.Contains("Tax:", result.FormattedText);
        Assert.Contains("233.60", result.FormattedText);
    }

    [Theory]
    [InlineData(PaperWidth.Width58mm, 32)]
    [InlineData(PaperWidth.Width80mm, 42)]
    public void Format_LongProductName_PlacesNameOnOwnLineAndPreservesQtyPriceAndTotal(PaperWidth paperWidth, int columns)
    {
        const string longName = "Chargrilled Peri Peri Chicken Platter With Garlic Herb Rice";
        var data = CreateSampleData(itemName: longName);
        var options = new ReceiptRenderOptions(paperWidth, CharactersPerLine: columns);

        var result = ReceiptSnapshotFormatter.Format(data, options);
        var lines = result.FormattedText.Split('\n', StringSplitOptions.TrimEntries);

        var nameIndex = Array.IndexOf(lines, longName);
        Assert.True(nameIndex >= 0, $"Expected full product name '{longName}' on its own line for {paperWidth}.");
        Assert.True(nameIndex + 1 < lines.Length);
        var detailLine = lines[nameIndex + 1];
        Assert.Contains("x2 @ 650.00", detailLine);
        Assert.Contains("1,300.00", detailLine);
    }
}
