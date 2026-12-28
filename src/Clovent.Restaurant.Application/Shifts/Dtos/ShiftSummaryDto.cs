using System;
using System.Collections.Generic;

namespace Clovent.Restaurant.Application.Shifts.Dtos;

/// <summary>Detailed financial breakdown and summary of a cash register shift session.</summary>
public sealed record ShiftSummaryDto(
    ShiftDto Shift,
    decimal StartingCash,
    decimal CashSales,
    decimal CardSales,
    decimal OtherSales,
    decimal TotalSales,
    decimal CashIn,
    decimal CashOut,
    decimal ExpectedCash,
    decimal CountedCash,
    decimal Variance,
    int TotalTransactions,
    IReadOnlyList<CashMovementDto> CashMovements,
    decimal CashCollections = 0m,
    decimal CashRefunds = 0m,
    decimal CustomerAccountCreditRefunds = 0m,
    decimal OtherRefunds = 0m,
    decimal CreditSales = 0m,
    decimal OnlineSales = 0m)
{
    /// <summary>Chronological drawer activity before physical handover.</summary>
    public IReadOnlyList<DrawerLine> DrawerLines { get; init; } = Array.Empty<DrawerLine>();

    private decimal Amount(Clovent.Restaurant.Shifts.CashMovementType type) =>
        CashMovements.Where(m => m.Type == type.ToString()).Sum(m => m.Amount);

    /// <summary>Paid operating costs, excluding purchases and distributions.</summary>
    public decimal Expenses => Amount(Clovent.Restaurant.Shifts.CashMovementType.OperatingExpense);
    /// <summary>Owner withdrawals during trading.</summary>
    public decimal OwnerWithdrawals => Amount(Clovent.Restaurant.Shifts.CashMovementType.OwnerWithdrawal);
    /// <summary>Amount handed over after counting.</summary>
    public decimal HandedOver => Amount(Clovent.Restaurant.Shifts.CashMovementType.ClosingHandover);
    /// <summary>Physical balance after handover.</summary>
    public decimal? Retained => Shift.Status == "Closed" && CashMovements.Any(m => m.Type == "ClosingHandover")
        ? CountedCash - HandedOver : null;
    /// <summary>True while the shift is open and has not been physically counted or closed.</summary>
    public bool IsOpen => string.Equals(Shift.Status, nameof(Clovent.Restaurant.Shifts.ShiftStatus.Open), StringComparison.OrdinalIgnoreCase);
    /// <summary>Physical counted cash, or <see langword="null"/> while the shift is open so UI/reports render N/A.</summary>
    public decimal? CountedCashOrNull => IsOpen ? null : CountedCash;
    /// <summary>Signed cash variance (<c>CountedCash - ExpectedCash</c>), or <see langword="null"/> while the shift is open so UI/reports render N/A instead of <c>-ExpectedCash</c>.</summary>
    public decimal? CashVarianceOrNull => IsOpen ? null : Variance;
    /// <summary>Result of physical count.</summary>
    public string BalanceStatus => Shift.Status != "Closed" ? Shift.Status : Describe(Variance);
    /// <summary>Signed variance classification.</summary>
    public static string Describe(decimal difference) => difference switch { < 0 => "SHORTAGE", > 0 => "EXCESS", _ => "BALANCED" };

    /// <summary>Total refunds recorded during this shift session across all settlement methods.</summary>
    public decimal TotalRefunds => CashRefunds + CustomerAccountCreditRefunds + OtherRefunds;
}

/// <summary>One drawer event. Running balance includes all earlier rows, even when filtered.</summary>
public sealed record DrawerLine(DateTimeOffset Time, string Type, string Reference, string Cashier,
    string Description, decimal CashIn, decimal CashOut, decimal Balance);
