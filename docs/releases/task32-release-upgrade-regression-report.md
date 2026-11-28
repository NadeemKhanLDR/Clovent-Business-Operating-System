# TASK-32 — Automated Release & Upgrade Regression Testing Report

**Baseline Commit:** `5f7499a` (`integration/cbos-baseline-20261128`)  
**Task Worktree & Branch:** `D:\CBOS\Worktrees\cbos-release-upgrade-task32` (`audit/release-upgrade-regression-task32`)  
**Target Release:** CBOS `1.3.0-rc2` (`net10.0-windows` / `win-x64` self-contained)  
**Test Environment:** Windows 10 Pro (Build 26300, x64) + SQL Server 2025 RTM (`17.0.1000.7`) + Windows Sandbox (`wsb.exe`)  

---

## 1. Upgrade Compatibility Matrix

| Source Version | Target Version | Migration Delta | Pre-Upgrade Backup | Result | Notes |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Clean (No DB) | `1.3.0-rc2` | 36 migrations (all 6 contexts) | N/A | **PASS** (Provisioner CLI) | Verified `--provision` + `--verify-only` (`Exit 0`), `Cash`/`Card`/`On Account` seeded, `SchemaCompatibilityStatus.Compatible`. |
| `1.2.2` (`d9d38cb`) | `1.3.0-rc2` | +9 migrations (`27 -> 36`) | `COPY_ONLY` + `RESTORE VERIFYONLY` | **PASS** (Automated xUnit) | All 6 bounded contexts upgraded; 100% data & financial total parity; legacy `Customers.CompanyId` preserved as `NULL`. |
| `1.3.0-rc2` (Same) | `1.3.0-rc2` | 0 pending (Idempotent re-run) | `COPY_ONLY` + `RESTORE VERIFYONLY` | **PASS** (Provisioner CLI + xUnit) | Re-running `ApplyMigrationsAsync` and `--upgrade` produces zero schema drift and preserves all records. |
| `> 1.3.0` (Future) | `1.3.0-rc2` | Unknown future migration | Blocked before migration | **BLOCKED (Expected)** | `DatabaseSchemaCompatibilityValidator` returns `DatabaseNewer`; `Clovent.Installer.Provisioner` exits with code `4`; `cbos-setup.iss` rejects downgrade via `CompareSemanticVersions`. |
| Clean Windows Sandbox | `1.3.0-rc2` Setup `.exe` | Full Inno Setup 6 | N/A | **BLOCKED (Code Signing)** | `wsb.exe exec` blocked at process launch by Application Control (`0x800711C7`) because installer is unsigned (`TASK-10`). |

### Migration Ordering Across Bounded Contexts
`DatabaseProvisioningService.ApplyMigrationsAsync` executes migrations sequentially in fixed dependency order:
1. `Authentication` (`AuthenticationDbContext` — 1 migration)
2. `Identity` (`IdentityDbContext` — 3 migrations)
3. `MasterData` (`MasterDataDbContext` — 2 migrations: +`20261017170000_AddSupportScriptExecutionAudit`)
4. `Catalog` (`CatalogDbContext` — 5 migrations: +`20261008151934_AddTaxProfiles`, +`20261011140000_EnsureCatalogSchemaColumns`)
5. `Inventory` (`InventoryDbContext` — 2 migrations: +`20261011063000_AddInventoryTransactionReferenceDeduplicationIndex`)
6. `Restaurant` (`RestaurantDbContext` — 23 migrations: +`20261008152015_AddRefundDomainAndTaxSnapshots`, +`20261011050000_AddRefundShiftAndTerminalAttribution`, +`20261011140500_AddQuickBooksSyncMapsAndSyncAuditTables`, +`20261111220000_AddCustomerCompanyOwnership`, +`20261112010000_PreventCompanyOwnershipReassignment`)

---

## 2. Fresh-Install, Upgrade, Repair & Uninstall Evidence

- **Provisioner Fresh Install (`--provision --backup-before-migration`):** Executed `Clovent.Installer.Provisioner.exe` against disposable database `CBOS_Disposable_Task32_Fresh` in isolated QA scope (`Exit 0`), followed by `--verify-only` (`Exit 0`, `SchemaCompatibilityStatus.Compatible`).
- **Provisioner Upgrade (`--upgrade --backup-before-migration`):** Executed against `CBOS_Disposable_Task32_CliUpg` after fixing duplicate backup creation; verified single `COPY_ONLY` `.bak` creation and `Exit 0`.
- **Windows Sandbox (`44e649a0-c910-4941-9d87-872984858cfa`):** Attempted silent execution of `Clovent.BusinessOperatingSystem-1.3.0-Production-Setup.exe /VERYSILENT /SUPPRESSMSGBOXES`; blocked by OS Application Control (`An Application Control policy has blocked this file. (0x800711C7)`, exit `-2147020345`) due to missing commercial Authenticode signature.
- **Installer Script Audit (`Tools/installer/cbos-setup.iss`):**
  - Identified and fixed uninitialized database variables during `/SILENT` / `/VERYSILENT` unattended installs and repairs (`EnsureWizardDefaultsInitialized()`).
  - Identified and fixed lexicographical `CompareText` version downgrade check (`CompareSemanticVersions()`).
  - Identified and fixed empty `SelectedDatabase` in `CurUninstallStepChanged` uninstall preservation log.
  - Confirmed uninstall policy preserves customer SQL database, backups, licenses, and `%ProgramData%\Clovent\BusinessOperatingSystem` configurations.

---

## 3. Data-Preservation & Configuration Verification

Executed via `UpgradeAndMigrationRegressionTests.Upgrade_From122To130Rc2_WithRealisticRestaurantData_PreservesAllDataAndTotals` on disposable SQL Server 2025 database (`1.2.2 -> 1.3.0-rc2`):

| Entity / Metric | Pre-Upgrade (`1.2.2`) | Post-Upgrade (`1.3.0-rc2`) | Status |
| :--- | :---: | :---: | :--- |
| Applied Migrations (6 contexts) | 27 | 36 (+9) | **PASS** |
| `Identity.Organizations` / `Companies` / `Branches` / `Users` | 1 / 1 / 1 / 1 | 1 / 1 / 1 / 1 | **PRESERVED** |
| `Catalog.ProductCategories` / `Products` / `ProductVariants` | 1 / 2 / 2 | 1 / 2 / 2 | **PRESERVED** |
| `Inventory.InventoryTransactions` (Count / Sum Qty) | 2 / `48.0000` | 2 / `48.0000` | **PRESERVED** |
| `Restaurant.Customers` (Seeded `CUST-000`, `CUST-101`) | 2 | 4 (2 seeded + 2 default) | **PRESERVED** |
| `Restaurant.CustomerLedgerEntries` (Count / Debit / Credit) | 1 / `1000.00` / `0.00` | 1 / `1000.00` / `0.00` | **PRESERVED** |
| `Restaurant.Tables` / `Shifts` | 1 / 1 | 1 / 1 | **PRESERVED** |
| `Restaurant.Orders` / `OrderLines` (Count / Gross Sum) | 2 / 2 / `3000.000000` | 2 / 2 / `3000.000000` | **PRESERVED** |
| `Restaurant.Payments` (Count / Amount Sum) | 2 / `3320.00` | 2 / `3320.00` | **PRESERVED** |
| Legacy `Customers.CompanyId` | N/A | `NULL` (0 invented) | **PASS** |
| `TR_Customers_RequireApprovedLegacyOwner` trigger | N/A | Enforced (`SqlException 51015`) | **PASS** |

**Configuration & Settings Preservation:** `SettingsAndConfigPreservation_IsolatedScope_PreservesDpapiAndLocalSettings` verified DPAPI-encrypted `DatabaseSecretStore` credentials, `CompanyDisplaySettingsStore`, and `CommissioningStateService` markers round-trip intact.

---

## 4. Migration Failure & Recovery Results

Executed via `UpgradeAndMigrationRegressionTests.Upgrade_FailedMigrationMidway_RestoresExactPreUpgradeStateFromBackup`:
- **Failure Scenario:** Pre-upgrade `1.2.2` database with synthetic restaurant data was backed up (`COPY_ONLY` + `RESTORE VERIFYONLY`), then a conflicting `[Restaurant].[Refunds]` table was injected to force mid-upgrade failure in `RestaurantDbContext` after `Authentication`, `Identity`, `MasterData`, `Catalog`, and `Inventory` completed.
- **Observed Behavior:** `ApplyMigrationsAsync` returned `false` with error referencing `Refunds`; `DatabaseSchemaCompatibilityValidator` reported `DatabaseTooOld` (partial migration state across contexts because each `DbContext` commits independently).
- **Recovery:** `DatabaseBackupService.RestoreDatabaseAsync` (with pre-restore safety backup enabled) restored the database to its exact `1.2.2` state (27 migrations, exact row counts, exact financial totals, conflicting `[Restaurant].[Refunds]` removed).
- **Recovery Limitation Documented:** Because migrations execute sequentially across 6 independent `DbContext` transactions, a failure in context `N` leaves contexts `1..N-1` migrated; automated rollback relies on restoring the mandatory pre-upgrade `COPY_ONLY` backup rather than a distributed multi-context DDL transaction.

---

## 5. Confirmed Defects Fixed & Regression Tests

1. **`DatabaseBackupService.RestoreDatabaseAsync` (`src/Clovent.Desktop/Commissioning/Database/DatabaseBackupService.cs`):**
   - *Defect:* Passed `Path.GetDirectoryName(backupPath)` as an explicit `targetDirectory` when creating the pre-restore safety backup. When the backup resided in SQL Server's default `Backup` folder (e.g. `C:\Program Files\Microsoft SQL Server\...\MSSQL\Backup`), the local client write probe failed with `UnauthorizedAccessException` for non-elevated callers.
   - *Fix:* Compare `backupDir` against `ResolveDefaultBackupDirectoryAsync` and pass `null` when they match so SQL Server's service account writes the safety backup directly.
2. **`BackupHistoryStore` (`src/Clovent.Desktop/Commissioning/Database/BackupHistoryStore.cs`):**
   - *Defect:* When constructed with an explicit custom `filePath` that did not yet exist, `ResolveReadablePath()` fell back to the global `%LocalAppData%` history file, leaking host state into isolated tests.
   - *Fix:* Restrict fallback lookup to default-path instances (`_allowFallback`).
3. **`Clovent.Installer.Provisioner` (`Tools/Clovent.Installer.Provisioner/Program.cs`):**
   - *Defect:* Passing both `--backup-before-migration` and `--upgrade` (as `cbos-setup.iss` does) created two back-to-back `COPY_ONLY` backups.
   - *Fix:* Unified backup execution with `backupCreated` guard so exactly one verified pre-upgrade backup is created.
4. **`cbos-setup.iss` (`Tools/installer/cbos-setup.iss`):**
   - *Defects:* Silent/unattended installs (`/SILENT` / `/VERYSILENT`) bypassed `NextButtonClick`, leaving `SelectedSqlServer`, `SelectedDatabase`, and `SelectedAuthMode` empty; downgrade check used lexicographical `CompareText`; uninstall log printed empty `SelectedDatabase`.
   - *Fixes:* Added `EnsureWizardDefaultsInitialized()` with optional `/SERVER=`, `/DATABASE=`, `/AUTH=`, `/USER=`, `/PASSWORD=` parameters; added numeric `CompareSemanticVersions()`; fixed uninstall log database name fallback.
5. **Automated Regression Tests (`src/Clovent.Desktop.Tests/Commissioning/UpgradeAndMigrationRegressionTests.cs`):**
   - Added 4 automated tests; all **11/11** targeted tests (`UpgradeAndMigrationRegressionTests`, `DatabaseBackupAndRestoreTests`, `ReleaseGuardAndProvisionerTests`) passed after final edits.

---

## 6. Build & Installer Artifact Hashes (SHA-256)

### Baseline (`5f7499a`)
- **Installer:** `Clovent.BusinessOperatingSystem-1.3.0-Production-Setup.exe` — `930,534,303` bytes — `A53B73841D550A8F302924B527243AF2AB40ACCA6BA6D9AC7CB49AD0DF2DCC12`
- **Desktop Executable:** `Clovent.Desktop.exe` — `183,808` bytes — `958F6C6DB625A1F930196C7C7CE32CEB59D43D28854F891442CDADFA77B89025`
- **Provisioner CLI:** `Clovent.Installer.Provisioner.exe` — `45,083,703` bytes — `973C11245F2CEA1A1D9DE0ED1E12E665D2340BC59D81E06E1237540CC7F5B460`
- **ReleaseGuard (`release/` 473 files):** `PASS` | **PE Icon Verification:** `PASS` (7 resolutions)

### Fixed Candidate (`audit/release-upgrade-regression-task32`)
- **Installer:** `Clovent.BusinessOperatingSystem-1.3.0-Production-Setup.exe` — `930,544,633` bytes — `57595F3F6A7F6CBBAF92A42F494C98A42B380512D8F2214D0BA7BDCF2CE474D2`
- **Desktop Executable:** `Clovent.Desktop.exe` — `183,808` bytes — `958F6C6DB625A1F930196C7C7CE32CEB59D43D28854F891442CDADFA77B89025`
- **Provisioner CLI:** `Clovent.Installer.Provisioner.exe` — `45,083,859` bytes — `AA438AC3E36D671E698181CEE0FD8057F1987EF1A5D936DB8A288520F33488CF`
- **ReleaseGuard (`release/` 473 files):** `PASS` | **PE Icon Verification:** `PASS` (7 resolutions)

---

## 7. Remaining Blockers

1. **Authenticode Code Signing (`TASK-10`):** No commercial EV/OV code-signing certificate is configured in this environment. Unsigned installer execution in Windows Sandbox is blocked by Application Control (`0x800711C7`), preventing live GUI/silent `.exe` repair and uninstall execution inside Smart App Control-enforced Windows Sandbox.
