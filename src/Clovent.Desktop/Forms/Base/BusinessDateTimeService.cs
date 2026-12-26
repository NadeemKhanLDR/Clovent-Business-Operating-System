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
    // Matches Clovent.MasterData.Settings.BusinessSettings.MaxDateFormatLength (20) and DB schema.
    // Coordinated update across BusinessSettings, MasterData EF migration, and BusinessSettingsManagementView
    // is required before raising this to accommodate longer patterns such as "dd-MMMM-yyyy hh:mm tt" (21 chars).
    internal const int MaxCompanyPatternLength = 20;

    private sealed record DateTimeConfiguration(
        TimeZoneInfo TimeZone,
        string DateFormatPattern,
        string TimeFormatPattern,
        string DateTimeFormat);

    private static readonly DateTimeConfiguration DefaultConfiguration = new(
        TimeZoneInfo.Utc,
        "dd/MM/yyyy",
        "HH:mm",
        "dd/MM/yyyy HH:mm");

    private volatile DateTimeConfiguration _config = DefaultConfiguration;

    /// <summary>Process-wide default instance.</summary>
    public static BusinessDateTimeService Instance { get; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BusinessDateTimeService"/> class.
    /// </summary>
    public BusinessDateTimeService(TimeZoneInfo? timeZone = null, string? dateTimeFormat = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Utc;
        _config = !string.IsNullOrWhiteSpace(dateTimeFormat)
            ? BuildConfiguration(tz, dateTimeFormat.Trim(), null, DefaultConfiguration)
            : DefaultConfiguration with { TimeZone = tz };
    }

    /// <inheritdoc/>
    public DateTime UtcNow => DateTime.UtcNow;

    /// <inheritdoc/>
    public DateTimeOffset UtcNowOffset => DateTimeOffset.UtcNow;

    /// <inheritdoc/>
    public TimeZoneInfo BusinessTimeZone => _config.TimeZone;

    /// <inheritdoc/>
    public string DateTimeFormat => _config.DateTimeFormat;

    /// <inheritdoc/>
    public string DateFormatPattern => _config.DateFormatPattern;

    /// <inheritdoc/>
    public string TimeFormatPattern => _config.TimeFormatPattern;

    /// <inheritdoc/>
    public void Configure(TimeZoneInfo timeZone, string dateFormat, string? timeFormat = null)
    {
        var current = _config;
        _config = BuildConfiguration(timeZone ?? TimeZoneInfo.Utc, dateFormat, timeFormat, current);
    }

    private static DateTimeConfiguration BuildConfiguration(
        TimeZoneInfo timeZone,
        string dateFormat,
        string? timeFormat,
        DateTimeConfiguration previous)
    {
        if (string.IsNullOrWhiteSpace(dateFormat))
        {
            dateFormat = "dd/MM/yyyy";
        }

        var trimmedDate = dateFormat.Trim();

        // Legacy rows contain only a date. New rows carry the clock in the same
        // .NET pattern so other workstations can load it without a migration.
        var clock = ExtractTimeFormatPattern(trimmedDate) ?? timeFormat?.Trim();
        var timePattern = clock switch
        {
            null or "" => "HH:mm",
            "HH:mm" or "HH:mm:ss" or "hh:mm tt" or "hh:mm:ss tt" => clock,
            _ when clock.StartsWith("24", StringComparison.Ordinal) => "HH:mm",
            _ => "hh:mm tt"
        };

        var datePattern = ExtractDateFormatPattern(trimmedDate);
        var combined = $"{datePattern} {timePattern}";

        if (ReferenceEquals(timeZone, previous.TimeZone) &&
            string.Equals(datePattern, previous.DateFormatPattern, StringComparison.Ordinal) &&
            string.Equals(timePattern, previous.TimeFormatPattern, StringComparison.Ordinal))
        {
            return previous;
        }

        return new DateTimeConfiguration(timeZone, datePattern, timePattern, combined);
    }

    /// <inheritdoc/>
    public DateTime ConvertUtcToBusinessTime(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
        {
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeFromUtc(utc, _config.TimeZone);
    }

    /// <inheritdoc/>
    public DateTimeOffset ConvertUtcToBusinessTime(DateTimeOffset utc)
    {
        return TimeZoneInfo.ConvertTime(utc, _config.TimeZone);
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
        var config = _config;
        return value.ToString(config.DateFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <summary>Formats the date portion of a DateTimeOffset in the configured business timezone.</summary>
    public string FormatDate(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var config = _config;
        var localTime = TimeZoneInfo.ConvertTime(utc.Value, config.TimeZone);
        return localTime.ToString(config.DateFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatDateTime(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var config = _config;
        var localTime = TimeZoneInfo.ConvertTime(utc.Value, config.TimeZone);
        return localTime.ToString(config.DateTimeFormat, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatDateTime(DateTime? utc)
    {
        if (utc == null) return "-";
        var config = _config;
        var input = utc.Value.Kind == DateTimeKind.Utc ? utc.Value : DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc);
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(input, config.TimeZone);
        return localTime.ToString(config.DateTimeFormat, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public string FormatTime(DateTimeOffset? utc)
    {
        if (utc == null) return "-";
        var config = _config;
        var localTime = TimeZoneInfo.ConvertTime(utc.Value, config.TimeZone);
        return localTime.ToString(config.TimeFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <summary>Formats the time portion of a DateTime in the configured business timezone.</summary>
    public string FormatTime(DateTime? utc)
    {
        if (utc == null) return "-";
        var config = _config;
        var input = utc.Value.Kind == DateTimeKind.Utc ? utc.Value : DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc);
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(input, config.TimeZone);
        return localTime.ToString(config.TimeFormatPattern, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public TimeZoneInfo GetBusinessTimeZone() => _config.TimeZone;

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
        if (combined.Length > MaxCompanyPatternLength)
            throw new FormatException($"The combined date and time format exceeds {MaxCompanyPatternLength} characters.");
        return combined;
    }
}
