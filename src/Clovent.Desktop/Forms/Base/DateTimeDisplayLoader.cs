using System;
using System.Linq;
using System.Threading.Tasks;
using Clovent.Identity.Application.Organizations.Queries;
using Clovent.MasterData.Application.Settings.Queries;
using Clovent.MasterData.Application.TimeZones.Queries;
using Clovent.Restaurant.Application.Shifts.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Clovent.Desktop.Forms.Base;

/// <summary>
/// Configures DateTimeDisplay from the organization's business settings.
/// </summary>
public static class DateTimeDisplayLoader
{
    /// <summary>Loads active timezone and date/time format configurations.</summary>
    public static async Task ConfigureAsync(ISender mediator, IServiceProvider? serviceProvider = null)
    {
        var local = CompanyDisplaySettingsStore.Load();
        try
        {
            var organizationId = serviceProvider?.GetService<Clovent.Platform.Execution.IExecutionContextAccessor>()
                ?.Current?.OrganizationId;
            if (organizationId == null || organizationId == Guid.Empty)
            {
                var organizations = await mediator.Send(new ListOrganizationsQuery()).ConfigureAwait(false);
                if (organizations.Count != 1) return;
                organizationId = organizations.Single().OrganizationId;
            }
            var settings = await mediator.Send(new GetBusinessSettingsByOrganizationQuery(organizationId.Value)).ConfigureAwait(false);
            var zone = await mediator.Send(new GetTimeZoneEntryByIdQuery(settings.DefaultTimeZoneId)).ConfigureAwait(false);
            ApplyConfiguration(ResolveZone(zone.IanaId), settings.DateFormat, local.TimeFormat, local.QuantityPrecision, serviceProvider);
        }
        catch (Exception ex)
        {
            // A failed refresh must not silently reset an already configured clock to UTC.
            System.Diagnostics.Trace.TraceWarning("Business clock configuration unavailable: {0}", ex.GetType().Name);
        }
    }

    internal static TimeZoneInfo ResolveZone(string id)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)) return zone;
        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId))
            return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
        throw new TimeZoneNotFoundException(id);
    }

    private static void ApplyConfiguration(TimeZoneInfo timeZone, string dateFormat, string? timeFormat, int quantityPrecision, IServiceProvider? serviceProvider)
    {
        QuantityDisplay.Configure(quantityPrecision);
        DateTimeDisplay.Configure(timeZone, dateFormat, timeFormat);

        if (serviceProvider?.GetService<IBusinessDateProvider>() is BusinessDateProvider provider)
            provider.SetBusinessTimeZone(timeZone);
        serviceProvider?.GetService<IBusinessDateTimeService>()?.Configure(timeZone, dateFormat, timeFormat);
    }
}
