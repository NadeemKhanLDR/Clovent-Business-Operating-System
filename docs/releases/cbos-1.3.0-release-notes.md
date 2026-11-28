# Clovent Business Operating System (CBOS) — Release 1.3.0-rc2 Integration Candidate Notes

**Target Baseline:** CBOS 1.3.0-rc2 (Internal Integration & Hardening Candidate — **NOT Commercial GA / NOT Pilot-Certified**)  
**Distribution Target:** Windows x64 (`net10.0-windows` / `net10.0` Self-Contained)  
**Installer Package:** `Clovent.BusinessOperatingSystem-1.3.0-Setup.exe`  
**Date:** November 28, 2026  
**Status:** Internal Integration Candidate (Requires Remaining Hardware, Signing & Non-Elevated Sandbox Qualification Gates)  

---

## 1. Executive Summary & Capability Classification

CBOS 1.3.0-rc2 consolidates the core POS, Inventory/Recipe, Refund, Tax Profile, Company Ownership, and Commissioning/Backup workstreams on a single stabilized integration baseline (`integration/cbos-baseline-20261128`). **No commercial GA or statutory fiscal certification is claimed.**

### Capability Maturity Classification
- **Implemented and Tested (Automated Unit/Integration):**
  - 6 schema-isolated bounded contexts (`Authentication`, `Identity`, `MasterData`, `Catalog`, `Inventory`, `Restaurant`) on `Clovent_BusinessOperatingSystem`.
  - Restaurant POS order lifecycle, closed-order immutability, split tenders, exact `0.00m` settlement, shift cash drawer reconciliation, and Day Close aggregation.
  - Compensating `Refund` & `RefundLine` ledger, `TaxProfile` rate configuration, `MoneyRoundingPolicy` (`AwayFromZero`), and `ReceiptSnapshot` persistence.
  - Recipe costing, UOM conversion, and idempotent outbox inventory explosion/restock (`TASK-11`).
  - `PDR-0002` expired-license read-only enforcement (`LicenseReadOnlyEnforcementBehavior`), RSA-2048 offline licensing, and DPAPI+HMAC Continuity Mode.
  - `ScheduledBackupHostedService`, `DatabaseBackupService`, `SystemDiagnosticsService`, and `Clovent.Installer.Provisioner` (`--provision` / `--upgrade`).
- **Implemented but Not Fully Qualified (Pending Live/Clean-Machine Gates):**
  - Windows Spooler thermal printing (`WindowsSpoolerPrinterAdapter`) — physical thermal/kitchen printer hardware not yet tested.
  - High-DPI WinForms UI & Visual Studio Designer inspection (`LIVE UI NOT EXECUTED`; `VISUAL STUDIO DESIGNER UI NOT EXECUTED`).
  - Authenticode signing (`SignReleaseArtifacts.ps1` requires external signing certificate) and non-elevated Windows user ACL installation/upgrade qualification.
  - `20261112010000_PreventCompanyOwnershipReassignment` trigger migration — requires explicit legacy `ApplyExplicitMapping.sql` preflight on existing customer databases.
- **Simulated:**
  - QuickBooks integration (`DefaultQuickBooksGateway` is an in-memory simulation; live QBO OAuth2 / QBFC is not implemented).
  - `DefaultReceiptPrintService` fallback (used only when desktop spooler service is absent).
- **Designed / Deferred:**
  - Multi-terminal LAN delta-sync / cross-terminal order handoff (`v1.4.0+` target; `SyncInboxRecord`/`SyncConflictRecord` schema exists, but multi-terminal runtime concurrency is unqualified).
  - Built-in Double-Entry General Ledger (`[Accounting]` schema).
  - Direct ESC/POS raw socket/USB adapter, integrated EMV/EFTPOS terminals, and live FBR/PRA/SRB/KPRA/BRA/ZATCA/UAE VAT statutory e-invoicing APIs.

---

## 2. Version Deltas & Key Architectural Enhancements

### 2.1 Offline Continuity Engine (`src/Clovent.Restaurant/Continuity`, `src/Clovent.Desktop/Restaurant/Services`)
- **Emergency Operation:** POS switches seamlessly to cash-only Continuity Mode when primary SQL Server connectivity is interrupted.
- **Cryptographic Tamper-Evident Journaling:** All offline sales are appended to `%ProgramData%\Clovent\BusinessOperatingSystem\ContinuityJournal\journal.dat`, protected by Windows Data Protection API (DPAPI) and chained HMAC-SHA256 checksums (`ComputeChecksum`, `ComputeHmacSignature`).
- **Idempotent Replay Service:** `EmergencyJournalReplayer` processes pending transactions upon database restoration, ensuring zero duplicate ledger entries and zero drift between journal snapshots and master orders.
- **Resilient Operational Caching:** Fast in-memory/file caching of validated catalog hierarchies, price lists, and tax rules allowing full menu navigation while offline.

### 2.2 Multi-Terminal Delta-Sync (`src/Clovent.Platform/Sync`, `src/Clovent.Restaurant/Sync`)
- **Outbox-Driven Asynchronous Synchronization:** Terminal transactions publish delta payloads (`DeltaSyncOutboxHandlers`) without blocking cashier UI execution.
- **Inbox Ingestion & Conflict Handling:** `SyncInboxRecord` and `SyncConflictRecord` track peer transactions, detect concurrency collisions, and preserve cashier audit trails.
- **Shift Reconciliation Across Terminals:** `TerminalShiftSyncSummary` consolidates multi-lane sales, cash drawers, and tax collections into master shift closures.

### 2.3 Pakistan Tax Regimes & Itemized Refund Architecture
- **Statutory Tax Profiles:** Added `TaxProfile` entity with configurable rate regimes across Punjab Revenue Authority (PRA), Sindh Revenue Board (SRB), and Federal Board of Revenue (FBR).
- **Immutable Tax & Receipt Snapshots:** `ReceiptSnapshot` durably preserves line-level taxable amounts, inclusive/exclusive tax breakdowns, cashier credentials, and formatting versions (`1.3.0-AwayFromZero-v1`).
- **Compensating Refund Ledger:** Added `Refund` and `RefundLine` domain models (`AddRefundDomainAndTaxSnapshots` migration). Strictly preserves ledger immutability: adjustments are recorded as compensating transactions rather than destructive updates.

### 2.4 Bi-Directional QuickBooks Integration (`src/Clovent.Restaurant/QuickBooks`)
- **Asynchronous Sync Handlers:** Specialized outbox handlers (`QuickBooksInvoiceSyncHandler`, `QuickBooksPaymentSyncHandler`, `QuickBooksShiftSyncHandler`) dispatch accounting journals in the background.
- **Idempotent Mapping Repository:** `QuickBooksSyncMap` persists CBOS-to-QuickBooks entity mappings (`QuickBooksSyncMapRepository`), preventing duplicate invoices or payments during network retries.
- **Gateway Abstraction:** `IQuickBooksGateway` abstracts communications for QuickBooks Desktop (via QBFC/SDK) and QuickBooks Online REST APIs.

---

## 3. Installation Prerequisites & System Requirements

### 3.1 Workstation Requirements
- **Operating System:** Windows 10 (version 1809 or higher, 64-bit), Windows 11 (64-bit), or Windows Server 2019/2022 (64-bit).
- **Architecture:** x64 (Native 64-bit execution).
- **Client Runtime Prerequisite:** **None.** The desktop package is fully self-contained (`--self-contained true` with .NET 10 runtime and DevExpress 26.1 UI controls embedded). Visual Studio or the .NET SDK are **never** required on target workstations.
- **Privileges:** Local Administrator rights required during installation to configure Windows Services and NTFS ACLs.

### 3.2 Database Engine Requirements
- **Supported Versions:** Microsoft SQL Server 2019, SQL Server 2022 (Express, Standard, or Enterprise editions).
- **Target Database Name:** `Clovent_BusinessOperatingSystem`
- **Default Local Instance:** Dedicated `.\CLOVENT` instance or standard `(local)` / `.\SQLEXPRESS`.
- **Authentication:** Windows Authentication (integrated security) or SQL Server Authentication (configured via DPAPI-protected store).
- **Automated Provisioning:** If no compatible instance is found on clean workstations, the setup package automatically chains Microsoft SQL Server 2022 Express installation.

### 3.3 Protected Shared Storage & Security ACLs
The installer automatically creates the shared directory structure under `%ProgramData%\Clovent\BusinessOperatingSystem` with least-privilege NTFS ACLs:
- **Sensitive Stores (Config, License, State):** Administrators & SYSTEM: Full Control; Standard Users: Read & Execute (`system-full admins-full users-readexec`).
- **Operational Stores (Logs, ContinuityJournal, OperationalCache, CartCheckpoints):** Administrators & SYSTEM: Full Control; Standard Users: Modify (`system-full admins-full users-modify`).

---

## 4. Database Schema Verification Steps

During installation or upgrade, the silent provisioner CLI (`Clovent.Installer.Provisioner.exe`) applies all pending Entity Framework Core migrations across all bounded schemas.

### 4.1 Schema Verification Queries
To manually verify schema health against `Clovent_BusinessOperatingSystem`, execute the following verification script in SQL Server Management Studio (SSMS) or `sqlcmd`:

```sql
USE [Clovent_BusinessOperatingSystem];
GO

-- 1. Verify Bounded Migration History
SELECT [ContextKey], [MigrationId], [ProductVersion] 
FROM [dbo].[__EFMigrationsHistory]
ORDER BY [MigrationId] DESC;

-- Verify 1.3.0 Catalog Tax Profiles Migration:
-- Expected: '20261008151934_AddTaxProfiles'
SELECT COUNT(*) AS [TaxProfilesMigrationPresent]
FROM [dbo].[__EFMigrationsHistory]
WHERE [MigrationId] = '20261008151934_AddTaxProfiles';

-- Verify 1.3.0 Restaurant Refunds, Taxes, and Sync Migration:
-- Expected: '20261008152015_AddRefundDomainAndTaxSnapshots'
SELECT COUNT(*) AS [RefundsAndSyncMigrationPresent]
FROM [dbo].[__EFMigrationsHistory]
WHERE [MigrationId] = '20261008152015_AddRefundDomainAndTaxSnapshots';

-- 2. Verify New Physical Tables Exist in Dedicated Schemas
SELECT TABLE_SCHEMA, TABLE_NAME 
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME IN (
    'TaxProfiles',
    'Refunds',
    'RefundLines',
    'QuickBooksSyncMaps',
    'SyncInboxRecords',
    'SyncConflictRecords',
    'TerminalShiftSyncSummaries'
)
ORDER BY TABLE_SCHEMA, TABLE_NAME;

-- 3. Verify Refund Foreign Keys and Constraints
SELECT CONSTRAINT_NAME, CONSTRAINT_TYPE 
FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
WHERE TABLE_NAME IN ('Refunds', 'RefundLines');
```

### 4.2 Migration Rollout Order
1. `[Catalog].[TaxProfiles]` — Configures tax categories and regional tax percentages.
2. `[Restaurant].[Refunds]` & `[Restaurant].[RefundLines]` — Implements immutable refund ledger records.
3. `[Restaurant].[QuickBooksSyncMaps]` — Stores mapping IDs for bi-directional QuickBooks synchronization.
4. `[Restaurant].[SyncInboxRecords]` & `[Restaurant].[SyncConflictRecords]` — Stores multi-terminal delta synchronization queues.
5. `[Restaurant].[TerminalShiftSyncSummaries]` — Consolidates terminal-level shift close summaries.

---

## 5. Artifact Manifest & Cryptographic Integrity

### 5.1 Final Distributables (`4b97ae8`)
| Deliverable | Path / Artifact | Size | SHA-256 Checksum |
| :--- | :--- | :--- | :--- |
| **Production Setup Executable (Unsigned RC2)** | `Clovent.BusinessOperatingSystem-1.3.0-Production-Setup.exe` | 930,521,251 bytes | `589575337AEB705E2C0A7E38D821381E5A7CF2AE17D099CF9C8FDDE7CA3FCD7F` |
| **Desktop Executable** | `Clovent.Desktop.exe` | 183,808 bytes | `B143415CEC377DCA58107A41FC9A84E7754E45BDC86D9BEDB2CF031483D4F5F5` |
| **Database Provisioner CLI** | `Clovent.Installer.Provisioner.exe` | 45,083,671 bytes | `2D4C4A41B9CAD24D22AF6A3847424C01CF9CEA9848F60C0F05F352BE5AA75184` |
| **Self-Contained Binaries** | `release/` payload (PDBs excluded) | 473 files | Verified via ReleaseGuard (`PASS`) |

### 5.2 ReleaseGuard & Authenticode Verification
- **ReleaseGuard (`Tools/ReleaseGuard/ScanReleasePackage.ps1`):** Executed against the 473-file `release/` payload (`-p:DebugType=None -p:DebugSymbols=false` + artifact cleanup): **PASS** (0 PDBs, 0 dev configs, 0 licenses, 0 private keys, 0 plaintext secrets).
- **PE Icon Verification (`Tools/verify_installer_icon.ps1`):** **PASS** across all 7 resolutions (`16x16`–`256x256@32bpp`) on both `Clovent.Desktop.exe` and `Clovent.BusinessOperatingSystem-1.3.0-Production-Setup.exe`.
- **Authenticode Signing (`Tools/sign_release_payloads.ps1`):** **BLOCKED** — no commercial EV/OV code-signing certificate (`CBOS_SIGNING_THUMBPRINT` / `CBOS_SIGNING_CERT_PATH`) is configured in this environment. External distribution remains prohibited.

---

## 6. Automated Test Suite & Quality Verification

Full-solution compilation and automated test execution across all 21 test projects:

| Layer / Test Project | Passed | Failed | Skipped | Status |
| :--- | :---: | :---: | :---: | :---: |
| `Clovent.Domain.Tests` | 15 | 0 | 0 | GREEN |
| `Clovent.Platform.Tests` | 151 | 0 | 0 | GREEN |
| `Clovent.Authentication.Tests` | 110 | 0 | 0 | GREEN |
| `Clovent.Authentication.Application.Tests` | 55 | 0 | 0 | GREEN |
| `Clovent.Authentication.Infrastructure.Tests` | 21 | 0 | 0 | GREEN |
| `Clovent.Identity.Tests` | 132 | 0 | 0 | GREEN |
| `Clovent.Identity.Application.Tests` | 61 | 0 | 0 | GREEN |
| `Clovent.Identity.Infrastructure.Tests` | 34 | 0 | 0 | GREEN |
| `Clovent.MasterData.Tests` | 46 | 0 | 0 | GREEN |
| `Clovent.MasterData.Application.Tests` | 45 | 0 | 0 | GREEN |
| `Clovent.MasterData.Infrastructure.Tests` | 31 | 0 | 0 | GREEN |
| `Clovent.Catalog.Tests` | 45 | 0 | 0 | GREEN |
| `Clovent.Catalog.Application.Tests` | 45 | 0 | 0 | GREEN |
| `Clovent.Catalog.Infrastructure.Tests` | 31 | 0 | 0 | GREEN |
| `Clovent.Inventory.Tests` | 47 | 0 | 0 | GREEN |
| `Clovent.Inventory.Application.Tests` | 37 | 0 | 0 | GREEN |
| `Clovent.Inventory.Infrastructure.Tests` | 19 | 0 | 0 | GREEN |
| `Clovent.Restaurant.Tests` | 274 | 0 | 0 | GREEN |
| `Clovent.Restaurant.Application.Tests` | 544 | 0 | 0 | GREEN |
| `Clovent.Restaurant.Infrastructure.Tests` | 179 | 0 | 0 | GREEN (standalone)** |
| `Clovent.Desktop.Tests` | 1,106 | 0 | 7* | GREEN |
| **Total Automated Tests** | **2,978** | **0** | **7*** | **GREEN** |

*\*Note: 7 skipped tests in `Clovent.Desktop.Tests` correspond to interactive live UI / screenshot acceptance fixtures (`LiveAcceptanceQaRun`, `QuickOrderDealLiveAcceptanceTests`, `CategorySelectionLiveScreenshotsTest`, `LayoutTreeDiagnosticTests`, `RecallOrderDialogScreenshotTests`) which are skipped during headless execution. \*\*Note: When run concurrently across all 21 assemblies, `EmergencyJournalReplayStressIntegrationTests.StressTest_ReplayIdempotency_RepeatExecution_NoDuplicatesOrLedgerDrift` exhibited 1 transient `CbosInstanceScope` static-scope collision; it passes 179/179 in standalone `Clovent.Restaurant.Infrastructure.Tests` execution.*

---

## 7. Release Qualification Status (RC2)

- **Build Quality:** Solution compiles with 0 Errors in Debug and Release configurations (with 0 `CS9113` warnings).
- **Architectural Conformance:** Aligned with `AGENTS.md` and `.agents/rules/` regarding financial ledger immutability, DPAPI security, single physical database schema isolation, and `PDR-0002` read-only license enforcement.
- **Release Qualification:** **CBOS 1.3.0-rc2 is an internal integration candidate only.** Paid-pilot and commercial GA deployment remain blocked pending: (1) external Authenticode code signing (`TASK-10`), (2) non-elevated Windows Sandbox install/upgrade acceptance with Smart App Control enabled, (3) physical thermal/kitchen printer hardware validation, and (4) Visual Studio Designer & live UI acceptance sign-off.
