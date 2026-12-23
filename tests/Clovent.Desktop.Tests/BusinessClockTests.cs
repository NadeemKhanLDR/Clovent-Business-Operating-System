using Clovent.Desktop.Forms.Base;
using Clovent.Restaurant.Application.Shifts.Services;
using Xunit;

namespace Clovent.Desktop.Tests;

public class BusinessClockTests
{
    [Fact]
    public void CompanyPatternUsesTwelveHourTimeAndPreservesDateOnly()
    {
        var clock = new BusinessDateTimeService(TimeZoneInfo.FindSystemTimeZoneById("Asia/Karachi"), "dd MMM yyyy hh:mm tt");
        var instant = new DateTimeOffset(2026, 12, 22, 19, 3, 0, TimeSpan.Zero);
        Assert.Equal("23 Dec 2026 12:03 AM", clock.FormatDateTime(instant));
        Assert.Equal("23 Dec 2026 12:03 AM", clock.FormatDateTime(instant.ToOffset(TimeSpan.FromHours(5))));
        Assert.Equal("22 Dec 2026", clock.FormatDate(new DateOnly(2026, 12, 22)));
    }

    [Fact]
    public void RepeatedMidnightStartsWithTheFirstOccurrence()
    {
        var daylight = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 3, 1);
        var standard = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0), 11, 1);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 31), TimeSpan.FromHours(1), daylight, standard);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.Zero, "Test", "Standard", "Summer", [rule]);
        var day = new DateOnly(2026, 11, 1);
        var expected = new DateTimeOffset(2026, 10, 31, 23, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, new DateRange(day, day).GetStartUtc(zone));
        Assert.Equal(expected, new BusinessDateProvider(zone).GetUtcRangeForBusinessDate(day).StartUtc);
        Assert.Equal(expected, new DateRange(day.AddDays(-1), day.AddDays(-1)).GetEndUtcExclusive(zone));
    }

    [Fact]
    public void ReformattingAReportPreservesItsCalendarDate()
    {
        var selected = new DateTime(2026, 12, 21);
        using var editor = new DevExpress.XtraEditors.DateEdit { EditValue = selected };
        BusinessDateFormatter.ApplyDateEditors(editor);
        Assert.Equal(selected, editor.EditValue);
        Assert.Equal(BusinessDateFormatter.EditorPattern, editor.Properties.DisplayFormat.FormatString);
    }

    [Theory]
    [InlineData(3, 8, 23)]
    [InlineData(11, 1, 25)]
    public void BusinessDayIncludesDstTransition(int month, int day, int hours)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var date = new DateOnly(2026, month, day);
        var range = new DateRange(date, date);
        var provider = new BusinessDateProvider(zone);
        var (start, end) = provider.GetUtcRangeForBusinessDate(date);
        Assert.Equal(hours, (end.AddTicks(1) - start).TotalHours);
        Assert.Equal(start, range.GetStartUtc(zone));
        Assert.Equal(end, range.GetEndUtcInclusive(zone));
        Assert.Equal(date.AddDays(1), provider.GetBusinessDateForUtc(end.AddTicks(1)));
    }
}
