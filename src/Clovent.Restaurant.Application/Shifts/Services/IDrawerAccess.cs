namespace Clovent.Restaurant.Application.Shifts.Services;

/// <summary>Authorizes drawer actions against the authenticated operator, never a supplied display name.</summary>
public interface IDrawerAccess
{
    Guid OperatorId { get; }
    Task DemandAsync(string action, CancellationToken token);
}
