using System;
using System.Collections.Generic;

namespace Clovent.Restaurant.Application.EndOfDay.Dtos;

/// <summary>Summary KPIs for the sales reporting period.</summary>
public sealed record SalesSummaryKpiDto(
    decimal GrossSales,
    decimal Discounts,
    decimal ServiceCharges,
    decimal DeliveryFees,
    decimal NetSales,
    decimal Tax,
    decimal TotalCollected,
    decimal CashCollected,
    decimal CardCollected,
    decimal OtherTenderCollected,
    decimal OnAccountCreated,
    decimal CustomerPaymentsCollected,
    decimal ClosingReceivables,
    decimal CustomerAdvancesReceived,
    decimal CustomerAdvancesApplied,
    decimal DeliverySales,
    int TotalOrders,
    decimal AverageOrderValue,
    int VoidedOrdersCount,
    decimal VoidedOrdersAmount,
    int ShiftCount,
    decimal TotalShiftVariance,
    decimal ItemSales = 0m,
    decimal TotalBillSales = 0m,
    decimal TotalRefunds = 0m,
    decimal CashRefunds = 0m,
    decimal CustomerAccountCreditRefunds = 0m,
    decimal OtherRefunds = 0m)
{
    /// <summary>Compatibility alias for DeliveryFees.</summary>
    public decimal TotalDeliveryFees => DeliveryFees;
    /// <summary>Resolved item sales subtotal.</summary>
    public decimal ItemSalesValue => ItemSales > 0m ? ItemSales : GrossSales;
    /// <summary>Resolved total bill sales (including delivery/service fees).</summary>
    public decimal TotalBillSalesValue => TotalBillSales > 0m ? TotalBillSales : NetSales;
}

/// <summary>Order line item for master-detail expansion in Sales Summary.</summary>
public sealed record ExpandedOrderLineRowDto(
    string ItemName,
    string VariantName,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal Tax,
    decimal ServiceCharge,
    decimal LineTotal,
    string ItemType);

/// <summary>Order row detail for the expanded sales summary report.</summary>
public sealed record ExpandedOrderRowDto(
    Guid OrderId,
    string OrderNumber,
    int? DailySalesNumber,
    string OrderType,
    string OrderSource,
    string TableOrRider,
    string CustomerName,
    int ItemsCount,
    decimal Subtotal,
    decimal Discount,
    decimal ServiceAndDeliveryFee,
    decimal Tax,
    decimal Total,
    string Status,
    DateTimeOffset CreatedAtUtc,
    string PaymentSummary,
    decimal PaidAmount = 0m,
    decimal OnAccountAmount = 0m,
    decimal OutstandingAmount = 0m,
    IReadOnlyList<ExpandedOrderLineRowDto>? Lines = null)
{
    /// <summary>Distinct line items count alias.</summary>
    public int LineItemsCount => ItemsCount;
}

/// <summary>Item performance row for the expanded sales summary report.</summary>
public sealed record ExpandedItemRowDto(
    Guid VariantId,
    string CategoryName,
    string ItemName,
    string ItemType,
    decimal QuantitySold,
    decimal UnitPrice,
    decimal? CostPrice,
    decimal TotalSales,
    decimal? EstimatedCost,
    decimal? GrossProfit,
    decimal? MarginPercent,
    decimal PercentOfTotalSales);

/// <summary>Customer activity row for the expanded sales summary report.</summary>
public sealed record ExpandedCustomerRowDto(
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string MobileNumber,
    int OrdersCount,
    decimal Quantity,
    decimal GrossSales,
    decimal Discount,
    decimal Fees,
    decimal NetSales,
    decimal TotalPaid,
    decimal OnAccountIncurred,
    decimal AccountPaymentsCollected,
    decimal EndingReceivable,
    decimal AdvanceBalance,
    decimal Tax = 0m)
{
    /// <summary>Compatibility alias for item sales subtotal.</summary>
    public decimal ItemSales => GrossSales;
    /// <summary>Compatibility alias for total bill sales.</summary>
    public decimal BillTotal => NetSales;
}

/// <summary>Payment method performance row for the expanded sales summary report.</summary>
public sealed record ExpandedPaymentRowDto(
    string PaymentMethodName,
    int TransactionsCount,
    decimal TotalCollected,
    decimal PercentOfTotal,
    string Category = "Order Settlement");

/// <summary>Receivables activity row during the reporting period.</summary>
public sealed record ExpandedReceivableActivityRowDto(
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    decimal OpeningReceivable,
    decimal NewOnAccountSales,
    decimal CustomerPayments,
    decimal AdvanceApplied,
    decimal ClosingReceivable,
    decimal OpeningAdvance,
    decimal AdvanceReceived,
    decimal AdvanceUsed,
    decimal ClosingAdvance);

/// <summary>Order type channel breakdown row.</summary>
public sealed record ExpandedOrderTypeBreakdownDto(
    string OrderType,
    int OrdersCount,
    decimal QuantitySold,
    decimal GrossSales,
    decimal Discount,
    decimal DeliveryFees,
    decimal NetSales,
    decimal AverageOrderValue,
    decimal PercentOfTotal)
{
    /// <summary>Compatibility alias for TotalSales -> NetSales.</summary>
    public decimal TotalSales => NetSales;
}

/// <summary>Item classification and food cost profitability breakdown row.</summary>
public sealed record ExpandedItemClassificationBreakdownDto(
    string ItemType,
    decimal QuantitySold,
    decimal NetSales,
    decimal? TotalCost,
    decimal? GrossProfit,
    decimal? MarginPercent,
    string CostDisplay)
{
    /// <summary>Compatibility alias for TotalSales -> NetSales.</summary>
    public decimal TotalSales => NetSales;
    /// <summary>Compatibility alias for CostDisplay.</summary>
    public string CostDisplayText => CostDisplay;
}

/// <summary>Cash drawer reconciliation row by shift for the Cash Summary tab.</summary>
public sealed record ShiftDrawerCashSummaryDto(
    Guid ShiftId,
    int ShiftNumber,
    string CashierName,
    decimal OpeningFloat,
    decimal CashSales,
    decimal CashCollections,
    decimal CashIn,
    decimal CashOut,
    decimal ExpectedCash,
    decimal? CountedCash,
    decimal? Variance,
    string Status,
    decimal CashRefunds = 0m,
    decimal CustomerAccountCreditRefunds = 0m,
    decimal Expenses = 0m,
    decimal OwnerWithdrawals = 0m,
    decimal? Retained = null,
    decimal CreditSales = 0m,
    decimal TotalSales = 0m,
    decimal OnlineSales = 0m,
    Guid? Register = null,
    Guid? Branch = null,
    DateTimeOffset? ShiftStart = null,
    DateTimeOffset? ShiftEnd = null,
    DateTimeOffset? PunchIn = null,
    DateTimeOffset? PunchOut = null,
    decimal? HandoverDifference = null,
    string? PreviousCashier = null)
{
    /// <summary>Physical count outcome, distinct from lifecycle status.</summary>
    public string Outcome => Variance is decimal v ? Shifts.Dtos.ShiftSummaryDto.Describe(v) : Status;
    /// <summary>Elapsed time preserves days for overnight shifts.</summary>
    public TimeSpan? Duration => ShiftEnd - ShiftStart;
}

/// <summary>Root aggregated response of the Expanded Sales Summary query.</summary>
public sealed record ExpandedSalesSummaryDto(
    Guid WarehouseId,
    DateOnly FromDate,
    DateOnly ToDate,
    SalesSummaryKpiDto Kpis,
    IReadOnlyList<ExpandedOrderRowDto> Orders,
    IReadOnlyList<ExpandedItemRowDto> Items,
    IReadOnlyList<ExpandedCustomerRowDto> Customers,
    IReadOnlyList<ExpandedPaymentRowDto> Payments,
    IReadOnlyList<ExpandedReceivableActivityRowDto> Receivables,
    IReadOnlyList<ExpandedOrderTypeBreakdownDto> OrderTypes,
    IReadOnlyList<ExpandedItemClassificationBreakdownDto> ItemTypes,
    IReadOnlyList<ShiftDrawerCashSummaryDto>? ShiftDrawers = null, decimal RefundTax = 0m)
{
    /// <summary>Tax-exclusive revenue after refunds, including billed fees.</summary>
    public decimal EligibleNetSales => Orders.Sum(o => o.Total - o.Tax) - Kpis.TotalRefunds + RefundTax;

    /// <summary>No cost estimate when prices or returned stock cost are missing.</summary>
    public decimal? EstimatedCogs => Kpis.TotalRefunds != 0 || (Kpis.TotalOrders > 0 && Items.Count == 0)
        || Items.Any(i => i.CostPrice is null or <= 0 || i.EstimatedCost is null)
        ? null : Items.Sum(i => i.EstimatedCost);
    /// <summary>Estimated gross profit from configured costs.</summary>
    public decimal? EstimatedGrossProfit => EligibleNetSales - EstimatedCogs;
    /// <summary>Zero revenue has no meaningful margin.</summary>
    public decimal? EstimatedGrossMargin => EligibleNetSales == 0 ? null : EstimatedGrossProfit * 100 / EligibleNetSales;
}
