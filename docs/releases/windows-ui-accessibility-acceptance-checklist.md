# CBOS Windows UI & Accessibility Manual Acceptance Checklist

> **Scope & Purpose:** This checklist covers live Windows UI, screen-reader, High Contrast, and multi-monitor DPI verification that cannot be completed by off-screen WinForms unit tests. Execute against a clean installed build on a physical or VM Windows workstation using an isolated QA database.

---

## 1. Test Environment Matrix

| Check | Target Configuration | Pass / Fail | Notes |
| :--- | :--- | :---: | :--- |
| Minimum Supported Resolution | `1280 × 720` (Back Office) / `1024 × 768` (POS minimum) | [ ] | Verify no clipped buttons, hidden scrollbars, or overlapping toolbars |
| Standard DPI | `100%` (96 DPI) | [ ] | Baseline layout & typography |
| Medium DPI | `125%` (120 DPI) and `150%` (144 DPI) | [ ] | Verify `MasterDataEditFormBase` and `LoginForm` growth |
| High DPI | `200%` (192 DPI) and `250%` (240 DPI) | [ ] | Verify `DashboardView`, `RestaurantPosForm`, `FirstRunWizardForm`, `DatabaseConnectionDialog` |
| Multi-Monitor DPI Switch | Drag `MainForm` and `RestaurantPosForm` from `100%` monitor to `200%` monitor | [ ] | Verify `PerMonitorV2` rescaling without text truncation or overlapping grids |
| Windows High Contrast | High Contrast Black / High Contrast White (`Alt + Left Shift + PrintScreen`) | [ ] | Verify custom-colored panels (`LoginForm` module cards, POS tiles, status badges) remain legible |

---

## 2. Keyboard-Only Operation & Focus Order

Execute every flow **without touching the mouse**:

1. **Login Screen (`LoginForm`)**:
   - [ ] `Tab` moves sequentially: `Username` -> `Password` -> `PIN` -> `Remember me` -> `Language` -> `Theme` -> `POS` card -> `Back Office` card.
   - [ ] `Shift+Tab` reverses cleanly without focus traps.
   - [ ] Focusing `Back Office` card and pressing `Enter` or `Space` launches Back Office (not POS).
   - [ ] Focusing `POS` card and pressing `Enter` or `Space` launches Restaurant POS.
   - [ ] `Esc` cancels/closes the login dialog cleanly.
2. **Main Shell & Back Office (`MainForm`)**:
   - [ ] Ribbon navigation reachable via `Alt` keytips and arrow keys.
   - [ ] `Ctrl+S` saves active `BaseForm` document; `F5` refreshes active view.
   - [ ] `MasterDataListView` search box, toolbar buttons (`New`, `Edit`, `Activate`, `Deactivate`, `Refresh`), and grid rows navigable via `Tab` + arrow keys.
3. **Dialogs (`MasterDataEditFormBase`, POS & Shift Dialogs, Diagnostics)**:
   - [ ] `Enter` triggers primary action (`AcceptButton`); `Esc` closes/cancels (`CancelButton`) on `DatabaseConnectionDialog`, `SplitPaymentDialog`, `PaymentHistoryDialog`, `CashMovementDialog`, `OpenShiftDialog`, `CloseShiftDialog`, `ShiftDetailDialog`, `RecipeCostDialog`, `SupportDiagnosticsForm`, `DatabaseBackupRestoreForm`.
   - [ ] Validation errors display focusable/dismissible `XtraMessageBox` and return focus to the dialog.

---

## 3. Screen Reader Verification (Windows Narrator & NVDA)

Test with **Windows Narrator** (`Win + Ctrl + Enter`) and **NVDA** (latest stable):

- [ ] **LoginForm**: Username, Password (masked announcement), PIN, Remember me, Language, Theme, and both module cards announce their `AccessibleName` and role (`POS - Restaurant Point of Sale`, button; `Back Office - Administration, Inventory, Reports`, button).
- [ ] **Edit Dialogs (`MasterDataEditFormBase`)**: Every input field announces its corresponding label (`AccessibleName` propagated from column-0 label), and `OK`/`Save`/`Save & New`/`Cancel` buttons announce their captions.
- [ ] **Commissioning & Diagnostics**: `DatabaseConnectionDialog` (`SQL Server / Host`, `Cancel`), `SupportDiagnosticsForm` (`System Diagnostics Report`, `Copy Diagnostics`), and `DatabaseBackupRestoreForm` announce controls and button states.
- [ ] **POS & Orders**: Product search, barcode entry, order grid, tender buttons, `PaymentHistoryDialog`, and `RefundOrderDialog` announce focused items and enabled/disabled states.
- [ ] **Known Focus/Reader Gaps to Watch**: DevExpress `GridControl` cell announcements and custom `PanelControl` tiles in `RestaurantPosForm` should be explicitly spot-checked for spoken row/item context.
