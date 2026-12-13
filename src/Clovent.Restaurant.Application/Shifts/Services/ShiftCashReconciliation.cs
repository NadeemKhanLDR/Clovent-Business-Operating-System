using Clovent.Restaurant.Shifts;

namespace Clovent.Restaurant.Application.Shifts.Services;

internal static class ShiftCashReconciliation
{
    internal static decimal Withdrawals(Shift shift) => shift.CashMovements
        .Where(m => m.Type is not (CashMovementType.CashIn or CashMovementType.ClosingHandover))
        .Sum(m => m.Amount);

    // Cash sales are the applied amounts, so tendered cash and change must
    // not be included separately.
    internal static decimal CalculateExpectedCash(
        decimal openingCash, decimal cashIn, decimal cashSales,
        decimal cashCollections, decimal cashRefunds, decimal cashOut) =>
        openingCash + cashIn + cashSales + cashCollections - cashRefunds - cashOut;
}
