#if DEBUG
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Restaurant.Application.Orders;
using Clovent.Restaurant.Continuity;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public sealed class EmergencyQaReceiptTests
{
    [Fact]
    public void EmergencyReceipt_UsesReplayCodesForMixedRatesWithoutChangingMoney()
    {
        var totals = new OrderTotals(23.75m, 0.51m, 2.38m, 1.19m, 23.07m, 0m, 23.07m,
            TaxSummary: [
                new("PRA", "PK-PRA-16", 0m, "Exempt", false, 18m, 0m),
                new("PRA", "PK-PRA-16", 15m, "Taxable", false, 3.37m, 0.51m)
            ]);
        var transaction = new EmergencyTransaction
        {
            OrderSnapshot = new EmergencyOrderSnapshot("TakeAway", null, null, [
                new(Guid.NewGuid(), "N", "Naan", 1m, 20m, 18m, null, DiscountAmount: 2m),
                new(Guid.NewGuid(), "C", "Cola", 3m, 1.25m, 3.88m, null, 15m, 0.51m, DiscountAmount: 0.38m)
            ], totals.Subtotal, totals.TaxTotal, totals.DiscountTotal, totals.ServiceChargeTotal, totals.GrandTotal, null, null),
            AmountTendered = 50m,
            ChangeGiven = 26.93m
        };

        var receipt = RestaurantPosForm.FormatEmergencyQaReceipt(transaction, totals);
        Assert.DoesNotContain("PK-PRA-16", receipt);
        Assert.Contains($"PK-EXEMPT (0%): Base {CurrencyDisplay.FormatPlain(18m)} / Tax {CurrencyDisplay.FormatPlain(0m)}", receipt);
        Assert.Contains($"PK-TAX-15 (15%): Base {CurrencyDisplay.FormatPlain(3.37m)} / Tax {CurrencyDisplay.FormatPlain(0.51m)}", receipt);
        Assert.Contains($"GRAND TOTAL: {CurrencyDisplay.FormatPlain(23.07m)}", receipt);
        Assert.Contains($"Change Due: {CurrencyDisplay.FormatPlain(26.93m)}", receipt);
    }
}
#endif
