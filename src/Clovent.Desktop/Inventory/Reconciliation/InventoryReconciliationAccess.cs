using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Sessions;
using Clovent.Identity.Application.Authorization;

namespace Clovent.Desktop.Inventory.Reconciliation;

/// <summary>
/// Fail-closed permission gate for the Inventory Reconciliation screen.
/// Viewing requires the menu permission (<c>menu.inventoryreconciliation</c>) AND
/// <c>feature.inventoryreconciliation.view</c>; applying additionally requires
/// <c>feature.inventoryreconciliation.adjust</c>. Any missing session, missing
/// policy, denied check, or policy exception denies access.
/// </summary>
internal sealed class InventoryReconciliationAccess(
    ICurrentSession session,
    IMenuAuthorizationPolicy? menuPolicy,
    IFeatureAuthorizationPolicy featurePolicy)
{
    /// <summary>Whether the current session user may view reconciliation data.</summary>
    public async Task<bool> CanViewAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (session.UserId is not { } userId)
                return false;

            if (menuPolicy is null)
                return false;

            if (!await menuPolicy.CanViewMenuItemAsync(
                    userId,
                    InventoryReconciliationPermissions.MenuKey,
                    cancellationToken))
                return false;

            return await featurePolicy.CanUseFeatureAsync(
                userId,
                InventoryReconciliationPermissions.ViewFeatureCode,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    /// <summary>Whether the current session user may apply owner-confirmed reconciliation adjustments.</summary>
    public async Task<bool> CanAdjustAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return session.UserId is { } userId
                && await featurePolicy.CanUseFeatureAsync(
                    userId,
                    InventoryReconciliationPermissions.AdjustFeatureCode,
                    cancellationToken);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }
}

/// <summary>
/// Serializes <see cref="IMenuAuthorizationPolicy"/> calls through a screen's
/// <see cref="ScreenOperationGate"/> - the menu-policy counterpart to
/// <see cref="SerializedFeatureAuthorizationPolicy"/>.
/// </summary>
internal sealed class SerializedMenuAuthorizationPolicy(IMenuAuthorizationPolicy inner, ScreenOperationGate gate)
    : IMenuAuthorizationPolicy
{
    /// <inheritdoc/>
    public Task<bool> CanViewMenuItemAsync(Guid userId, string menuItemCode, CancellationToken cancellationToken = default) =>
        gate.RunAsync(() => inner.CanViewMenuItemAsync(userId, menuItemCode, cancellationToken), cancellationToken);
}
