using System.Text.Json;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Restaurant.Orders;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public class InvoiceLookupTests
{
    [Fact]
    public void OnlyMatchingSavedSaleIsDisplayed()
    {
        var id = Guid.NewGuid();
        var line = new ReceiptSnapshotItem(Guid.NewGuid(), "C1", "Cola", 1, 10, 10, null);
        var sale = new ReceiptSnapshot(id, "ORD-1", 1, "TakeAway", DateTimeOffset.UtcNow,
            [line], 10, 0, 0, 0, 10, 0, [new(10, "Cash")], null, null, null);
        var json = JsonSerializer.Serialize(sale);
        Assert.Equal("Cola", OrderHistoryView.ReadInvoice(json, id, "ORD-1", 10)!.Items.Single().Name);
        Assert.Null(OrderHistoryView.ReadInvoice(json, Guid.NewGuid(), "ORD-1", 10));
        Assert.Null(OrderHistoryView.ReadInvoice(json, id, "ORD-2", 10));
        Assert.Null(OrderHistoryView.ReadInvoice(json, id, "ORD-1", 11));
        Assert.Null(OrderHistoryView.ReadInvoice("{", id, "ORD-1", 10));
        Assert.Null(OrderHistoryView.ReadInvoice(JsonSerializer.Serialize(sale with
            { Items = [line with { Name = "", Sku = "" }] }), id, "ORD-1", 10));
    }
}
