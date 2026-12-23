using Clovent.Desktop.Startup;
using Xunit;

namespace Clovent.Desktop.Tests.Startup;

public class PosErrorTextTests
{
    [Theory]
    [InlineData("This item has a kitchen ticket. Use Void Line.")]
    [InlineData("This order has a payment. Use the payment correction workflow.")]
    public void ShowsRuleButHidesTechnicalDetails(string rule)
    {
        Assert.Equal(rule, FriendlyErrorText.Summarize(new InvalidOperationException(rule)));
        Assert.DoesNotContain("server", FriendlyErrorText.Summarize(new InvalidOperationException(rule + " server")));
    }
}
