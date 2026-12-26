using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Clovent.Desktop.Forms.Base;
using Clovent.Desktop.Navigation;
using Clovent.Desktop.Restaurant.Orders;
using Clovent.Desktop.Restaurant.Shifts;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.Shifts.Dtos;
using Clovent.Restaurant.Application.Shifts.Services;
using Clovent.Restaurant.Continuity;
using DevExpress.XtraEditors;
using MediatR;

namespace Clovent.Desktop.Restaurant.Services;

/// <summary>
/// Canonical implementation of <see cref="IPosEntryGateCoordinator"/>.
/// Enforces that POS is NEVER entered without a resolved terminal and valid active cashier shift,
/// and provides a safe, controlled offline Continuity Mode startup path when the primary database is unavailable.
/// </summary>
public sealed class PosEntryGateCoordinator(
    ITerminalResolutionService terminalResolutionService,
    IPosShiftAccessService posShiftAccessService,
    IApplicationModeNavigator applicationModeNavigator,
    IMediator mediator,
    ICurrentSession currentSession,
    Clovent.Restaurant.Application.Attendance.Services.IAttendanceAccessService? attendanceAccessService = null,
    IContinuityCoordinator? continuityCoordinator = null) : IPosEntryGateCoordinator
{
    internal static Action<IWin32Window?, string, string, MessageBoxButtons, MessageBoxIcon>? CustomMessageBoxShow { get; set; }
    internal static Func<IWin32Window?, Form, DialogResult>? CustomDialogShow { get; set; }

#if DEBUG && CBOS_QA_DEBUG
    internal string? StartupConflict { get; private set; }
#endif

    /// <inheritdoc/>
    public async Task<bool> EnsureShiftAndOpenPosAsync(IWin32Window? owner = null)
    {
        owner ??= applicationModeNavigator.CurrentForm;
#if DEBUG && CBOS_QA_DEBUG
        StartupConflict = null;
        var qaSession = currentSession is CurrentSession { IsQaSession: true };
#else
        var qaSession = false;
#endif
        if (qaSession && attendanceAccessService == null) return false;

        // 0. Pre-flight Database Health Check
        if (continuityCoordinator != null)
        {
            var isDbUp = await continuityCoordinator.CheckDatabaseHealthAsync();
            if (!isDbUp)
            {
                return !qaSession && await TryStartContinuityModeAsync(owner, null);
            }
        }

        try
        {
            // 1. Resolve Workstation Terminal & Branch Context
            var terminalRes = await terminalResolutionService.ResolveCurrentTerminalAsync();
            if (!terminalRes.IsConfigured || !terminalRes.TerminalId.HasValue)
            {
                ShowWarning(
                    owner,
                    terminalRes.ErrorMessage ?? "No POS terminal is configured for this workstation.\n\nPlease configure a terminal under Master Data > Terminals.",
                    "POS Terminal Required");
                return false;
            }

            // Update terminal context on coordinator and trigger background cache sync
            if (continuityCoordinator != null && terminalRes.TerminalId.HasValue)
            {
                continuityCoordinator.SetTerminalContext(
                    companyId: Guid.Empty,
                    companyName: "Default Company",
                    branchId: terminalRes.BranchId ?? Guid.Empty,
                    branchName: terminalRes.BranchName ?? "Main Branch",
                    terminalId: terminalRes.TerminalId.Value,
                    terminalName: terminalRes.TerminalName ?? "POS Station",
                    terminalCode: terminalRes.TerminalCode ?? "POS",
                    warehouseId: terminalRes.WarehouseId ?? Guid.Empty,
                    warehouseName: terminalRes.WarehouseName ?? "Main Warehouse",
                    currencyCode: "PKR",
                    currencySymbol: "Rs.",
                    currencyDecimals: 2);

                _ = Task.Run(() => continuityCoordinator.RefreshCacheAsync());
            }

            var cashierId = currentSession.UserId ?? throw new UnauthorizedAccessException("Sign in before opening POS.");
            var cashierName = Clovent.Desktop.Forms.Base.UserDisplayNameHelper.GetCurrentCashierDisplayName(currentSession);

            Task<PosShiftAccessResult> CheckRegisterAsync() => posShiftAccessService.EvaluateAccessAsync(
                cashierId,
                cashierName,
                terminalRes.TerminalId.Value,
                terminalRes.TerminalName,
                terminalRes.TerminalCode,
                terminalRes.BranchId,
                terminalRes.BranchName,
                terminalRes.WarehouseId,
                terminalRes.WarehouseName);

#if DEBUG && CBOS_QA_DEBUG
            // Only an actual Back Office transition may open a non-posting draft session.
            // The shell is hidden on sign-out. A POS choice in the next login is operational.
            if (owner is Forms.Shell.MainForm { Visible: true } && applicationModeNavigator is ApplicationModeNavigator
                { QaLogin: { Available: true } qa } navigator && ReferenceEquals(owner, navigator.CurrentForm)
                && await qa.ApprovedForDraftsAsync())
            {
                if (!currentSession.IsAuthenticated || currentSession.UserId != cashierId ||
                    !ReferenceEquals(owner, navigator.CurrentForm)) return false;
                return await navigator.OpenQaDraftsAsync((Form)owner);
            }

            // Check ownership before prompting for a punch that may also open a drawer.
            if (qaSession)
            {
                var check = await CheckRegisterAsync();
                if (check.Status is not (PosShiftAccessStatus.ShiftRequired or PosShiftAccessStatus.ExistingOwnShift))
                {
                    StartupConflict = check.Message ?? "The register is unavailable for this cashier.";
                    if (owner != null) ShowWarning(owner, StartupConflict, "POS unavailable");
                    return false;
                }
            }
#endif
            // 2. ATTENDANCE GATE: Cashier MUST be punched in before accessing Restaurant POS
            if (attendanceAccessService != null)
            {
                var openAttendance = await attendanceAccessService.GetOpenSessionAsync(cashierId);
                if (openAttendance == null)
                {
                    if (qaSession && !Application.MessageLoop && CustomDialogShow == null) return false;
                    using var punchInDialog = new Clovent.Desktop.Restaurant.Attendance.PunchInDialog(
                        mediator,
                        currentSession,
                        terminalRes.BranchId ?? Guid.Empty,
                        terminalRes.BranchName,
                        terminalRes.TerminalId, terminalRes.WarehouseId, posEntry: true);

                    // At startup the login form has closed and there is no owner to
                    // restore from the taskbar if another application takes focus.
                    if (owner is null)
                    {
                        punchInDialog.ShowInTaskbar = true;
                        punchInDialog.StartPosition = FormStartPosition.CenterScreen;
                    }

                    var punchResult = CustomDialogShow != null
                        ? CustomDialogShow(owner, punchInDialog)
                        : (!Application.MessageLoop && owner == null ? DialogResult.Cancel : punchInDialog.ShowDialog(owner));
                    if (punchResult != DialogResult.OK || !punchInDialog.PunchedIn)
                    {
                        // Cancelled punch-in must not open a shift or POS.
                        return false;
                    }
                    if (qaSession && await attendanceAccessService.GetOpenSessionAsync(cashierId) == null)
                        return false;
                }
            }

            // 3. POS CASH SHIFT GATE: Evaluate Shift Access via domain application service
            var accessRes = await CheckRegisterAsync();
#if DEBUG && CBOS_QA_DEBUG
            if (qaSession && accessRes.Status == PosShiftAccessStatus.ShiftRequired)
            {
                // A QA login alone cannot authorize a financial shift.
                if ((!Application.MessageLoop && CustomDialogShow == null) ||
                    terminalRes.BranchId is not Guid branchId || branchId == Guid.Empty ||
                    terminalRes.WarehouseId is not Guid warehouseId || warehouseId == Guid.Empty ||
                    currentSession.UserId != cashierId) return false;
                using var drawer = new OpenShiftDialog(mediator, currentSession, branchId, warehouseId,
                    terminalRes.TerminalId.Value, terminalRes.TerminalName, terminalRes.BranchName, accessRes.BusinessDate);
                var choice = CustomDialogShow?.Invoke(owner, drawer) ?? drawer.ShowDialog(owner);
                if (choice != DialogResult.OK || drawer.OpenedShift == null) return false;
                accessRes = await CheckRegisterAsync();
            }
#endif
            if (qaSession && (accessRes.Status != PosShiftAccessStatus.ExistingOwnShift ||
                accessRes.CurrentShift is not { Status: "Open" } active || active.CashierId != cashierId ||
                active.TerminalId != terminalRes.TerminalId || active.BranchId != terminalRes.BranchId ||
                active.WarehouseId != terminalRes.WarehouseId)) return false;

            switch (accessRes.Status)
            {
                case PosShiftAccessStatus.ExistingOwnShift:
                    // Non-destructive advisory if shift has been open for 24+ hours
                    if (accessRes.CurrentShift != null)
                    {
                        var duration = DateTimeOffset.UtcNow - accessRes.CurrentShift.OpenedAtUtc;
                        if (duration.TotalHours >= 24)
                        {
                            var openedFormatted = Clovent.Desktop.Forms.Base.DateTimeDisplay.FormatDateTime(accessRes.CurrentShift.OpenedAtUtc);
                            ShowWarning(
                                owner,
                                $"Notice: Shift #{accessRes.CurrentShift.ShiftNumber} has been open for {(int)duration.TotalHours} hours (since {openedFormatted}).\n\nIf this shift belongs to a previous business day, consider closing it and opening a fresh shift for accurate daily reconciliation.",
                                "Long-Running Shift Active");
                        }
                    }
                    // Existing open shift: Resume directly without prompting
                    await OpenPosWithShiftAsync(accessRes.CurrentShift!);
                    return true;

                case PosShiftAccessStatus.ShiftRequired:
                    // Prompt for opening cash when entering POS without an open shift.
                    if (terminalRes.BranchId is not Guid branch || terminalRes.WarehouseId is not Guid warehouse ||
                        branch == Guid.Empty || warehouse == Guid.Empty)
                        throw new InvalidOperationException("Configure the terminal branch and warehouse before starting POS.");
                    using (var openShiftDialog = new OpenShiftDialog(
                        mediator,
                        currentSession,
                        branch,
                        warehouse,
                        terminalRes.TerminalId.Value,
                        terminalRes.TerminalName,
                        terminalRes.BranchName,
                        accessRes.BusinessDate))
                    {
                        // At startup the login form has closed and there is no owner to
                        // restore from the taskbar if another application takes focus.
                        if (owner is null)
                        {
                            openShiftDialog.ShowInTaskbar = true;
                            openShiftDialog.StartPosition = FormStartPosition.CenterScreen;
                        }

                        var openResult = CustomDialogShow != null
                            ? CustomDialogShow(owner, openShiftDialog)
                            : (!Application.MessageLoop && owner == null ? DialogResult.Cancel : openShiftDialog.ShowDialog(owner));
                        if (openResult != DialogResult.OK || openShiftDialog.OpenedShift == null)
                        {
                            return false;
                        }

                        await OpenPosWithShiftAsync(openShiftDialog.OpenedShift);
                        return true;
                    }

                case PosShiftAccessStatus.TerminalOccupiedByAnotherUser:
                    ShowWarning(
                        owner,
                        accessRes.Message ?? "This terminal has an active shift opened by another user.",
                        "Terminal Shift Already Open");
                    return false;

                case PosShiftAccessStatus.UserHasShiftOnAnotherTerminal:
                    ShowWarning(
                        owner,
                        accessRes.Message ?? "You already have an active shift open on another terminal.",
                        "Active Shift on Another Terminal");
                    return false;

                case PosShiftAccessStatus.NoTerminalConfigured:
                    ShowWarning(
                        owner,
                        accessRes.Message ?? "No POS terminal is configured.",
                        "Terminal Required");
                    return false;

                case PosShiftAccessStatus.AccessDenied:
                default:
                    ShowError(
                        owner,
                        accessRes.Message ?? "You do not have permission to access Restaurant POS.",
                        "Access Denied");
                    return false;
            }
        }
        catch (Exception)
        {
            // Database connectivity failed during gate resolution; attempt safe continuity mode startup
            if (continuityCoordinator != null)
            {
                return !qaSession && await TryStartContinuityModeAsync(owner, null);
            }
            throw;
        }
    }

    private async Task<bool> TryStartContinuityModeAsync(IWin32Window? owner, TerminalResolutionResult? terminalRes)
    {
        if (continuityCoordinator == null) return false;

        var termId = terminalRes?.TerminalId ?? PosSettingsStore.LoadTerminalId() ?? Guid.Empty;
        var branchId = terminalRes?.BranchId ?? PosSettingsStore.LoadBranchId() ?? Guid.Empty;

        // If context not set on coordinator, attempt best-effort config from PosSettingsStore
        if (continuityCoordinator.CurrentTerminalId == Guid.Empty && termId != Guid.Empty)
        {
            continuityCoordinator.SetTerminalContext(
                Guid.Empty, "Default Company", branchId, "Default Branch", termId, "Default Terminal", "POS01",
                Guid.Empty, "Main Warehouse", "PKR", "Rs.", 2);
        }

        var (status, msg) = await continuityCoordinator.ValidateCacheAsync();
        if (status is CacheValidationStatus.Valid or CacheValidationStatus.StaleWithinPolicy)
        {
            var snapshot = continuityCoordinator.ActiveCache;
            var resolvedTermId = snapshot?.Metadata.TerminalId ?? termId;
            var resolvedBranchId = snapshot?.Metadata.BranchId ?? branchId;
            var resolvedWhId = snapshot?.Metadata.WarehouseId ?? Guid.Empty;

            var cashierId = currentSession.UserId ?? throw new UnauthorizedAccessException("Sign in before opening POS.");
            var cashierName = Clovent.Desktop.Forms.Base.UserDisplayNameHelper.GetCurrentCashierDisplayName(currentSession);

            var offlineShift = new ShiftDto(
                Guid.NewGuid(),
                0,
                resolvedBranchId,
                resolvedWhId,
                resolvedTermId,
                cashierId,
                cashierName,
                DateTimeOffset.UtcNow,
                null,
                "Open",
                0m,
                0m,
                0m,
                0m,
                null,
                "Emergency Continuity Shift (Offline)",
                DateTimeOffset.UtcNow);

            continuityCoordinator.EnterContinuityMode("Primary database is unreachable at startup. Operating in Continuity Mode.");

            ShowWarning(
                owner,
                "Primary database is currently unreachable.\n\nOpening Restaurant POS in Continuity Mode (Cash Only).\nTransactions are secured in the encrypted local journal and will synchronize upon network restoration.",
                "Database Offline - Continuity Mode");

            await OpenPosWithShiftAsync(offlineShift);
            return true;
        }

        ShowError(
            owner,
            $"Primary database is unreachable and local operational cache cannot be used safely.\n\nCache Status: {status}\nDetails: {msg}\n\nOffline selling is blocked for financial safety. Please check network/database connectivity or contact your manager.",
            "Continuity Mode Unavailable");
        return false;
    }

    private static void ShowWarning(IWin32Window? owner, string message, string caption)
    {
        if (CustomMessageBoxShow != null)
        {
            CustomMessageBoxShow(owner, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!Application.MessageLoop && owner == null)
        {
            return;
        }

        if (owner is not null)
        {
            XtraMessageBox.Show(owner, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            XtraMessageBox.Show(message, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void ShowError(IWin32Window? owner, string message, string caption)
    {
        if (CustomMessageBoxShow != null)
        {
            CustomMessageBoxShow(owner, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (!Application.MessageLoop && owner == null)
        {
            return;
        }

        if (owner is not null)
        {
            XtraMessageBox.Show(owner, message, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            XtraMessageBox.Show(message, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task OpenPosWithShiftAsync(ShiftDto shift)
    {
        await applicationModeNavigator.OpenPosAsync(shift);
    }
}
