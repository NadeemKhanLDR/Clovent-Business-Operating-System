# Clovent Business Operating System - Role & Permission Matrix

This document defines the authorization model and role-permission matrix across core store roles in Clovent Business Operating System (CBOS). Permission codes below are reconciled against `SystemPermissionCatalog.cs` (`src/Clovent.Identity.Application/Authorization/SystemPermissionCatalog.cs`, 246 unique codes: 55 `menu.*` keys and 191 `feature.*` operations).

---

## 1. Role Definitions

| Role | Target Persona | Scope of Authority |
|---|---|---|
| **Cashier** | Frontline POS Terminal Operator | Order entry, tender processing, bill printing, standard shifts. Restricted from voids, refunds, discounts above policy, and inventory/admin settings. |
| **Supervisor** | Floor Lead / Head Cashier | All Cashier permissions plus authorization overrides (discounts, price overrides, voiding active orders, manager approval for customer credit exceptions). |
| **Manager** | Store / Branch General Manager | Full operational oversight of branch: inventory receiving, adjustments, shift balancing, financial closing, local user management, customer credit approvals. |
| **Administrator** | System / Franchise Administrator | Full system authority across all companies and branches: database settings, license management, global business settings, audit logging, system commissioning. |

---

## 2. Core Operation Permission Matrix

| Operation Category | Specific Operation | Cashier | Supervisor | Manager | Administrator | Implementation Status |
|---|---|:---:|:---:|:---:|:---:|:---:|
| **POS Sales** | Create & Tender Standard Cash/Card Order | **Allowed** | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.create`, `feature.pos.pay`, `feature.pos.complete`) |
| **Discounts** | Apply Standard Line / Order Discount | **Allowed** | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.discount`) |
| **Pricing** | Custom Price Override | Denied | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.priceoverride` via Manager Authorization) |
| **Order Modification** | Void Open/Held Order or Line Item | Denied | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.void` via Manager Authorization) |
| **Returns & Refunds** | Process Customer Return / Refund Payment | Denied | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.refund` via Manager Authorization) |
| **Customer Credit** | Tender to On-Account (within credit limit) | **Allowed** | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.pos.creditsale`) |
| **Customer Credit** | Credit Limit Override (overdue/over-limit account) | Denied | Denied | **Allowed** | **Allowed** | Implemented (`feature.pos.exceedcreditlimit` via Manager Authorization) |
| **Receivables** | Record Customer Collection Payment | **Allowed** | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.customers.payment`, `menu.customerreceivables`) |
| **Cash Control** | Cash In / Cash Out (Petty Cash / Paid Out) | Denied | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.shifts.cashmovement`) |
| **Shift Management** | Open / Close Cash Drawer Shift & Count | **Allowed** | **Allowed** | **Allowed** | **Allowed** | Implemented (`feature.shifts.open`, `feature.shifts.close`, `feature.shifts.overridevariance`) |
| **Inventory** | Receive Purchase Order / Inward Goods | Denied | Denied | **Allowed** | **Allowed** | Implemented (`feature.warehousestocks.receive`) |
| **Inventory** | Issue Goods / Write-Off Wastage | Denied | Denied | **Allowed** | **Allowed** | Implemented (`feature.warehousestocks.issue`) |
| **Inventory** | Stock Adjustment (Quantity Correction) | Denied | Denied | **Allowed** | **Allowed** | Implemented (`feature.stockadjustments.create`, `feature.stockadjustments.apply`) |
| **Inventory** | Inter-Branch / Inter-Warehouse Stock Transfer | Denied | Denied | **Allowed** | **Allowed** | Implemented (`feature.stocktransfers.create`, `feature.stocktransfers.complete`) |
| **System Settings** | Database Connection Configuration | Denied | Denied | Denied | **Allowed** | Implemented (`AdministrativePrivilegeChecker` + Windows UAC) |
| **System Settings** | Software License Import & Renewal | Denied | Denied | Denied | **Allowed** | Implemented (`AdministrativePrivilegeChecker` + Windows UAC) |
| **Administration** | User Creation, Role Assignment, Password Reset | Denied | Denied | Branch Only | **Allowed** | Implemented (`feature.users.create`, `feature.roles.assignpermission`) |
| **Administration** | Business & Regional Settings Configuration | Denied | Denied | Denied | **Allowed** | Implemented (`feature.businesssettings.edit`) |

---

## 3. Enforcement Mechanisms

1. **Menu & View Filtering:** Navigation menus dynamically filter visible modules and navigation tiles based on granted permissions.
2. **Elevated Action Interception:** Actions requiring Supervisor or Manager privileges (e.g., void, refund, discount override) invoke `ManagerAuthorizationForm` modal prompting for a valid Manager/Supervisor PIN or credentials before execution.
3. **OS-Level Separation:** Sensitive machine-level operations (Database credentials, License import) require Windows Administrator UAC elevation before login, and application Administrator permissions post-login.
