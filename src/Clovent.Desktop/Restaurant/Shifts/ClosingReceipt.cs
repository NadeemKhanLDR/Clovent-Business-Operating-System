using Clovent.Desktop.Forms.Base;
using Clovent.Restaurant.Application.Shifts.Dtos;

namespace Clovent.Desktop.Restaurant.Shifts;

internal static class ClosingReceipt
{
    internal static string Format(ShiftSummaryDto row, string company, string branch, string terminal)
    {
        var s = row.Shift;
        var end = s.ClosedAtUtc ?? throw new InvalidOperationException("Close the shift before printing.");
        var duration = end - s.OpenedAtUtc;
        var text = new System.Text.StringBuilder();
        text.AppendLine(company).AppendLine(branch).AppendLine($"Register: {terminal}")
            .AppendLine($"SHIFT #{s.ShiftNumber}   {s.CashierName}")
            .AppendLine($"From  {DateTimeDisplay.FormatDateTime(s.OpenedAtUtc)}")
            .AppendLine($"To    {DateTimeDisplay.FormatDateTime(end)}")
            .AppendLine($"Duration  {(int)duration.TotalHours}:{duration.Minutes:00}").AppendLine();
        void Amount(string title, decimal value) => text.AppendLine($"{title,-21}{CurrencyDisplay.Format(value),17}");
        Amount("Opening cash", row.StartingCash);
        Amount("Cash sales", row.CashSales);
        Amount("Credit sales", row.CreditSales);
        Amount("Card sales", row.CardSales);
        Amount("Online sales", row.OnlineSales);
        Amount("Other sales", row.OtherSales - row.CreditSales - row.OnlineSales);
        Amount("Cash collections", row.CashCollections);
        Amount("Additional cash in", row.CashIn);
        Amount("Cash refunds", row.CashRefunds);
        Amount("Noncash refunds", row.TotalRefunds - row.CashRefunds);
        Amount("Cash expenses", row.Expenses);
        Amount("Owner withdrawals", row.OwnerWithdrawals);
        Amount("Other cash out", row.CashOut - row.Expenses - row.OwnerWithdrawals);
        Amount("Expected cash", row.ExpectedCash);
        Amount("Counted cash", row.CountedCash);
        Amount("Difference", row.Variance);
        text.AppendLine(row.BalanceStatus).AppendLine(s.VarianceReason);
        if (row.Retained is decimal retained)
        {
            Amount("Handed to owner", row.HandedOver);
            Amount("Retained", retained);
        }
        return text.AppendLine($"Notes: {s.Notes}").AppendLine()
            .AppendLine("Cashier ____________________").AppendLine()
            .AppendLine("Manager ____________________").ToString();
    }
}
