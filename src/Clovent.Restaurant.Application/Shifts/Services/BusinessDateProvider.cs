using System;

namespace Clovent.Restaurant.Application.Shifts.Services;

/// <summary>
/// Default implementation of <see cref="IBusinessDateProvider"/> translating timestamps
/// against the configured restaurant business timezone.
/// </summary>
public sealed class BusinessDateProvider : IBusinessDateProvider
{
    private volatile TimeZoneInfo _businessTimeZone;

    /// <summary>Initializes a new instance using UTC by default or a specified business timezone.</summary>
    public BusinessDateProvider(TimeZoneInfo? timeZone = null)
    {
        _businessTimeZone = timeZone ?? TimeZoneInfo.Utc;
    }

    /// <summary>Updates the business timezone used for business date calculations.</summary>
    public void SetBusinessTimeZone(TimeZoneInfo timeZone)
    {
        _businessTimeZone = timeZone ?? throw new ArgumentNullException(nameof(timeZone));
    }

    /// <inheritdoc/>
    public TimeZoneInfo GetBusinessTimeZone() => _businessTimeZone;

    /// <inheritdoc/>
    public DateOnly GetCurrentBusinessDate() => GetBusinessDateForUtc(DateTimeOffset.UtcNow);

    /// <inheritdoc/>
    public DateOnly GetBusinessDateForUtc(DateTimeOffset utcInstant)
    {
        var localTime = TimeZoneInfo.ConvertTime(utcInstant, _businessTimeZone);
        return DateOnly.FromDateTime(localTime.DateTime);
    }

    /// <inheritdoc/>
    public (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetUtcRangeForBusinessDate(DateOnly businessDate)
    {
        var zone = _businessTimeZone;
        return (StartOfDayUtc(businessDate, zone), StartOfDayUtc(businessDate.AddDays(1), zone).AddTicks(-1));
    }

    /// <summary>First instant of the business date, including zones that skip or repeat midnight.</summary>
    public static DateTimeOffset StartOfDayUtc(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        // A gap at midnight starts the day at the first valid local time.
        while (zone.IsInvalidTime(local))
            local = local.AddMinutes(1);
        // The larger offset maps a repeated midnight to its first occurrence.
        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
