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
