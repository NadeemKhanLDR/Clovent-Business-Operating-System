# CBOS Order Lifecycle & Workflow State Machine

| Attribute | Details |
| :--- | :--- |
| **Area** | Restaurant Operations & Sales Workflow |
| **Audience** | Backend Engineers, QA Engineers, Support Technicians |
| **Last Reviewed Version** | CBOS 1.3.0-rc2 |
| **Status** | **FACTUAL BASELINE** |
| **Classification** | **PUBLIC-SAFE** |

---

## 1. Order Status State Machine

The lifecycle of a customer order in the `Restaurant` bounded context is modeled by the `Order` aggregate root (`src/Clovent.Restaurant/Orders/Order.cs`) and governed by the `OrderStatus` enum (`src/Clovent.Restaurant/Orders/OrderStatus.cs`):

```mermaid
stateDiagram-v2
    [*] --> Open: Order.Create(OrderType, Terminal, Branch)
    
    state Open {
        [*] --> Building
        Building --> Building: AddLine / RemoveLine / PriceOverride
        Building --> Building: ApplyDiscount / ApplyServiceCharge
        Building --> Building: SendToKitchen (KitchenTicket Generated)
        Building --> Building: RecordPayment (Partial / Split Tender)
    }

    Open --> Held: Order.Hold(Reason)
    Held --> Open: Order.Resume() / Recall
    
    Open --> Cancelled: Order.Cancel() (No payments recorded)
    Open --> Voided: Order.Void(ManagerPin, Reason)
    Held --> Voided: Order.Void(ManagerPin, Reason)
    
    Open --> Completed: All payments settled (Balance == 0.00m)
    
    note right of Completed
        Completed is an immutable financial state.
        Order.Void() is blocked on Completed orders.
        Post-completion returns use compensating
        Refund & RefundLine records (ProcessRefundCommand).
    end note
    
    Completed --> [*]
    Voided --> [*]
    Cancelled --> [*]
```

---

## 2. Order States Reference

### 2.1 `Open`
- **Definition:** The active working state. Lines, quantities, modifiers, discounts, and payments may be continuously added, adjusted, or removed.
- **Allowed Operations:**
  - `AddLine(ProductVariantId, Quantity, UnitPrice)`
  - `UpdateLineQuantity(OrderLineId, NewQuantity)`
  - `OverrideLinePrice(OrderLineId, NewPrice, ManagerPin)`
  - `VoidLine(OrderLineId, Reason)`
  - `ApplyDiscount(DiscountType, Amount)`
  - `ApplyServiceCharge(Percentage)`
  - `AssignTable(TableId)`
  - `AssignCustomer(CustomerId)`
  - `SendToKitchen()` -> Generates kitchen tickets for unprinted lines.
  - `RecordPayment(PaymentMethodId, Amount)` -> Adds tender records.

### 2.2 `Held`
- **Definition:** Temporarily suspended order. Occurs when a dining party changes tables, steps away from the counter to review their order, or a drive-thru vehicle is pulled forward.
- **Allowed Operations:**
  - `Order.Resume()` returns the order to `Open` state for modification or settlement.
  - `Order.Void()` with managerial justification.

### 2.3 `Completed`
- **Definition:** Fully settled and finalized check.
- **Completion Trigger:** Achieved when $\text{Applied Payments} + \text{On Account Applied} = \text{Total Amount}$ (exact 2-decimal `0.00m` settlement; legacy `BalanceEpsilon = 0.005m` tolerance has been eliminated from `Order` and `PosPaymentRules`).
- **Post-Completion Invariants:** Completed financial facts, order lines (quantity, notes, price overrides, void/unvoid), order/customer notes, and `ReceiptSnapshotJson` are strictly immutable and enforced at both domain and application handler boundaries. Operational delivery fulfillment metadata (`DeliveryStatus`, `RiderName`, `RiderPhone`) remains updatable on `Completed` delivery orders (and rejected on `Voided`/`Cancelled` orders). No new order lines or payment adjustments can be added.
- **Outbox Side Effects:** Triggers generation of `QuickBooksSync`, `ReceiptPrint`, and `InventoryPosting` messages in the Transactional Outbox (governed under **TASK-07: Outbox Processor Startup**).

### 2.4 `Voided`
- **Definition:** Invalidated order before completion. Allowed from `Open` or `Held` only.
- **Completed-Order Immutability:** `Order.Void(reason)` (`src/Clovent.Restaurant/Orders/Order.cs`) throws `RestaurantDomainException.OrderCannotBeVoided` if the order is `Completed`, `Voided`, or `Cancelled`. Post-completion adjustments must use the compensating `Refund` workflow.
- **Audit Rules:** Requires mandatory manager authorization and free-text justification reason. Historical records remain in the database for financial audit inspection; rows are never physically deleted.

### 2.5 `Cancelled` (Unpaid Draft Cancellation)
- **Definition:** Abandoned order discarded before any payment was recorded (e.g. customer walked away before paying at the counter).
- **Rule:** Permitted only if zero payments have been posted to the check. Legitimate unpaid/unposted draft cancellation remains possible under domain rules; compensating transactions correct posted financial effects.

---

## 3. Returns & Compensating Refunds (Implemented in CBOS 1.3.0-rc2)

> [!IMPORTANT]
> **COMPENSATING REFUND LEDGER IMPLEMENTED; EXTERNAL CARD REVERSALS MANUAL:**
>
> - **Implemented Domain & Application:** `Refund` and `RefundLine` (`ProcessRefundCommand`) support full and partial item returns against `Completed` orders, bounded by `Order.TotalRefundedAmount`, with `CashPayout` (drawer deduction) or `CustomerAccountCredit` settlement and optional `InventoryDisposition.Restock`.
> - **External Card Limitation:** CBOS does not integrate with external card acquirer APIs; card/wallet purchases refunded in CBOS are recorded as `CashPayout` or `CustomerAccountCredit` and reversed manually on the standalone EFTPOS terminal.

---

## 4. Kitchen Ticket Dispatching

When an order in the `Open` or `Held` state has new prepared items added, the cashier executes `Send to Kitchen`:
1. Verifies the order is `Open` or `Held` (rejects `Completed`, `Voided`, or `Cancelled` orders).
2. Collects unvoided order lines not already present on an existing non-cancelled `KitchenTicket` for that order (preventing duplicate tickets on repeat clicks; rejects if no unsent active lines exist).
3. Creates an immutable `KitchenTicket` record (`New` → `InProgress` → `Ready` → `Served`, with `CreatedAtUtc`, `StartedAtUtc`, `ReadyAtUtc`, `ServedAtUtc`).
4. Cancelling or voiding an order, or voiding/removing all remaining lines of an active ticket, automatically cancels the affected active `KitchenTicket`s so the kitchen display (`KitchenTicketViewerView`) stays synchronized.

---

## 5. Key Classes & Source Traceability

- **Aggregate Root:** `src/Clovent.Restaurant/Orders/Order.cs`
- **Status Enum:** `src/Clovent.Restaurant/Orders/OrderStatus.cs`
- **Line Entity:** `src/Clovent.Restaurant/OrderLines/OrderLine.cs`
- **Domain Events:** `src/Clovent.Restaurant/Orders/Events/` (`OrderCreated`, `OrderLineAdded`, `OrderPaymentRecorded`, `OrderCompleted`, `OrderVoided`, `OrderCancelled`)
- **Payment Rules:** `src/Clovent.Desktop/Restaurant/Orders/PosPaymentRules.cs`

---

## 6. Cross References
- [Restaurant POS Architecture](pos-architecture.md)
- [Payments & Settlement Architecture](payments.md)
- [Shifts & Cash Management](shifts-and-cash-management.md)
- [Transactional Outbox Architecture](../architecture/transactional-outbox.md)
- [Known Limitations](../known-limitations.md)
- [PDR-0003: Completed Financial Immutability](../product/pdr/PDR-0003-completed-financial-transaction-immutability.md)
