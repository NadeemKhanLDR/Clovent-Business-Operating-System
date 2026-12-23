using Clovent.Desktop.Restaurant.Orders;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.Orders;

public class CustomerCodeLookupTests
{
    [Theory]
    [InlineData(" c004 ", true)]
    [InlineData("tender", true)]
    [InlineData("1022", true)]
    [InlineData("C003", false)]
    [InlineData("", true)]
    public void PopupFiltersByCodeNameOrPhone(string input, bool expected) =>
        Assert.Equal(expected, RestaurantPosForm.CustomerMatches("C004", "QA Tender", "00000001022", input));

    [Theory]
    [InlineData("Customer Advance", true)]
    [InlineData("ADVANCE", true)]
    [InlineData("Credit Card", false)]
    [InlineData("On Account", false)]
    public void AdvanceTenderMatchesPaymentHandler(string method, bool expected) =>
        Assert.Equal(expected, RestaurantPosForm.IsAdvanceTender(method));

    [Theory]
    [InlineData("C003", " c003 ", true)]
    [InlineData("C003", "C00", false)]
    [InlineData("C003", null, false)]
    [InlineData(null, null, false)]
    [InlineData("", " ", false)]
    public void MatchRequiresAnExactNonemptyCode(string? code, string? input, bool expected)
        => Assert.Equal(expected, RestaurantPosForm.MatchesCustomerCode(code, input));
}
