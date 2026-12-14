namespace Clovent.Restaurant.Application.Shifts.Services;

/// <summary>Authorizes drawer actions against the authenticated operator, never a supplied display name.</summary>
public interface IDrawerAccess
{
    /// <summary>Identifier of the signed-in drawer operator.</summary>
    Guid OperatorId { get; }
    /// <summary>Requires authorization for the requested drawer action.</summary>
    Task DemandAsync(string action, CancellationToken token);
}
