using System;
using System.Globalization;

namespace Clovent.Desktop.Forms.Base;

/// <summary>
/// Canonical implementation of <see cref="IBusinessDateTimeService"/>.
/// Translates UTC timestamps to the configured business timezone and produces
/// culture-invariant date/time strings matching the configured Business Settings pattern.
/// </summary>
public sealed class BusinessDateTimeService : IBusinessDateTimeService
{
    private TimeZoneInfo _businessTimeZone = TimeZoneInfo.Utc;
    private string _dateFormatPattern = "dd/MM/yyyy";
    private string _timeFormatPattern = "HH:mm";
    private string _dateTimeFormat = "dd/MM/yyyy HH:mm";

    /// <summary>Process-wide default instance.</summary>
    public static BusinessDateTimeService Instance { get; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessDateTimeService"/> class.
    /// </summary>
    public BusinessDateTimeService(TimeZoneInfo? timeZone = null, string? dateTimeFormat = null)
    {
        _businessTimeZone = timeZone ?? TimeZoneInfo.Utc;
        if (!string.IsNullOrWhiteSpace(dateTimeFormat))
        {
            ApplyFormat(dateTimeFormat.Trim(), null);
        }
    }

    /// <inheritdoc/>
    public DateTime UtcNow => DateTime.UtcNow;

    /// <inheritdoc/>
    public DateTimeOffset UtcNowOffset => DateTimeOffset.UtcNow;

    /// <inheritdoc/>
    public TimeZoneInfo BusinessTimeZone => _businessTimeZone;

    /// <inheritdoc/>
    public string DateTimeFormat => _dateTimeFormat;

    /// <inheritdoc/>
    public string DateFormatPattern => _dateFormatPattern;

    /// <inheritdoc/>
    public string TimeFormatPattern => _timeFormatPattern;

    /// <inheritdoc/>
    public void Configure(TimeZoneInfo timeZone, string dateFormat, string? timeFormat = null)
    {
        _businessTimeZone = timeZone ?? TimeZoneInfo.Utc;
        ApplyFormat(dateFormat, timeFormat);
    }

    private void ApplyFormat(string dateFormat, string? timeFormat)
    {
        if (string.IsNullOrWhiteSpace(dateFormat))
        {
            dateFormat = "dd/MM/yyyy";
        }

        var trimmedDate = dateFormat.Trim();

        // Legacy rows contain only a date. New rows carry the clock in the same
        // .NET pattern so other workstations can load it without a migration.
        var clock = ExtractTimeFormatPattern(trimmedDate) ?? timeFormat?.Trim();
        _timeFormatPattern = clock switch
        {
            null or "" => "HH:mm",
            "HH:mm" or "HH:mm:ss" or "hh:mm tt" or "hh:mm:ss tt" => clock,
            _ when clock.StartsWith("24", StringComparison.Ordinal) => "HH:mm",
            _ => "hh:mm tt"
        };

        _dateFormatPattern = ExtractDateFormatPattern(trimmedDate);
        _dateTimeFormat = $"{_dateFormatPattern} {_timeFormatPattern}";
    }

    /// <inheritdoc/>
    public DateTime ConvertUtcToBusinessTime(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
        {
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeFromUtc(utc, _businessTimeZone);
    }

    /// <inheritdoc/>
    public DateTimeOffset ConvertUtcToBusinessTime(DateTimeOffset utc)
    {
        return TimeZoneInfo.ConvertTime(utc, _businessTimeZone);
    }

    /// <inheritdoc/>
    public DateOnly Today => GetCurrentBusinessDate();

    /// <inheritdoc/>
    public DateOnly GetCurrentBusinessDate()
    {
        var localTime = ConvertUtcToBusinessTime(DateTimeOffset.UtcNow);
        return DateOnly.FromDateTime(localTime.DateTime);
    }

    /// <inheritdoc/>
    public string FormatDate(DateOnly value)
    {
        return value.ToString(_dateFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <summary>Formats the date portion of a DateTimeOffset in the configured business timezone.</summary>
    public string FormatDate(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var localTime = ConvertUtcToBusinessTime(utc.Value);
        return localTime.ToString(_dateFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatDateTime(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var localTime = ConvertUtcToBusinessTime(utc.Value);
        return localTime.ToString(_dateTimeFormat, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatDateTime(DateTime? utc)
    {
        if (utc == null) return "-";
        var localTime = ConvertUtcToBusinessTime(utc.Value);
        return localTime.ToString(_dateTimeFormat, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatTime(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var localTime = ConvertUtcToBusinessTime(utc.Value);
        return localTime.ToString(_timeFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <summary>Formats the time portion of a DateTime in the configured business timezone.</summary>
    public string FormatTime(DateTime? utc)
    {
        if (utc == null) return "-";
        var localTime = ConvertUtcToBusinessTime(utc.Value);
        return localTime.ToString(_timeFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public TimeZoneInfo GetBusinessTimeZone() => _businessTimeZone;

    private static readonly string[] ClockPatterns = ["hh:mm:ss tt", "hh:mm tt", "HH:mm:ss", "HH:mm"];

    internal static string? ExtractTimeFormatPattern(string pattern) =>
        ClockPatterns.FirstOrDefault(clock => pattern.TrimEnd().EndsWith(" " + clock, StringComparison.Ordinal));

    internal static string ExtractDateFormatPattern(string fullFormat)
    {
        if (string.IsNullOrWhiteSpace(fullFormat)) return "dd/MM/yyyy";
        var trimmed = fullFormat.Trim();
        var clock = ExtractTimeFormatPattern(trimmed);
        return clock == null ? trimmed : trimmed[..^clock.Length].TrimEnd();
    }

    internal static string CompanyPattern(string date, string time)
    {
        var pattern = ExtractDateFormatPattern(date);
        if (string.IsNullOrWhiteSpace(date) || !pattern.Contains('y') || !pattern.Contains('M') ||
            !pattern.Contains('d') || pattern.IndexOfAny(['h','H','s','m','t']) >= 0)
            throw new FormatException("Select a date pattern containing year, month and day.");
        _ = DateOnly.FromDateTime(DateTime.UtcNow).ToString(pattern, CultureInfo.InvariantCulture);
        var combined = pattern + (time.StartsWith("24", StringComparison.Ordinal) || time == "HH:mm" ? " HH:mm" : " hh:mm tt");
        if (combined.Length > 20) throw new FormatException("The combined date and time format exceeds 20 characters.");
        return combined;
    }
}
