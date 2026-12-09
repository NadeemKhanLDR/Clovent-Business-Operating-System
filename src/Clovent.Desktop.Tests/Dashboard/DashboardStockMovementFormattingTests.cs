using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Forms.Dashboard;
using Clovent.Inventory.Application.Transactions.Dtos;
using Xunit;

namespace Clovent.Desktop.Tests.Dashboard;

public sealed class DashboardStockMovementFormattingTests
{
    [Theory]
    [InlineData(2, "Issue 5.00")]
    [InlineData(3, "Issue 5.000")]
    public void UsesConfiguredQuantityDecimals(int precision, string expected)
    {
        var movement = new InventoryTransactionDto(Guid.Empty, Guid.Empty, Guid.Empty,
            "Issue", 5.0000m, null, null, null, DateTimeOffset.UnixEpoch);
        int originalPrecision = QuantityDisplay.Precision;
        try
        {
            QuantityDisplay.Configure(precision);
            Assert.EndsWith(expected, DashboardView.FormatStockMovement(movement));
        }
        finally
        {
            QuantityDisplay.Configure(originalPrecision);
        }
    }
}
