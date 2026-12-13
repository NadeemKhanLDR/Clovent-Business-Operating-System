# CBOS 1.2.3 Implementation Handoff & Hardening Specification

| Attribute | Details |
| :--- | :--- |
| **Milestone Target** | CBOS 1.2.3 — Controlled Attended Single-Terminal Pilot |
| **Preceding Baseline** | CBOS 1.2.2 Frozen Internal Acceptance Baseline (`d9d38cbb17828fe771568ca5ab6abb036fe8798b`) |
| **Database Migration Invariant** | **STRICT ZERO DATABASE MIGRATIONS** |
| **Audience** | Implementation Leads, Engineering Agents, QA Engineers |
| **Status** | **ACCEPTED PLANNING BASELINE — IMPLEMENTATION AND RUNTIME VALIDATION PENDING** |
| **Classification** | **PUBLIC-SAFE** |

---

## Restaurant POS fixed controls in WinForms Designer

- RestaurantPosForm.InitializeComponent owns the header, customer row, order grid, payment selector, tender strip, keypad, and checkout buttons. The runtime uses the same controls and binds the existing order rows to the DevExpress grid. The category and product containers start empty. Live menu data, authorization, payment behavior, and status updates stay in the code-behind. Removed the preview overlay and its sample data.
- Debug and Release x64 built from the root solution with zero warnings or errors. The focused Desktop runs passed 67 cases covering both layout widths, the fixed control hierarchy, the empty design-time menu and grid, payment rules, Quick Orders, cart navigation, and the operations menu. Release was rechecked after Visual Studio saved the form.
- Visual Studio reopened the actual POS Designer and serialized the controls. After private sign-in, the Debug x64 process opened Restaurant POS on the existing development database. Its startup log recorded 17 menu variants and successful POS initialization. The Windows automation helper failed to start, so individual selection, the temporary Properties-window edit and restore, and visual inspection of the signed-in POS remain open. Installer work stays with Antigravity.

---

## Restaurant POS live header evidence

- The earlier signed-in session had ended. The root solution was relaunched from Visual Studio with the existing development configuration in Debug x64. The runtime log confirmed Restaurant POS initialized successfully after sign-in and later closed during sign-out.
- The user reported that both headers were readable with no order selected. The image is awaiting reattachment and has not been inspected. Capture scale is unverified. Windows reported 240 DPI (250%) as the workstation setting at the earlier inspection.
- Visual confirmation remains open at 100% and 250% for the no-order state, the full order number, Open status, Cancel Order, Table, Order #, and Ordered Items. The narrow-width check must show the full order number on its second line with the grid clear below it.
- The Windows capture helper failed to start. No order changes or source code changes were made during this verification.

---

## Main solution architecture cleanup — 7 December 2026

- The root Clovent.BusinessOperatingSystem.slnx is the only solution present in the checkout. Debug and Release each built all 42 projects with zero warnings and zero errors. All 42 project assemblies in each configuration were AMD64.
- Retired the standalone Clovent.Desktop.UiQa runner, its generated output and the tracked qa/runtime_layout/app_build_identity.txt. No QA launcher file was present to remove. Historical review documents are marked as snapshots. The original Obsidian vault was absent from this checkout. Project documentation remains under docs.
- Carried the useful nonzero-control and footer-overlap checks into ProductEditFormLayoutTests. The checks exposed a pre-existing designer regression. Product Edit instantiated its fields without parenting them to the inherited table. Restored the eight row assignments and kept the existing labels, values and styling.
- Desktop SmartPosLayoutTelemetry uses %LOCALAPPDATA%/Clovent/Clovent.BusinessOperatingSystem/Logs. Test-host output uses the per-process temporary directory. Visual Studio Debug x64 reached Sign in, refreshed the local identity file for that process and left the tracked working-tree diff identical to its pre-launch state. Read-only SQL confirmed 2 users, 89 orders, matching customer balances and 38 recorded migrations across the existing six schemas.
- Inventory explicitly declares the Catalog and Master Data domain contracts it uses. Restaurant Application explicitly declares the peer domain/application references it already uses. SolutionArchitectureTests enforce the reviewed project reference sets, the four permitted Restaurant Application Platform namespaces and the root solution inventory. See [Project structure](../development/project-structure.md).
- Moved the Restaurant POS right-panel construction into RestaurantPosForm.RightPanel.cs. The existing designer, bindings and payment handlers still own their original responsibilities. Existing two-width tests covered the customer picker, + New, tender spacing and menu cards. The focused Desktop run passed 42 tests and skipped four release test entries by default. The Inventory domain and application runs passed 53 tests.
- Antigravity can select Category=ReleaseTooling with CBOS_RUN_RELEASE_TOOLING_TESTS=1. The opt-in verification reported 11 cases blocked on missing ReleaseGuard scripts or a compiled provisioner. Installer generation, signing, Windows Sandbox qualification and deployment remain paused.

Visual Studio opened RestaurantPosForm, MainForm and ProductEditForm in their WinForms Designer views. Designer rendering and the signed-in POS right panel still need attended visual verification. The normal development build is at Sign in for private credentials. Resume with the customer picker, + New and tender spacing in the live POS.

---

## Development database upgrade preparation — 6 December 2026

The Debug x64 Desktop migration inventory matches all 37 applied migrations across the six contexts in localhost / Clovent_BusinessOperatingSystem. The only pending migration is 20261205101357_AddDeliveryPackingAndCollectionReconciliation. Its forward operations add nullable delivery packing, collection attempt ID and day-close collection total columns plus a filtered unique index on non-null collection attempt IDs. The migration has no data backfill.

The pre-upgrade baseline contains 2 users, 89 orders, 9 customers and 17 customer ledger rows. A SHA-256 fingerprint of customer IDs and their opening and outstanding balances was captured for the post-upgrade check. The 9 customer and 17 ledger company assignments await separately approved mapping.

The existing CBOS DatabaseBackupService created Clovent_BusinessOperatingSystem_backup_20261206_190356.bak in the localhost SQL Server instance's default Backup directory. It is a copy-only backup with checksums. CBOS confirmed the database name and backed-up size of 20,014,080 bytes in its verification results. A separate verification through the same service passed RESTORE VERIFYONLY.

While the prepared Visual Studio session was open, the update proceeded outside the agent's input. The agent did not submit the update prompt. SQL Server records a second copy-only, checksummed backup, Clovent_BusinessOperatingSystem_backup_20261206_190416.bak. Independent verification through the CBOS service passed RESTORE VERIFYONLY and identified the same database and backed-up size.

Read-only checks confirmed the new migration history row, the three nullable columns, and the filtered unique index. The 2 users, 89 orders and the opening and outstanding balance fingerprint match the pre-upgrade baseline. The 9 customer and 17 ledger ownership assignments remain pending.

The root solution was relaunched through Visual Studio in Debug x64 and the canonical Desktop executable reached **Sign in - Clovent Business Operating System**. The form is open for private credentials. Installer, signing and deployment remain paused.

---

## Customer-company ownership reconciliation — 6 December 2026

| Restored Restaurant migration | Source commit |
| --- | --- |
| 20261111220000_AddCustomerCompanyOwnership | 45a2b8d |
| 20261112010000_PreventCompanyOwnershipReassignment | 658b263 |

Both migration sources and their designer files match the original commits. The Restaurant model and snapshot now include the company columns, indexes and trigger mappings. The pending delivery packing and collection migration keeps its original schema operations and includes the restored ownership model in its target snapshot. EF orders customer and opening-ledger inserts within one save. SQL Server enforces the composite ownership foreign key.

Desktop resolves company and optional branch from the authenticated user's saved assignment. That scope covers customer and ledger access, payment and collection authorization, and offline replay. The reconciliation preserves collection attempt identity, day-close totals, delivery packing and service-item replay behavior. An operator without the journal's scope leaves the transaction pending for authorized replay.

| Check | Result |
| --- | --- |
| Root solution builds | Debug x64 and Release x64 each completed with 0 warnings and 0 errors. |
| Focused Release x64 tests | 18 Restaurant application tests passed, including credit sales, payment retries, receivables and denied-then-authorized replay. Five disposable SQL Server LocalDB tests passed, covering migration discovery, scoped reads and writes, the reassignment trigger, the PKR 180 / PKR 60 collection retry and persisted journal replay. |
| Existing development database | Read-only comparison across all six contexts found 37 applied migrations recognized by the Debug assemblies and no unknown IDs. Ownership columns and indexes were present and all five ownership triggers were enabled. The database retained 2 users and 89 orders. |
| Visual Studio startup | The root solution started Clovent.Desktop in Debug x64. The app reached **Database Update Required** before Sign in. The upgrade prompt was left open and no upgrade was accepted. |

The remaining startup blocker is 20261205101357_AddDeliveryPackingAndCollectionReconciliation, the only pending migration on the development database. A separate authorized upgrade with a verified backup is required before continuing to Sign in. Read-only inspection also found 9 customers and 17 ledger rows with no company assignment. Existing ownership protections leave those historical rows outside company-scoped views until an approved mapping is available. Installer, signing and deployment remain paused.

---

## Visual Studio startup compatibility follow-up — 5 December 2026

The canonical solution now includes the support-script execution audit migration and the inventory recipes migration with their model and persistence changes. Debug x64 and Release x64 each built with zero warnings and zero errors. All 49 focused MasterData and Inventory infrastructure tests passed.

Visual Studio launched the rebuilt Desktop application in Debug x64. The application reached Software Update Required before sign-in. Read-only SQL still returned 2 users and 89 orders. No database migration was applied during this check.

The next development task is to reconcile AddCustomerCompanyOwnership and PreventCompanyOwnershipReassignment with the current Restaurant payment, receivables and offline replay changes. Verify the company-scoped reads, financial commands and replay before rerunning startup. The local Delivery Packing and Collection Reconciliation migration is still pending on the development database.

---


## MainForm ribbon in the Designer and development database check — 5 December 2026

The fixed Back Office ribbon lives in MainForm.Designer.cs. It contains seven pages, all 51 registered navigation actions, and the fixed session, appearance and system actions. MainForm.Ribbon.cs binds the designer controls to the existing handlers. MainForm.Designer.cs loads the existing SVGs from MainForm.resx so all seven tab icons and 62 action icons are available when opening MainForm in the WinForms Designer. Navigation visibility starts closed and is populated through the existing permission evaluation. Recent company and branch entries and the notification count still come from the active session.

Debug and Release builds of the root solution completed with 0 warnings and 0 errors. The Desktop test filter for MainFormLayoutTests and Navigation passed 93 tests in each configuration. The layout regression constructs the design-time form and compares the page, group, key and caption of every registered navigation action. The runtime assertions cover page icons, session caption and initial hidden navigation state. An actual Visual Studio Designer reopening is pending. The Windows automation tool returned "failed to write kernel assets: The system cannot find the path specified. (os error 3)" after reset and retry.

The startup warning is still blocked on schema reconciliation. Read-only SQL confirmed the same four extra migrations in localhost / Clovent_BusinessOperatingSystem and returned 2 users and 89 orders. The main branch and integration/cbos-baseline-20261128 are divergent. The latter includes the customer-ownership migration and matching application enforcement in 45a2b8d and 658b263, and the recipe migration and EF persistence in d38c679. Carry over and verify the corresponding model, authorization and persistence changes before using this database from the main branch. The compatibility guard and database were left intact.

---

## Root Visual Studio solution and development startup — 5 December 2026

The canonical solution is now **D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx**. Visual Studio loaded all 42 projects. The old folder and temporary restaurant launcher were removed. The former folder's Visual Studio state was preserved in the repository's existing hidden .vs directory. The isolated-test database and historical test evidence were preserved. Ordinary Visual Studio development continues through the existing Clovent Desktop (Development) launch target. Optional development data seeds and samples are disabled in its configuration to protect the configured database and existing accounts.

| Check | Result |
| --- | --- |
| LoginForm designer | Opened and rendered in Visual Studio. Existing layout edits were preserved. |
| Back Office MainForm designer | Opened and rendered the fixed shell. DevExpress displayed its DocumentManager placeholder in the workspace. Ribbon content and navigation are assembled at runtime. |
| ProductEditForm designer | Opened and rendered the field rows, the Tax-inclusive pricing checkbox below Tax Rate, and the separate OK and Cancel footer. |
| Normal Desktop launch | Ctrl+F5 launched D:/CBOS/Repository/src/Clovent.Desktop/bin/Debug/net10.0-windows/Clovent.Desktop.exe and reached Software Update Required with Database Newer Than Application. The Desktop DLL SHA-256 was 0F2FF127C87E481956D32B12315FD545E8D348DC68A17BEDEAC9C45EE695D17A. |
| Signed-in layout and restaurant checks | Open. The startup guard blocked Sign in, so live scaling at 100% and the usual workstation setting and the five restaurant workflows remain pending. |

The normal launch used the saved commissioning marker and SQL configuration for localhost / Clovent_BusinessOperatingSystem. Read-only SQL confirmed 2 users and 89 orders before and after the launch. The database already records these migrations absent from this checkout:

- MasterData 20261017170000_AddSupportScriptExecutionAudit
- Inventory 20261128180000_AddRecipesTable
- Restaurant 20261111220000_AddCustomerCompanyOwnership
- Restaurant 20261112010000_PreventCompanyOwnershipReassignment

The checkout also has the unapplied Restaurant migration 20261205101357_AddDeliveryPackingAndCollectionReconciliation. The compatibility guard stopped startup before any migration or test transaction was run. The next engineering task is to reconcile the existing migration lineage with the matching application and persistence changes, including customer company ownership, before applying any pending migration to this database.

From the repository root, both dotnet build Clovent.BusinessOperatingSystem.slnx -c Debug --no-restore and the same Release build completed with 0 warnings and 0 errors using standard project output directories. The Release solution test run with --no-build --no-restore filtered to MainFormLayoutTests, ProductEditFormLayoutTests, DeliveryDetailsDialogLayoutTests, ResaleUnitProfitTests, PosPaymentRulesTests and UniversalPosSearch. It passed 58 tests (49 Desktop and 9 Restaurant application). Installer, signing, and deployment remain paused.

---

## Reusable isolated Desktop commissioning — 5 December 2026

This historical session used the retired restaurant-check launcher. Its database and evidence were preserved. Current development uses the root solution and the existing development database.

This relaunch uses `(localdb)/CBOSTask08Main` and the existing `CBOS_Task08_14b6fb2ec8654cf28aa16feaf41875ed` catalog. It keeps the commissioning marker, POS settings, cache and journal under `%LOCALAPPDATA%/Clovent/DesktopAcceptance/CBOS_Task08_14b6fb2ec8654cf28aa16feaf41875ed`. The previous temporary profile was preserved. The launcher does not invoke the database preparation command. Debug startup validates the stored connection against the isolated catalog and keeps the existing settings file. The settings SHA-256 was unchanged across the persistent launch and the database stayed at zero users, zero orders and zero payments.

The launcher opened First-Run Commissioning in PID `38832` with Desktop DLL SHA-256 `D2C025C2B324C89982AF14DC0A3FBF8E1186D49903643B363AABD1DD3E64603E`. The wizard was subsequently reopened through the Windows desktop shell as PID 21816 on the same persistent profile. The Windows automation helper still returned the window-owner mismatch, so it could not advance the wizard to the password page. Resume in the visible wizard, keep the prefilled isolated connection, and enter the test administrator credentials privately at **Step 5 of 8: First Administrator Account**. Then complete commissioning. Before starting transactions, close and reopen via the same launcher, confirm that Sign in appears and that the commissioning marker and existing test users are still present. Desktop has yet to complete that commissioned restart check.

| Check | Signed-in Desktop status |
| --- | --- |
| Credit sale and collection | **Open.** With the synthetic cashier signed into POS and an active shift, collect PKR 60 against a PKR 180 credit sale and check PKR 120 due and one day-close collection. |
| Delivery packing | **Open.** Save Yes, reopen and save No, and confirm the unchanged delivery fee. |
| Offline Food Heating | **Open.** Confirm the isolated branch's configured service price and tax, then capture offline and recovered receipts and check for zero service stock movements. |
| Resale profit | **Open.** Use an authorized Back Office account to verify PKR 20 gross profit per unit on Prices. |
| Availability toggle | **Open.** Mark a synthetic variant sold out and available in Back Office, then verify search and item selection in online POS and after refreshing and reopening the protected cache. |

Use a cashier with POS credit-sale and Customer Receivables permissions and a Back Office account with access to Prices and Menu Items. The canonical Debug solution built with zero warnings or errors. Eighteen focused tests passed (13 Desktop commissioning, configuration and display checks and five disposable SQL Server and protected cache checks). No signed-in Desktop workflow passed in this session. Installer, signing and deployment remain paused.

---

## Signed-in restaurant workflow follow-up — 5 December 2026

The isolated profile `CBOS_Task08_14b6fb2ec8654cf28aa16feaf41875ed` on `(localdb)/CBOSTask08Main` contains the expected Restaurant migration `20261205101357_AddDeliveryPackingAndCollectionReconciliation`. The Desktop opened First-Run Commissioning. A read-only recheck found no commissioning marker, zero users, zero sales and zero payments. The Food Heating item is absent from this catalog. No signed-in sale, collection, delivery update, pricing edit or availability toggle was performed.

| Check | Attended state | Independent evidence |
| --- | --- | --- |
| PKR 180 credit sale, PKR 60 collection and day close | Open. Needs a cashier with POS credit and receivables permissions. | Disposable SQL Server returned PKR 120 outstanding and recorded one collection in the day close. |
| Delivery Packing Yes → No with the same fee | Open. Needs a POS or Running Orders session with delivery edit access. | The dialog and disposable SQL tests preserved the original delivery fee and both packing choices. |
| Configured Food Heating offline receipt and stock | Open. Needs the item and a configured price and tax profile in the commissioned isolated branch. | A synthetic mixed sale preserved Food Heating on the recovered receipt and deducted stock only for the physical item. |
| Purchased resale gross profit and online/cached availability | Open. Needs Back Office Prices and Menu Items access as well as POS. | The example yielded PKR 20 per unit. The protected cache tests checked sold out, inactive parent, and restored availability. |

**Availability correction.** The regression reproduced that cached search returned a variant with an inactive parent product. The offline shared add path also accepted a raw cached variant that was ineligible for sale, and online universal search did not filter the sold-out flag. The cached grid and offline item entry now share the same eligibility check. The offline save uses the sellable cache record's price and tax. Online search filters ineligible results and the POS rechecks cached search results against its loaded catalog. The unfiltered cache record remains available to existing lookups.

The canonical Debug and Release solutions built with zero warnings and errors. The corrected Debug Desktop was left at First-Run Commissioning (PID 55748, loaded Desktop DLL SHA-256 36FAFB8EAFA5D88E0208763544E0C9A7A7E4A71D058EA779146B677DD11604F6). The focused Release run passed 53 tests (23 Desktop, 18 Restaurant application, 11 Restaurant infrastructure and one Restaurant domain). The SQL and protected-cache TRX is `tests/Clovent.Restaurant.Infrastructure.Tests/TestResults/signed-workflow-checks_net10.0_20261205183049.trx`. The existing 282 tracked Tools deletions were preserved. Installer, signing and deployment remain paused.

**Resume.** Finish First-Run Commissioning on the prefilled isolated catalog, entering credentials privately. For POS, use a synthetic cashier with `feature.pos.creditsale`, `menu.customerreceivables` and `feature.customerreceivables.view`. For the remaining Back Office checks, use an authorized account for Prices and Menu Items.

---

## Restaurant workflow acceptance and prior-schema rehearsal — 5 December 2026

**Migration rehearsal passed.** Used the existing isolated previous Desktop catalog `CBOS_Task08_b78c789b5eb342799038a2254e1efd9a` on `(localdb)/CBOSTask08Main`. Its latest Restaurant migration was `20261011140500_AddQuickBooksSyncMapsAndSyncAuditTables`. A checksum-verified, copy-only backup was restored as `CBOS_WorkflowPrior_ac2e8032a22b`. Two synthetic orders, a customer and a delivery charge were added only to that copy. A second checksum-verified backup was restored as `CBOS_WorkflowUpgrade_ac2e8032a22b`, and only that catalog received `20261205101357_AddDeliveryPackingAndCollectionReconciliation`.

The before/after comparison checked every prior column in both directions. All two orders, three customers and one delivery charge matched. The delivery fee remained PKR 100, the take-away fee remained zero, and the synthetic customer retained PKR 180 opening balance and PKR 120 outstanding. Existing orders kept null packing and the new filtered unique collection index was present. The original prior catalog was preserved. The seeded prior fixture had zero ledger rows. Backups, the SHA-256 manifest, EF migration output and SQL comparison are in `tests/Clovent.Restaurant.Infrastructure.Tests/TestResults/workflow-upgrade-ac2e8032a22b/`.

**Attended Desktop gate.** The canonical Debug executable `D:/CBOS/Repository/src/Clovent.Desktop/bin/Debug/net10.0-windows/Clovent.Desktop.exe` opened First-Run Commissioning as PID `24728`, with loaded Desktop DLL SHA-256 `817729B8FC06932FD780C94E572B4E62FDD6CE6223566C825B9CC7F75618139C`. The independent profile `CBOS_Task08_14b6fb2ec8654cf28aa16feaf41875ed` on `(localdb)/CBOSTask08Main` passed the application's schema validator. It had zero users and no configured Food Heating item. The Windows automation helper returned a window-owner error even though the setup window was visible. Private commissioning and intended cashier-role sign-in are still needed.

| Desktop check | Live status and next evidence |
| --- | --- |
| PKR 180 credit sale and PKR 60 collection | **Blocked at commissioning.** After a cashier with receivables permissions signs in, use a synthetic customer and confirm PKR 120 still due and one collection at day close. The prior automated SQL test already verified this scenario. |
| PKR 20 unit gross profit | **Blocked at commissioning.** In Back Office Prices, enter synthetic PKR 160 cost and PKR 180 selling prices on a purchased resale variant and verify the unit profit display. |
| Delivery Packing Yes → No | **Blocked at commissioning.** Verify the reopened form and Running Orders show the choice, with the original fee preserved. Existing dialog and disposable SQL tests cover the saved values. |
| Food Heating offline and replay | **Blocked at commissioning.** Confirm the branch item name, configured selling price and tax profile first. Photograph the original and recovered receipts and compare the service variant's stock and movement counts. |
| Sold out and available again | **Blocked at commissioning.** Toggle a fixture variant in Menu Items, check online POS, refresh the operational cache online and then verify the same result during a controlled database outage. Repeat after marking it available. |

**Independent check passed.** The Release solution run passed all ten focused tests (six Desktop rule/display checks and four disposable SQL Server workflows). The new Food Heating case reopened the real encrypted journal store with a fresh instance. The recovered receipt contained the synthetic PKR 30 service with 5% tax (PKR 1.50). After retry there was one sale, one payment, and one inventory issue for the physical item. The service stock stayed at eight with zero service movements even though the fixture deliberately included a legacy stock row. This used synthetic pricing and tax data outside the signed-in Desktop and did not establish the intended branch's configuration. The SQL TRX is `tests/Clovent.Restaurant.Infrastructure.Tests/TestResults/workflow-attended-preflight_net10.0_20261205181817.trx`.

**Resume.** Finish First-Run Commissioning on the prefilled isolated catalog, enter the synthetic administrator credential privately, then use the intended cashier role in Restaurant POS. Installer, signing and deployment remain paused.

---

## Restaurant workflow audit — 5 December 2026

Main checkout `fix/refund-allocation-and-ui-acceptance` at `956e350`, with reviewable working-tree changes. The canonical solution is `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx`. The previous TASK-04 and TASK-08 edits and the existing deletions under `Tools/` were preserved.

| Workflow | Audit before change | Change and verification |
| --- | --- | --- |
| Customer credit and collections | **Partial.** POS On Account checkout used `RecordPaymentCommand` to create the tender and debit the selected customer's ledger. Back Office Customer Receivables → Receive Payment and Bulk Collections used the collection handler and FIFO allocations. The single path omitted the shift, bulk could select another cashier's shift, collection retries had no durable attempt identity, and business-day close had no collection total. | POS → Operations → Customer Collections opens the existing receivables screen for users with its menu and view permissions. Cash collections use the signed-in cashier's open shift. Single and bulk submissions reuse attempt IDs on retry, and a filtered unique index protects the ledger. The close snapshots shift-linked collections separately from sales. The disposable SQL Server regression recorded a PKR 180 credit sale and PKR 60 cash collection, retried the same key after a fresh scope and after shift close, rejected different amount and customer payloads, and reconciled PKR 120 remaining, one collection and allocation, PKR 110 expected drawer cash including the PKR 50 float, and PKR 60 recorded at day close. |
| Purchased items for resale | **Partial.** Back Office → Masters → Product Catalog → Prices already saved Cost and Selling entries for the selected variant through the existing price commands. Sales reports showed historical gross profit, while the Prices screen lacked a current per-unit figure. | Prices displays the current selling price minus purchase cost for `PurchasedResale` products, pairing effective active prices in the same currency. The PKR 160 cost and PKR 180 selling example gave PKR 20 per unit. Tests exclude unmatched currencies and prepared and service items. No recipe calculation was added. |
| Delivery packing | **Missing.** POS delivery creation and Running Orders status changes persisted delivery details and fees without a packing field. | Delivery Details now offers Packing Yes or No. Running Orders → Edit Delivery reopens it and shows the recorded choice in the list. SQL Server verified Yes, preserved it across a status-only save, saved No after reopening, and retained the single PKR 100 delivery charge. The dialog tests also verified a saved zero fee stays zero. Older orders keep an unrecorded choice until edited. |
| Salan Garam service | **Working for configured online service items, partial for offline replay.** The existing catalog supports `Service` and the Food Heating example. POS uses the configured selling price and existing tax rules. Normal completion skips stock for service variants. Emergency replay included service lines in inventory posting. | Replay now keeps service lines in the receipt and excludes them from inventory posting. Regression coverage exercised both service and purchased resale lines. The demo Food Heating price is not a branch pricing approval. Confirm the intended branch's name, current selling price and tax profile before charging for the service. |
| Today's POS availability | **Partial.** Back Office → Menu Items → Mark Available / Mark Sold Out already persisted variant availability independently of activation. POS showed unavailable tiles and the add-line command lacked a final eligibility guard. | Online and cached POS menus include only active products with active, available variants. The order-line command also rejects unavailable items at save. Tests cover both activation levels and the availability flag. The existing catalog-wide flags persist until staff change them. History and Back Office catalog records remain available. |

**Persistence.** Migration `20261205101357_AddDeliveryPackingAndCollectionReconciliation` adds nullable packing, collection attempt and day-close collection fields and a filtered unique attempt index. Existing ledger and historical close records keep their prior data. The customer's existing balance is an optimistic concurrency token so competing balance writes cannot silently overwrite each other. The migration was used only in disposable SQL Server tests and was never applied to a regular database. Installer, signing and deployment were paused.

**Verification.** Debug and Release builds reported zero warnings and errors using the canonical solution. EF reported no pending model changes. The final focused run passed 90 tests (41 Desktop, 36 Restaurant application, 9 Restaurant infrastructure and 4 Catalog application), with zero failures or skips. Desktop and SQL Server TRX files are in their existing project TestResults folders with the prefix restaurant-workflow-audit. The LocalDB tests exercised the real order, collection, shift, day-close and inventory persistence seams on disposable data.

**Remaining acceptance.** Attended cashier and Back Office checks are open. The persisted retry is verified when the same attempt ID is used. The screens retain a pending attempt during the open collection workflow. Collections taken without a shift are visible in the account ledger and are outside shift-based business-day close. The availability switch is an operator-controlled sell-out flag, with no scheduled branch-specific reset. Next, sign in to the isolated Desktop with the relevant role and verify the five normal screen paths, including the branch's Food Heating configuration.

---

## TASK-08 main Desktop isolation and SQL Server replay — 5 December 2026

The main repository is `fix/refund-allocation-and-ui-acceptance` at `956e350` with working-tree changes. The canonical solution is `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx`. Debug and Release built with zero warnings and errors.

**Isolated Desktop preparation passed.** The main Debug executable `D:/CBOS/Repository/src/Clovent.Desktop/bin/Debug/net10.0-windows/Clovent.Desktop.exe` opened First-Run Commissioning as PID `67100`. Its loaded Desktop DLL SHA-256 was `0D990E848F179237F39229431C830A4AEB3B21F1F27507BC896B027840B09E09`. The test profile is opt-in and compiled only in Debug. It confines the database and commissioning configuration, POS preferences, cache, encrypted journal, checkpoints and print settings to the named temporary profile. The normal wizard, schema validator, authentication and licensing still run.

The actual Desktop provisioner prepared `CBOS_Task08_b78c789b5eb342799038a2254e1efd9a` on the new private instance `(localdb)/CBOSTask08Main`. Its schema validator returned **Compatible**, and read-only SQL confirmed all six migration histories with zero orders, payments, inventory transactions, stock rows and users before commissioning. Existing catalogs and the Clovent shortcut were preserved.

**Resume the attended Desktop check.** On the open First-Run Commissioning screen, continue with the prefilled LocalDB instance and disposable catalog, test the connection, and apply the existing migrations step. Use synthetic business details. On the Administrator step, create `qa.cashier08` and enter the password privately. Finish commissioning, sign in and open Restaurant POS. Confirm the demo item and its exact opening quantity before attempting a sale. The test profile enables development catalog and restaurant data and leaves development user seeding off.

The isolated launch profile was retired when normal Visual Studio development resumed. The earlier isolated database and evidence were preserved.

Use the dedicated catalog to exercise a SQL outage while leaving the workstation's network and other databases alone. Capture the offline receipt and pending entry, then close the Desktop before restoring the catalog and reopening with the same profile. The ordinary Desktop sign-in requires SQL to be reachable. Before manually triggering **Operations Health → Replay Journal**, confirm the entry survived the restart and the fixture is still absent from SQL Server. Retry replay and compare the visible receipts and three persisted counts.

**Automated real SQL Server replay passed.** The new `Task08_PersistedJournalReplay_RecoversReceiptAndPostsSalePaymentAndStockOnce` regression used a separate disposable SQL Server catalog. It reopened the encrypted journal, checked the recovered receipt timestamp, cashier, terminal, local receipt reference, item details, total and payment, then retried a pending journal record and applied the InventoryPosting payload twice. SQL Server held one order, one payment, and one inventory issue. Stock moved from 10 to 9. The earlier fresh schema and six SQL Server transaction checks passed as well. The final continuity, SQL Server, and Product layout run passed 44 tests without failures or skips. The live Desktop sale, visible receipt comparison, and Desktop replay remain open pending private commissioning and sign-in.

**Product acceptance.** No live Edit or New screenshots at 100% and 250% were received. The saved taskbar shortcut launch passed previously. A physical taskbar-button launch remains a separate open check. Next, finish private commissioning and carry out the isolated Desktop sale and replay. Installer, signing, and deployment are paused.

---

## TASK-08 Desktop preflight and TASK-04 settlement follow-up — 5 December 2026

The main checkout is `fix/refund-allocation-and-ui-acceptance` at `956e350`. TASK-04 changes are in the working tree. All builds and tests used `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx` and the existing project output locations. The 282 tracked deletions under `Tools/` were preserved.

**Product layout and launch.** Live Edit and New screenshots at 100% and 250% are pending. The prior isolated layout evidence remains available. The existing taskbar shortcut file passed its shell launch check in the previous session. A physical taskbar-button launch is a separate open check. After closing CBOS normally, click the pinned Clovent icon, wait for Sign in, and record the new executable, Desktop DLL SHA-256, and SQL session catalog.

**TASK-08 Desktop replay remains open.** Read-only SQL Server queries verified the historical `CBOS_QA_08_2601` catalog on `(localdb)/CBOS08QA2601` still exists. It contains zero `Restaurant.Orders`, zero `Restaurant.Payments`, and zero `Inventory.InventoryTransactions`. It also contains four applied migration IDs absent from the main source: `20261017170000_AddSupportScriptExecutionAudit`, `20261111220000_AddCustomerCompanyOwnership`, `20261112010000_PreventCompanyOwnershipReassignment`, and `20261128180000_AddRecipesTable`. The main executable also lacks per-launch database and continuity storage isolation. Starting it for this walkthrough would require a main-schema disposable SQL Server catalog and a Desktop launch profile with isolated configuration, cache and journal paths. The historical instance and regular database settings were preserved. No live sale or SQL posting was attempted against the historical QA catalog.

Once a compatible isolated Desktop launch is available, verify the new process's SQL catalog and the fixture's opening stock, then have the cashier sign in privately. Record one synthetic cash sale while disconnected and capture the original receipt. Close and restart CBOS with networking still disconnected, reconnect and retry replay. Compare sale-time receipt details and query the fixture for one order, one payment, and one inventory transaction, including the expected stock quantity delta.

**TASK-04 Desktop settlement.** The regression reproduced four invalid balances treated as paid: `0.004`, `0.005`, `-0.004`, and `-0.01`. The Desktop now completes only at an exact zero balance. A positive balance routes the cashier to payment and a negative balance shows an overpayment warning and blocks completion. Both payment auto-completion entry points use the same rule. The application payment validation tolerance and paid-order void policy were outside this change.

Canonical Debug and Release builds each reported zero warnings and zero errors. The focused settlement, order, payment and continuity run passed 82 tests with no failures or skips. Six additional Desktop continuity coordinator tests and six SQL Server TASK-17 checks against separate disposable catalogs passed, including duplicate payment keys and duplicate inventory deductions. These component checks leave the attended TASK-08 receipt and replay acceptance open.

**Next engineering task.** Establish a process-scoped isolated launch for the main Desktop and a disposable SQL Server catalog that matches the main schema, then run the attended TASK-08 sequence. The live Product screenshots and physical taskbar launch can be checked independently.

---

## Product acceptance and Desktop test triage follow-up — 5 December 2026

**Live Product layout remains open.** This follow-up received no live screenshots of Edit Product and New Product at 100% and the usual 250%. The prior isolated previews and tests cover the spacing, checkbox below Tax Rate, read-only Edit SKU, and access to OK and Cancel. No product was saved.

**Stored taskbar shortcut launch verified.** CBOS PID `26952` closed normally. Opening the existing Windows taskbar file `C:/Users/NexGen/AppData/Roaming/Microsoft/Internet Explorer/Quick Launch/User Pinned/TaskBar/Clovent.lnk` through the shell started PID `21864` and reached **Sign in - Clovent Business Operating System**. It mapped the corrected `win-x64/Clovent.Desktop.dll` with SHA-256 `F53FD72FE43406B5A13E1E35CAF4D8A8155C60D9A934F30C39C0590C48784300`. A read-only SQL Server session query against `localhost` returned PID `21864` in `Clovent_BusinessOperatingSystem`. The existing pin was kept. The test opened the exact pinned shortcut file from the shell.

**Desktop failure diagnosis.** On branch `fix/refund-allocation-and-ui-acceptance` at `956e350`, the filtered rerun through `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx` reproduced 11 failures, all before the test behavior could execute. The previous broader Desktop run remains 924 passed, 7 skipped and 11 failed out of 942. The separate Product dialog and outbox lifecycle rerun passed 8 of 8.

| Failing tests | Count | Dependency missing in this checkout |
| --- | ---: | --- |
| `DatabaseCommissioningTests.ProvisionerCli_InvalidArguments_FailsBeforeSideEffectsWithExitCode64` (all eight inputs) and `ReleaseGuardAndProvisionerTests.ProvisionerCli_UpgradeFlag_ParsesAndRejectsVerifyOnlyCombination` | 9 | `D:/CBOS/Repository/installer/Clovent.Installer.Provisioner/bin/Release/net10.0-windows/win-x64/Clovent.Installer.Provisioner.dll`. The Debug equivalent was also absent and `CBOS_TEST_PROVISIONER_ASSEMBLY` was unset. |
| `ReleaseGuardAndProvisionerTests.ReleaseGuard_ScanReleasePackage_PassesCleanPackage_AndDetectsViolations` | 1 | `D:/CBOS/Repository/Tools/ReleaseGuard/ScanReleasePackage.ps1` |
| `ReleaseGuardAndProvisionerTests.SignReleaseArtifacts_RequireSigningWithoutCert_FailsWithExitCode1` | 1 | `D:/CBOS/Repository/Tools/ReleaseGuard/SignReleaseArtifacts.ps1` |

The reorganization commit `b805495` moved the provisioner source from `Tools/Clovent.Installer.Provisioner` to `installer/Clovent.Installer.Provisioner` and updated the test lookup to use the new location. The source still exists and the canonical solution does not build that project. The two ReleaseGuard paths are still tracked at HEAD and were untouched by the reorganization. The latest commit affecting that directory was `fb53514`. Both scripts show unstaged deletion. No replacement paths were found, so no test references were changed.

Git lists 282 unstaged tracked deletions under `Tools/`. They comprise `AcceptanceViewRunner` (2), `Clovent.CLI` (152), `InnoSetup` (120), `LicenseIssuer` (3), `PowerShell` (1), `ReleaseGuard` (2), and `ScreenCaptureUtil` (2). These deletions were preserved. No installer or signing output was produced.

**Next application check.** Finish the live Product dialog review with both scaling settings, then run TASK-08's attended Desktop replay on isolated SQL Server.

---

## Product dialog workstation verification — 5 December 2026

The Product dialog changes are in the main checkout at `f533b13` with working-tree edits. At the workstation's 250% scale, the old dialog could fit a 70-pixel DevExpress editor into a 58-pixel row. The revised dialog measures the editors after the skin, display scaling, and stored window size are applied. It expands field rows individually and reserves space for the checkbox and button footer. The main solution DLL passed isolated WXI render checks for Edit and New at 100% and 250%. The compatibility DLL passed both modes in the isolated 250% checks. The four focused Desktop layout tests passed again. Screenshots and measurements are in `outputs/CBOS-Product-Layout-Verification.md` in the Codex session workspace.

The open compatibility process (PID `26952`) loaded `Clovent.Desktop.dll` with SHA-256 `F53FD72FE43406B5A13E1E35CAF4D8A8155C60D9A934F30C39C0590C48784300`. SQL Server reported its session in `localhost/Clovent_BusinessOperatingSystem`. The application log recorded successful Back Office initialization on 5 December at 14:06:36 local time. This compatibility build contains the main-checkout Product dialog change and supports the migrations recorded in the workstation catalog.

The executable is `C:/Users/NexGen/Documents/Codex/2026-12-02/help-me-prepare-clovent-business-operating/work/cbos-exact-settlement/src/Clovent.Desktop/bin/Release/net10.0-windows/win-x64/Clovent.Desktop.exe`. The existing `Clovent.lnk` taskbar shortcut file already targets this executable with no arguments. The attended Products check is open at both scales. Windows automation returned a window ownership error for handle `33951190`, resolving it to a retired temporary executable alias. No products were saved. After checking both dialogs in Back Office, close the app and click the existing pin. Confirm sign-in opens, then compare the newly loaded DLL hash and SQL session catalog. Taskbar launch verification remains open.

### TASK-07 — Drain started outbox handlers on cancellation

The main checkout already starts the outbox with the host. The new regression reproduced a separate shutdown issue: with four handlers occupied and a fifth job waiting for a slot, cancellation completed the batch before the four started handlers finished. The batch now awaits started tasks before releasing the concurrency limiter, including when it is canceled while waiting for a slot. The fifth handler did not start during the regression. The change and its regression are in the main working tree.

The canonical Debug and Release builds each reported zero warnings and zero errors. All eight focused Desktop tests passed, covering outbox registration, startup, shutdown and batch cancellation as well as four Product layout cases. The outbox lifecycle tests used an in-memory repository fake. All nine Restaurant outbox atomicity and recovery tests also passed on their disposable SQLite fixture. The broader Desktop suite reported 924 passed, 7 skipped and 11 failures in release and commissioning checks that require the absent compiled provisioner and `Tools/ReleaseGuard` scripts. By final status, Git showed 282 tracked deletions under `Tools/` outside this change. The next attended checks are the Product dialogs and pin launch, followed by TASK-08's isolated Desktop replay walkthrough.

---

## Main repository layout and verification — 3 December 2026

The layout change is commit `b805495` on `fix/refund-allocation-and-ui-acceptance`. The canonical solution is `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx`. The solution still contains 42 projects, including 21 test projects under `tests/`. Application projects remain in `src/`. Project documentation, backlog, and historical reports are under `docs/`. Open the existing Obsidian vault from `obsidian/`. Its notes, templates, images, settings and local workspace were moved together. The installer scripts, templates and provisioner source are under `installer/`. The separate CLI and vendor solutions remain under `Tools/`.

Static verification resolved 85 project references, found no duplicate canonical solution or broken links to moved tracked files, and parsed the four moved package scripts without executing them. The repository has no tracked CI workflow paths to update. Source-based Desktop checks now locate the canonical solution from their test source paths, including the table designer check that failed with external artifacts. Twenty previously recorded CS1591 warnings were fixed with XML documentation at the affected backup and diagnostics declarations. Compiler and analyzer settings were preserved.

Run these commands from the repository root to reproduce the build and suite. The provisioner build supplies the existing parser-only tests.

```powershell
$out = 'C:/CBOSBuild/Repository-Layout-20261203'
dotnet restore Clovent.BusinessOperatingSystem.slnx --artifacts-path "$out/verified"
dotnet build Clovent.BusinessOperatingSystem.slnx -c Debug --no-restore --artifacts-path "$out/verified"
dotnet build Clovent.BusinessOperatingSystem.slnx -c Release --no-restore --artifacts-path "$out/verified"
dotnet build installer/Clovent.Installer.Provisioner/Clovent.Installer.Provisioner.csproj -c Debug --artifacts-path "$out/provisioner"
$env:CBOS_TEST_PROVISIONER_ASSEMBLY = (Get-ChildItem "$out/provisioner/bin/Clovent.Installer.Provisioner" -Filter Clovent.Installer.Provisioner.dll -File -Recurse | Select-Object -First 1).FullName
$env:CBOS_TEST_SQL_CONNECTION = $null
dotnet test Clovent.BusinessOperatingSystem.slnx -c Debug --no-build --artifacts-path "$out/verified" --results-directory "$out/tests" --logger 'trx;LogFilePrefix=solution-final' --blame-hang-timeout 90s --blame-hang-dump-type none
```

Debug and Release each reported zero warnings and zero errors. The Debug solution run reported 2517 passed, 0 failed and 7 skipped out of 2524 across 21 test projects. The interactive and diagnostic skips remain. The opted-in runtime SQL checks require an explicitly disposable seeded database. SQL suites with self-provisioning used disposable catalogs. Explicit backup configuration and history paths now stay isolated from workstation fallbacks. All four focused path and backup checks and all five CLI document-generator tests passed. One earlier build attempt hit an active test host's file lock. Rebuilding in a separate artifacts directory cleared it.

The final Release Desktop process started with no arguments and reached **Software Update Required** on `localhost|Clovent_BusinessOperatingSystem`. The normal catalog contains four migrations absent from this branch. Its migration history was identical before and after startup. The existing verified **CBOS QA** taskbar shortcut remains available. TASK-08 passed all 27 focused automated continuity checks, including receipt details and duplicate-replay prevention with the existing SQLite relational fixture. The Desktop cashier sale, restarted journal replay and SQL Server receipt and stock counts remain open. The next task is to establish a compatible, isolated Desktop startup path on this branch, then complete the walkthrough with attended cashier sign-in.

Evidence is under `C:/CBOSBuild/Repository-Layout-20261203` in `logs/repository-layout.json`, `logs/debug-final-verified.log`, `logs/release-final-verified.log`, `logs/solution-final-tests.log`, `logs/normal-final-startup.json`, `tests/path-and-backup-verified.trx` and the two `tests/task08-final-*.trx` files.

---


## 1. Executive Summary & Architectural Invariants

This handoff document provides the detailed technical specification for the ten canonical hardening tasks required to deliver **CBOS 1.2.3** as a controlled, attended, single-terminal commercial pilot release.

**Governance & Status Record:**
The general governance review is closed for the agreed scope. This handoff specification is formally accepted as an **ACCEPTED PLANNING BASELINE — IMPLEMENTATION AND RUNTIME VALIDATION PENDING**, subject to four binding implementation clarifications. This status closes the planning review but does **not** mean the software is pilot-ready or that application fixes have been executed. Production implementation, runtime qualification, and clean-machine acceptance remain pending.

### Core Architectural Invariants:
1. **Strict Zero Database Migrations:** No schema modifications, no EF Core migrations, and no schema snapshot alterations may be introduced in CBOS 1.2.3. All persistence capabilities (idempotency, outbox messages, day close aggregation, and snapshot storage) must leverage existing database tables and columns created in the 1.2.2 baseline. Aggregate concurrency tokens (`RowVersion`) belong strictly to CBOS 1.3.0.
2. **Workstation State Isolation:** All automated tests must run against disposable databases or temporary folders. Tests must never modify `%ProgramData%`, `%LocalAppData%`, or operational databases.
3. **Multi-Stream Ownership Model:**
   - **Stream A:** Lead financial/security/configuration/messaging implementation (`src/Clovent.Restaurant*`, `src/Clovent.Identity*`, `src/Clovent.Authentication*`, `src/Clovent.Desktop`).
   - **Stream B:** Installer/signing/release engineering, without business-code edits (`installer/**`, `tools/ReleaseGuard/**`, `installer/Clovent.Installer.Provisioner/**`).
   - **Stream C:** Tests, synchronized with Stream A (`src/Clovent.*.Tests/**`).
   - **High-Conflict File Ownership Table (Strict Single Active Owner):**
     | High-Conflict Path | Single Active Owner | Rationale |
     | :--- | :--- | :--- |
     | `src/Clovent.Desktop/Restaurant/Orders/RestaurantPosForm.cs` | **Stream A** | Primary POS UI touched across payment, void, and rounding workflows |
     | `src/Clovent.Restaurant/Orders/Order.cs` | **Stream A** | Order aggregate root handling lines, status, voids, and receipt snapshots |
     | `src/Clovent.Restaurant.Application/Payments/Commands/RecordPaymentCommand.cs` | **Stream A** | Payment command handling idempotency, balance enforcement, and credit limits |
     | `src/Clovent.Desktop/Restaurant/Shared/ManagerAuthorizationForm.cs` | **Stream A** | Manager elevation modal and authorization fallback logic |
     | `src/Clovent.Desktop/Program.cs` | **Stream A** | Host startup registrations (Outbox processor hosted service, config store) |
     | `src/Clovent.Desktop/Seed/DevelopmentUserSeedStartupTask.cs` | **Stream A** | Startup seed task gating and credential protection |
     | `installer/Clovent.BusinessOperatingSystem.iss` | **Stream B** | Installer bundling and package metadata |
     | `tools/ReleaseGuard/ScanReleasePackage.ps1` | **Stream B** | Release packaging integrity and Authenticode verification |
     | `installer/Clovent.Installer.Provisioner/Clovent.Installer.Provisioner.csproj` | **Stream B** | First-party provisioner signing and build pipeline |
     | `tests/Clovent.Desktop.Tests/**` & `src/Clovent.Restaurant*.Tests/**` | **Stream C** | Authoring unit and integration regression fixtures synchronized with Stream A |
   - **Implementation Launch Invariant:** Implementation is strictly not launched within governance closure. Workstreams remain ready for authorized branch work.
4. **Credential Investigation Scope:** In this current correction pass, no operational databases were queried, no account or credential tables were inspected, no password hashes were extracted, and no candidate credentials were tested. Findings and credential values from prior diagnostic passes have been completely removed from deliverable documents and exported review packages. (This qualification applies to the current correction pass; it does not claim that earlier diagnostic investigation never occurred).

---

## 2. Canonical Hardening Tasks (TASK-01 to TASK-10)

### TASK-01: RBAC & Manager Elevation Hardening

- **Existing Source Paths & Classes:**
  - `src/Clovent.Desktop/Authorization/AdministrativePrivilegeChecker.cs`
  - `src/Clovent.Desktop/Restaurant/Shared/ManagerAuthorizationForm.cs`
  - `src/Clovent.Desktop/Authorization/IManagerAuthorizationService.cs`
  - `src/Clovent.Desktop/Forms/Shell/MainForm.cs`
  - `src/Clovent.Desktop/Configuration/DatabaseConnectionDialog.cs`
  - `src/Clovent.Desktop/Licensing/SoftwareRegistrationForm.cs`
- **Current Defect / Required Behavior:**
  - `AdministrativePrivilegeChecker.HasAdministrativePrivileges()` contains a fast-path username check: `string.Equals(userName, "admin", ...)` or `"administrator"`, allowing any user with the username "admin" to bypass role verification.
  - `ManagerAuthorizationForm.PerformAuthorizeAsync()` contains a fallback: if `_authService == null`, it sets `DialogResult = DialogResult.OK` and returns `true`, failing open when authorization services are missing or unconfigured.
  - Required behavior: Eliminate username strings from privilege checks; require authenticated roles (`Administrator`) or explicit granular permissions. `ManagerAuthorizationForm` must fail closed (display error and return `false`) if `_authService` is null or throws an error.
  - Pre-login configuration changes require Windows UAC elevation; post-login changes require authenticated application Administrator authorization. Role checks do not bypass OS ACLs.
- **Intended Bounded Change:**
  - Remove username checks from `AdministrativePrivilegeChecker.cs`; query `ICurrentSession.Roles` or `IPermissionService`.
  - Remove fallback in `ManagerAuthorizationForm.cs` lines 281-285; fail closed if `_authService` is null.
- **Dependencies:** None.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Desktop.Tests/Security/SecurityAndLicensingHardeningTests.cs`
  - Extend: `tests/Clovent.Desktop.Tests/Restaurant/Shared/ManagerAuthorizationFormTests.cs`
  - Regression cases:
    - User with username "admin" lacking Administrator role is denied administrative privileges.
    - User with custom username having Administrator role is granted administrative privileges.
    - `ManagerAuthorizationForm` fails closed when `_authService` is null, unconfigured, or throws network/DB exceptions.
- **Acceptance Criteria:**
  - Zero literal username checks in `AdministrativePrivilegeChecker`.
  - Zero fail-open paths in `ManagerAuthorizationForm`.
- **Zero-Migration Compliance:** 100% compliant (UI and application layer only).

---

### TASK-02: PIN Throttling + Development Seed Protection

- **Existing Source Paths & Classes:**
  - `src/Clovent.Desktop/Login/LoginService.cs`
  - `src/Clovent.Desktop/Forms/Identity/LoginForm.cs`
  - `src/Clovent.Desktop/Seed/DevelopmentUserSeedStartupTask.cs`
  - `src/Clovent.Desktop/appsettings.json`
  - `src/Clovent.Authentication/Credentials/UserCredentials.cs`
- **Proposed Components:**
  - `[Proposed New Service] src/Clovent.Desktop/Login/ITerminalPinThrottleService.cs`
- **Current Defect / Required Behavior:**
  - PIN sign-in resolves credentials by matching PBKDF2 hash against database rows. Unmatched PIN submissions do not associate with a user account, bypassing per-user failed-attempt counters and allowing unthrottled brute-force attempts.
  - Source-confirmed seed behavior: `DevelopmentUserSeedStartupTask.cs` matches on username `"admin"` or email `"admin@clovent.local"` and, when `Desktop:SeedDevelopmentUser` is enabled, overwrites the account's password hash if it does not verify against the built-in development password constant.
  - Required behavior:
    1. Apply rate limiting and progressive delays at the **authentication service boundary** (`LoginService` / `AuthenticateByPin`), not merely in the WinForms UI controls. Unmatched PIN attempts trigger progressive delays (e.g. 2-second delay after 3 failures; 30-second lockout after 5 failures).
    2. **Terminal-Level Throttling Scope & Bypass Protection:**
       - **Binding Clarification:** Process-local in-memory throttling alone does **not** satisfy terminal-level protection against brute-force attacks, as an attacker could bypass delays simply by restarting the application process or launching concurrent application instances.
       - TASK-02 must address restart and multiple-instance bypass using a bounded design compatible with zero database migrations (e.g. cross-process mutex/lock or local state storage in `%ProgramData%\Clovent\BusinessOperatingSystem\` with machine DPAPI, or existing storage).
       - If not resolved during implementation, keep that limitation open as an explicit known limitation for pilot acceptance.
       - Do **not** silently mark this requirement complete merely because UI delays or in-memory timers work.
    3. **Seed Protection:** `DevelopmentUserSeedStartupTask` must remain permanently disabled in production builds (guarded by `#if DEBUG` and environment gating) regardless of configuration flags. In all environments, existing user credentials must **never** be reset or overwritten by seeding; if a user already exists, seed execution must be a complete no-op.
- **Intended Bounded Change:**
  - Implement `ITerminalPinThrottleService` and enforce throttling at the authentication service boundary in `LoginService.cs`, addressing restart and multi-instance bypass without migrations (or documenting the open limitation).
  - Modify `DevelopmentUserSeedStartupTask.cs`: if an existing user is found, never alter their password; only seed if no user exists and environment is explicitly non-production (`#if DEBUG`).
- **Dependencies:** TASK-01.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Desktop.Tests/Login/LoginServiceTests.cs`
  - Regression cases:
    - Rapid invalid PIN submissions trigger delay and lockout at the service boundary.
    - Valid PIN resets the failure counter upon successful login.
    - Existing administrator credentials are not overwritten by seed tasks when `SeedDevelopmentUser` is enabled.
    - Multi-instance and restart attempts are tested against terminal-level lockout.
- **Acceptance Criteria:**
  - Unmatched PIN submissions trigger progressive delay and lockout at the service boundary.
  - Restart and multi-instance bypass is addressed via zero-migration bounded design, or the limitation remains explicitly open for pilot acceptance.
  - Seed tasks never overwrite existing credentials and cannot execute in production builds.
- **Zero-Migration Compliance:** 100% compliant (machine DPAPI/file/mutex state and C# startup task gating).

---

### TASK-03: Financial Rounding Contract

- **Existing Source Paths & Classes:**
  - `src/Clovent.Restaurant/OrderLines/OrderLine.cs`
  - `src/Clovent.Restaurant/Orders/Order.cs`
  - `src/Clovent.Restaurant.Application/Orders/OrderTotalsCalculator.cs`
  - `src/Clovent.Desktop/Restaurant/Orders/RestaurantPosForm.cs`
  - `src/Clovent.Restaurant.Application/Continuity/EmergencyJournalReplayer.cs`
- **Proposed Components:**
  - `[Proposed New Service] src/Clovent.Restaurant/DomainServices/MoneyRoundingPolicy.cs`
- **Current Defect / Required Behavior:**
  - Financial calculations lack a single centralized rounding policy. Sporadic ad-hoc rounding occurs across components.
  - Required behavior: Implement a centralized domain service `MoneyRoundingPolicy` using `MidpointRounding.AwayFromZero` as the selected pilot midpoint direction.
  - **Binding Clarification — Provisional Sequence & Contract Precondition:**
    - `MidpointRounding.AwayFromZero` remains the selected midpoint direction for the CBOS 1.2.3 pilot.
    - **The currently written tax / discount / service-charge calculation sequence is PROVISIONAL.**
    - Before modifying calculations in code, TASK-03 must formally establish the supported contract and include combined examples of order discounts with inclusive/exclusive taxes and applicable service charges.
    - Do **not** treat separate arithmetic examples as approval of the full sequence.
    - **Historical Snapshot Preservation & Replay Contract:** Completed historical transaction records and `ReceiptSnapshotJson` snapshots remain permanently immutable. Offline Continuity replay (`EmergencyJournalReplayer`) must preserve sale-time financial facts (prices, tax rates, discount rates, and net values captured when the offline sale occurred) rather than repricing or recalculating transactions under current/modified operational settings upon reconnection.
  - **Provisional Calculation Contract Sequence:**
    1. **Line Gross Base:** $\text{UnitPrice} \times \text{Quantity}$.
    2. **Line Discounts:** Deducted to produce line net amount.
    3. **Inclusive Tax Extraction:**
       $$\text{Net Price} = \text{RoundAwayFromZero}\left(\frac{\text{Gross Price}}{1 + \text{TaxRate}}\right)$$
       $$\text{Inclusive Tax} = \text{Gross Price} - \text{Net Price}$$
    4. **Exclusive Tax Addition:**
       $$\text{Exclusive Tax} = \text{RoundAwayFromZero}(\text{Line Subtotal} \times \text{TaxRate})$$
    5. **Order-Level Discount Allocation:** Apportioned across lines using the Largest Remainder Method (Hamilton-Hare) to distribute residual cents without rounding loss.
    6. **Service Charges & Fees:** Calculated on order subtotal and rounded AwayFromZero.
    7. **Payable Total:** $\sum \text{Line Subtotals} + \sum \text{Exclusive Taxes} - \text{Order Discounts} + \sum \text{Service Charges}$.
  - **Provisional Component Arithmetic Examples (Component Illustrations Only — Not Full Sequence Approval):**
    - *Example 1 (Residual Cent Allocation):*
      An order discount of \$1.00 is applied across 3 identical \$10.00 items (Total = \$30.00).
      Unrounded discount per item = \$1.00 / 3 = \$0.333333...
      Base truncated discount = \$0.33 per item (\$0.99 total, residual = \$0.01).
      The largest remainder method allocates the residual cent to Line 1:
      Line 1 discount: \$0.34 (Net = \$9.66).
      Line 2 discount: \$0.33 (Net = \$9.67).
      Line 3 discount: \$0.33 (Net = \$9.67).
      Sum of discounts = \$1.00 exactly; sum of net lines = \$29.00 exactly. Zero penny drift.
    - *Example 2 (Inclusive Tax Extraction):*
      1 item with shelf price \$10.00 including 16% sales tax (TaxRate = 0.16).
      Pre-tax Net = \$10.00 / 1.16 = \$8.620689...
      $\text{RoundAwayFromZero}(8.620689...) = \$8.62$.
      $\text{Inclusive Tax} = \$10.00 - \$8.62 = \$1.38$.
      $\text{Net} (\$8.62) + \text{Tax} (\$1.38) = \$10.00$ exactly.
    - *Example 3 (Exclusive Tax Addition):*
      1 item with base price \$10.00 subject to 16% exclusive sales tax.
      $\text{Tax Amount} = \text{RoundAwayFromZero}(\$10.00 \times 0.16) = \$1.60$.
      $\text{Payable Total} = \$10.00 + \$1.60 = \$11.60$.
    - *Example 4 (Combined Interaction Scope — Required in TASK-03 Prior to Code Modification):*
      Before calculation logic is modified, TASK-03 must establish the combined contract specification and include concrete examples covering:
      - Interaction between order-level discounts and line items subject to inclusive taxes (does the discount reduce the tax-inclusive shelf price before extracting tax, or reduce the net base?).
      - Interaction between order-level discounts and exclusive taxes (does exclusive tax apply before or after apportioning order discounts?).
      - Service charges applied on orders with both inclusive-tax items and exclusive-tax items, and whether service charges themselves are taxable.
      Separate arithmetic examples above illustrate isolated mathematical rules and must not be treated as approval of the combined sequence.
  - **Consistency Across Engines:**
    The formally established calculation contract governs online POS calculations (`OrderTotalsCalculator`), offline continuity replay (`EmergencyJournalReplayer`), receipt printing, and Day Close summaries.
  - **Historical Transaction Immutability & Replay Contract:**
    Completed historical order records and snapshot JSON remain permanently immutable. Replay must preserve sale-time financial facts rather than repricing transactions under current settings.
- **Intended Bounded Change:**
  - Establish supported calculation contract with combined examples in TASK-03 before modifying calculations.
  - Introduce `MoneyRoundingPolicy` in `Clovent.Restaurant/DomainServices/`.
  - Refactor `OrderTotalsCalculator` and calculation paths to route through `MoneyRoundingPolicy`.
- **Dependencies:** None.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Restaurant.Tests/Orders/OrderTests.cs`
  - Extend: `tests/Clovent.Restaurant.Tests/OrderLines/OrderLineTests.cs`
  - Regression cases:
    - Apportioning odd discounts across multiple items preserves penny-exact balance without floating-point error.
    - Inclusive and exclusive tax calculations match receipt totals to the penny.
    - Deterministic rounding at .005 boundaries under `AwayFromZero`.
- **Acceptance Criteria:**
  - Zero ad-hoc calls to `Math.Round` in financial calculation paths.
  - Centralized `MoneyRoundingPolicy` governs all lines, taxes, discounts, and totals.
- **Zero-Migration Compliance:** 100% compliant (pure domain calculation logic).

---

### TASK-04: BalanceEpsilon Elimination + Completed Void Restriction

- **Existing Source Paths & Classes:**
  - `src/Clovent.Restaurant/Orders/Order.cs`
  - `src/Clovent.Desktop/Restaurant/Orders/PosPaymentRules.cs`
  - `src/Clovent.Restaurant.Application/Payments/Commands/RecordPaymentCommand.cs`
  - `src/Clovent.Desktop/Restaurant/Orders/RestaurantPosForm.cs`
  - `src/Clovent.Restaurant/Orders/OrderStatus.cs`
- **Current Defect / Required Behavior:**
  - `PosPaymentRules.BalanceEpsilon = 0.005m` allows orders with a remaining half-cent balance to be marked settled.
  - `Order.Void()` allows orders with `Status == OrderStatus.Completed` to be voided, creating pseudo-refunds and corrupting ledger history.
  - Required behavior:
    1. **Eliminate Tolerance:** Remove `BalanceEpsilon`. Specify exact zero for normalized outstanding balance:
       $$\text{Normalized Outstanding Balance} == 0.00m$$
       Do NOT use `balance <= 0m` as a settlement check.
    2. **Tender Definitions:**
       - **Gross Cash Tender:** Physical currency presented by the customer.
       - **Change:** Cash returned to the customer:
         $$\text{Change} = \max(0.00m, \text{Gross Cash Tender} - \text{Remaining Order Balance})$$
       - **Applied Payment:** Net tender reducing order balance:
         $$\text{Applied Payment} = \text{Gross Cash Tender} - \text{Change}$$
         For non-cash tenders (Card, On Account), applied payment cannot exceed remaining balance.
    3. **Unexplained Overpayment / Negative Balance:** If applied tender exceeds the order balance such that normalized balance is negative ($\text{Balance} < 0.00m$), settlement must reject completion (throw domain violation / `UnexplainedOverpaymentException`). Negative balances cannot be silently treated as settled.
    4. **Unpaid Draft Cancellation:** Legitimate cancellation (`Order.Cancel()`) is permitted only if the order has **zero posted financial effects** (zero recorded payments, zero customer ledger entries, zero inventory transactions).
    5. **Voiding Restriction:** Do **not** permit voiding an order with posted financial effects merely because its status is not yet `Completed`. If an order is `Open` or `Held` but has one or more posted payments, `Order.Void()` must be rejected. Posted financial transactions must be reversed via formal compensating entries.
- **Intended Bounded Change:**
  - In `Order.cs`: in `Void()`, add check: `if (Status == OrderStatus.Completed || _paymentIds.Count > 0) throw RestaurantDomainException.OrderWithFinancialEffectsCannotBeVoided(Id);`.
  - In `PosPaymentRules.cs`: enforce exact zero balance: `IsSettled(decimal balance) => balance == 0.00m;`.
  - In `RecordPaymentCommand.cs`: enforce exact penny balance comparison and reject overpayment.
  - In `RestaurantPosForm.cs`: lock void button for completed orders or orders with posted payments.
- **Dependencies:** TASK-03.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Restaurant.Tests/Orders/OrderTests.cs`
  - Extend: `tests/Clovent.Desktop.Tests/Restaurant/Orders/PosPaymentRulesTests.cs`
  - Regression cases:
    - Attempting to void a `Completed` order throws domain exception and fails.
    - Attempting to void an `Open` order with posted payments throws domain exception and fails.
    - Valid unpaid draft order with zero payments can be cancelled.
    - Order with balance of $0.01 or -$0.01 is rejected; order with balance of $0.00 is settled.
- **Acceptance Criteria:**
  - `Order.Void()` rejects orders with posted financial effects.
  - `BalanceEpsilon` eliminated; exact zero-balance settlement enforced.
- **Zero-Migration Compliance:** 100% compliant (domain logic and validation).

---

### TASK-05: Payment Idempotency + Credit-Limit Approval

- **Existing Source Paths & Classes:**
  - `src/Clovent.Restaurant/Payments/Payment.cs`
  - `src/Clovent.Restaurant.Infrastructure/Persistence/Configurations/PaymentConfiguration.cs`
  - `src/Clovent.Restaurant/Payments/IPaymentRepository.cs`
  - `src/Clovent.Restaurant.Application/Payments/Commands/RecordPaymentCommand.cs`
  - `src/Clovent.Desktop/Restaurant/Orders/RestaurantPosForm.cs`
  - `src/Clovent.Desktop/Restaurant/Shared/ManagerAuthorizationForm.cs`
  - `src/Clovent.Restaurant/Customers/Customer.cs`
  - `src/Clovent.Restaurant/Customers/CustomerLedgerEntry.cs`
- **Current Defect / Required Behavior:**
  - Rapid double-clicks or retransmissions can create duplicate payment records.
  - Manager elevation for credit-limit override can be bypassed if handled via an unverified caller-provided boolean or string.
  - Required behavior:
    1. **Payment Idempotency & Concurrency Protocol:**
       - Retain the existing `[Restaurant].[Payments].[IdempotencyKey]` column (NVARCHAR(200)) and unique filtered index `IX_Payments_IdempotencyKey`.
       - A preliminary repository lookup via `GetByIdempotencyKeyAsync` is an **optimization** to avoid redundant work, **not concurrency protection**.
       - True duplicate-request protection relies on the database unique index. However, **do not describe the unique idempotency index as protection against all payment concurrency problems.** The unique index prevents duplicate processing of the exact same payment attempt; it does not prevent concurrency conflicts where *different* attempt IDs compete simultaneously against the same remaining order balance.
       - One attempt identity (`PaymentAttemptId` / `IdempotencyKey`) is generated once per intentional payment attempt and reused across retries, retransmissions, and duplicate UI submissions.
       - If a retry or retransmission reuses an `IdempotencyKey` but differs in immutable payment details (`OrderId`, `PaymentMethodId`, `Amount`, `CustomerId`), the system must reject the request immediately (`IdempotencyKeyConflictException`).
       - Payment aggregate, customer-ledger entry, order state transition, and Outbox messages must be committed **atomically** in a single database transaction (`UnitOfWorkBehavior`).
       - **Strict Unique-Conflict Recovery:** Under concurrent submissions of the same `IdempotencyKey`, **only the identified `IdempotencyKey` unique-constraint conflict (`IX_Payments_IdempotencyKey`) may enter duplicate-success recovery.** **Never treat every `DbUpdateException` as success.** Foreign key failures, check constraints, database timeouts, deadlocks, or general database exceptions must fail closed.
       - **Rollback & Clean-Context Handling:** When an identified `IdempotencyKey` unique constraint collision occurs, discard the tainted DbContext, reload the committed payment using a clean DbContext, verify that immutable details match, and return the committed original result (`PaymentDto.FromDomain(payment)`).
       - After an ambiguous timeout or retry, resubmission returns the committed original result without executing duplicate customer ledger postings, duplicate order completions, or duplicate Outbox messages.
    2. **Trusted Manager Approval Protocol:**
       - **A dedicated manager-approval table is NOT mandatory for the 1.2.3 pilot.** Its absence alone is **not** an implementation blocker.
       - A caller-provided boolean, manager name, client DTO, or audit string is **not proof of authorization**.
       - The application layer must execute trusted validation of:
         a. Authenticated approving manager identity (`UserId`) and required permission (`pos.exceedcreditlimit`) verified through `IManagerAuthorizationService`.
         b. Cashier session context (challenge occurred within active cashier's session).
         c. Specific challenged action (`pos.exceedcreditlimit`).
         d. Target `OrderId` and `CustomerId`.
         e. Exact payment amount and calculated credit-limit excess.
         f. Specific payment attempt identity (`PaymentAttemptId` / `IdempotencyKey`).
         g. Safe expiry and single-use consumption (e.g. short TTL token).
       - **Safe Expiry, Consumption & Retry Behavior:**
         - The approval must be bound to the specific payment attempt (`PaymentAttemptId`), allowing safe retries of that exact attempt while preventing reuse for any subsequent payment.
         - An authorized retry of an already committed payment returns the original result even after its approval token expires.
         - An uncommitted attempt after restart may require fresh manager approval.
       - Raw manager credentials (passwords, PINs) must **never** be passed into persisted commands or logs.
       - Record durable audit evidence in suitable existing storage (`[Authentication].[LoginAttempts]` or existing audit events).
       - **Audit text itself is never authorization:** Audit text in `CustomerLedgerEntry.Description` or `Order.Notes` is an evidentiary record, **never** the authorization source.
       - **Feasibility & Demonstrated Limitation Requirement:** If these guarantees cannot be achieved securely without migrations, report the precise demonstrated limitation rather than assuming feasibility.
- **Intended Bounded Change:**
  - In `RecordPaymentCommand`: retain idempotency key; implement atomic unit-of-work commit; catch specifically the `IX_Payments_IdempotencyKey` unique constraint violation; discard tainted context, reload committed payment via clean context, verify immutable details, and return original committed payment.
  - In `RecordPaymentCommandHandler`: validate trusted manager authorization token; verify manager permission, order context, amount excess, and single-use status before applying credit sale.
- **Dependencies:** TASK-01, TASK-04.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Restaurant.Application.Tests/Payments/PaymentHandlerTests.cs`
  - Extend: `tests/Clovent.Restaurant.Application.Tests/Payments/PaymentIdempotencyTests.cs`
  - Regression cases:
    - Simultaneous submissions with identical `IdempotencyKey` produce exactly one payment and return identical results.
    - Tests for different attempt IDs competing against the same remaining order balance, verifying overpayment rejection and balance consistency.
    - Only identified `IX_Payments_IdempotencyKey` unique conflict enters duplicate-success recovery; other `DbUpdateException` types fail closed.
    - Authorized retry of an already committed payment returns the original result even after its approval token expires.
    - Uncommitted attempt after restart requires fresh approval.
    - Transaction rollback on failure leaves zero orphan payment or ledger rows.
    - Separate intentional equal-value payments with distinct idempotency keys both succeed if balance permits.
    - Submission with reused `IdempotencyKey` but different amount is rejected.
    - Credit sale exceeding credit limit without valid manager approval fails closed.
- **Precise Scope Boundary & Zero-Migration Persistence Analysis:**
  - *Payment Idempotency Feasibility:* Supported by existing 1.2.2 schema (`IdempotencyKey` column, unique filtered index `IX_Payments_IdempotencyKey`, entity property, and repository). Zero migrations required.
  - *Manager Approval Scope Boundary:* A dedicated relational manager-approval table is **not mandatory for the 1.2.3 pilot**, and its absence alone is not an implementation blocker. Approvals must be validated at the application layer binding manager identity, permission, cashier session, action, order/customer, amount excess, and PaymentAttemptId, with durable audit recorded in existing storage. If implementation demonstrates that these security guarantees cannot be achieved without migrations, report the precise demonstrated limitation rather than assuming feasibility.

---

### TASK-06: Business Day Close Aggregation

- **Existing Source Paths & Classes:**
  - `src/Clovent.Restaurant.Application/DayClose/Queries/GetBusinessDaySummaryQuery.cs`
  - `src/Clovent.Restaurant.Application/DayClose/Commands/CloseBusinessDayCommand.cs`
  - `src/Clovent.Restaurant.Application/DayClose/Dtos/BusinessDaySummaryDto.cs`
  - `src/Clovent.Desktop/Restaurant/EndOfDay/EndOfDayCloseDialog.cs`
  - `src/Clovent.Restaurant/DayClose/BusinessDayClose.cs`
- **Current Defect / Required Behavior:**
  - In `GetBusinessDaySummaryQueryHandler.cs`, Tax and Discounts are hardcoded to `0m, 0m, 0m` in the returned DTO.
  - Required behavior:
    1. Aggregate real Tax and real Discount totals from all completed orders in the business day period.
    2. Record `Refund = 0m` explicitly because refunds are disabled for the pilot, never using zero to conceal missing or unsupported data.
    3. Calculate Net Cash Sales including the cash portion of every supported split tender (Cash + Card, Cash + On Account) without double-counting collections or advances.
- **Intended Bounded Change:**
  - In `GetBusinessDaySummaryQueryHandler`: load completed orders for the operating period and compute:
    `decimal totalTax = orders.Sum(o => o.ExclusiveTaxAmount + o.InclusiveTaxAmount);`
    `decimal totalDiscounts = orders.Sum(o => o.DiscountAmount);`
  - Pass aggregated totals into `BusinessDaySummaryDto`.
  - Ensure shift drawer reconciliation terms match non-overlapping definitions.
- **Dependencies:** TASK-03, TASK-04.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Restaurant.Application.Tests/DayClose/BusinessDayCloseHandlerTests.cs`
  - Regression cases:
    - Day close summary correctly reflects non-zero tax and discount totals from orders.
    - Refund is reported as $0.00 with pilot explanation.
    - Cash portion of split tender is included in net cash sales without duplicating A/R collections.
- **Acceptance Criteria:**
  - Day close DTO returns exact non-zero sums for taxes and discounts.
  - Zero terms represent actual zero values, not placeholder concealment.
- **Zero-Migration Compliance:** 100% compliant (`BusinessDayClose` and DTO fields already exist).

---

### TASK-07: Outbox Processor Startup

- **Existing Source Paths & Classes:**
  - `src/Clovent.Desktop/Program.cs`
  - `src/Clovent.Platform/Bootstrap/ApplicationBootstrapper.cs`
  - `src/Clovent.Restaurant.Infrastructure/Outbox/OutboxProcessor.cs`
  - `src/Clovent.Restaurant.Application/Outbox/IOutboxProcessor.cs`
  - `src/Clovent.Desktop/Restaurant/OperationsHealthForm.cs`
- **Proposed Components:**
  - `[Proposed New Test File] tests/Clovent.Desktop.Tests/Startup/OutboxStartupLifecycleTests.cs`
- **Current Defect / Required Behavior:**
  - `OutboxProcessor` is currently started on-demand when the operator opens `OperationsHealthForm` or enters the POS, rather than automatically at application boot.
  - Required behavior: Background outbox processing must begin automatically upon application startup as a hosted service or managed startup task, and shut down cleanly on application exit without requiring the operator to open Operations Health.
- **Intended Bounded Change:**
  - Register `OutboxProcessor` as an `IHostedService` in Microsoft.Extensions.Hosting pipeline in `Clovent.Desktop/Program.cs`.
  - Implement graceful cancellation token handling during desktop form close.
- **Dependencies:** None.
- **Existing Tests to Extend & Regression Cases:**
  - Add: `tests/Clovent.Desktop.Tests/Startup/OutboxStartupLifecycleTests.cs` [Proposed]
  - Regression cases:
    - Outbox processor begins polling upon application host start.
    - Outbox processor gracefully stops without deadlocks or leaked threads when host shuts down.
- **Acceptance Criteria:**
  - Outbox processing starts automatically without opening Operations Health.
  - Clean shutdown with zero hung background threads.
- **Zero-Migration Compliance:** 100% compliant (host lifecycle registration).

---

### TASK-08: Continuity Replay + Receipt Snapshot Repair

- **Existing Source Paths & Classes:**
  - `src/Clovent.Restaurant.Application/Continuity/EmergencyJournalReplayer.cs`
  - `src/Clovent.Restaurant.Application/Outbox/Dtos/OutboxPayloads.cs`
  - `src/Clovent.Restaurant.Application/Outbox/Handlers/InventoryPostingOutboxHandler.cs`
  - `src/Clovent.Restaurant.Application/Outbox/Handlers/QuickBooksSyncOutboxHandler.cs`
  - `src/Clovent.Restaurant/Orders/Order.cs` (`ReceiptSnapshotJson`)
  - `src/Clovent.Restaurant/Continuity/EmergencyTransaction.cs`
  - `tests/Clovent.Restaurant.Application.Tests/Outbox/FailureInjectionMatrixTests.cs`
- **Proposed Components:**
  - `[Proposed New Test File] tests/Clovent.Restaurant.Application.Tests/Outbox/InventoryPostingOutboxHandlerTests.cs`
- **Current Defect / Required Behavior:**
  - Payloads generated by `EmergencyJournalReplayer.cs` for `InventoryPosting` use an anonymous object `{ OrderId, WarehouseId, Lines }` which mismatches `InventoryPostingPayload` (`Items` property containing `Sku`, `Name`, `Quantity`). This causes JSON deserialization failure in `InventoryPostingOutboxHandler`, sending replayed transactions to DeadLetter.
  - `EmergencyJournalReplayer.cs` omits sale-time SKU and product name snapshots needed for historical receipt reprints.
  - Required behavior:
    1. **Version-Aware Compatibility & Validation:** Outbox handlers must inspect message payload versions. Known valid legacy payload formats may be adapted deterministically.
    2. **Recoverable Failure on Missing Data:** If essential data (SKU, quantity, line items) is missing, the handler must produce a **visible recoverable failure** and preserve the original raw payload in DeadLetter for manual operator review. Handlers must **never invent financial values** or mark failed inventory postings as successful.
    3. **Receipt Snapshot Integrity:** At order completion (both normal completed orders and replayed continuity orders), capture immutable sale-time SKU, variant name, unit price, tax, and discount breakdown in `ReceiptSnapshotJson`. Historical snapshots must **never be overwritten** to conceal missing original data. If a historical receipt lacks specific fields, reprints must render missing fields as unavailable ("N/A") rather than retroactively synthesizing data.
- **Intended Bounded Change:**
  - In `EmergencyJournalReplayer.cs`: produce strongly typed `InventoryPostingPayload` with required line items.
  - In `Order.cs`: capture immutable sale-time snapshot in `ReceiptSnapshotJson` on normal completion and replay.
  - In Outbox handlers: enforce version-aware validation and preserve raw payload on dead-lettering.
- **Dependencies:** TASK-03, TASK-07.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Restaurant.Application.Tests/Continuity/EmergencyJournalReplayerTests.cs`
  - Extend: `tests/Clovent.Restaurant.Application.Tests/Outbox/FailureInjectionMatrixTests.cs`
  - Add: `tests/Clovent.Restaurant.Application.Tests/Outbox/InventoryPostingOutboxHandlerTests.cs` [Proposed]
  - Regression cases:
    - Offline emergency transaction replays cleanly into primary database.
    - Replayed outbox message successfully deserializes in `InventoryPostingOutboxHandler` without entering DeadLetter.
    - Normal completed-order receipts and replayed continuity receipts capture immutable sale-time snapshots.
    - Reprints of historical receipts render exact sale-time SKU and names without overwriting original snapshot data.
    - Payloads missing essential fields fail visibly to DeadLetter with raw payload preserved intact.
- **Acceptance Criteria:**
  - Zero DeadLetter messages caused by replay payload contract mismatch.
  - Sale-time snapshots captured immutably for normal and replayed orders.
- **Zero-Migration Compliance:** 100% compliant (`OutboxMessage.Payload` is an existing `nvarchar(max)` column).

#### Main solution verification — 3 December 2026

The canonical solution is `D:/CBOS/Repository/Clovent.BusinessOperatingSystem.slnx`. Release built from `4963204` on `fix/refund-allocation-and-ui-acceptance`, with zero warnings and errors. The Desktop executable is `C:/CBOSBuild/Main-Solution-Task08-20261203/build/bin/Clovent.Desktop/release/Clovent.Desktop.exe`. Its SHA-256 is `A6178B91858769292DEF79F72E54CBCB05C770891FACBA7F75E6C8A8D0703110`.

The existing Desktop shortcut and the new taskbar pin both target `C:/CBOSBuild/Exact-POS-Settlement-20261202/build/bin/Clovent.Desktop/release/Clovent.Desktop.exe` with the same QA isolation arguments. Opening the saved taskbar shortcut initially took longer than 12.5 seconds to expose its window. PID 61632 then reached Sign in, and its live SQL session confirmed `CBOS_QA_08_2601` on `(localdb)\CBOS08QA2601`. This verifies the saved pin launch through the Windows shell. A physical taskbar click and the new cashier sign-in require attended verification. The user previously confirmed that the cashier account works. No password or account change was made.

The main checkout lacks the shortcut's QA isolation switches and four migration IDs applied on the QA catalog: `20261128180000_AddRecipesTable`, `20261017170000_AddSupportScriptExecutionAudit`, `20261111220000_AddCustomerCompanyOwnership` and `20261112010000_PreventCompanyOwnershipReassignment`. The pin was preserved and the main binary was not pointed at the QA catalog. Twenty-seven existing continuity tests passed from the main solution, covering application replay, failure injection, journal protection and SQLite relational stress. No main-solution Desktop sale, receipt comparison or SQL Server posting test was executed. TASK-08 Desktop acceptance needs a main-repository revision with isolated launch support and a disposable database of matching schema. Evidence is under `C:/CBOSBuild/Main-Solution-Task08-20261203`, including `logs/solution-release.log`, `logs/qa-applied-migrations.log`, `logs/existing-qa-shortcut.json`, `logs/qa-pin-sql.log` and `logs/main-continuity.log`.

---

### TASK-09: DB Config Precedence + Atomic Critical Config Writes

- **Existing Source Paths & Classes:**
  - `src/Clovent.Desktop/Configuration/DatabaseSecretStore.cs`
  - `src/Clovent.Desktop/Commissioning/Services/CommissioningStateService.cs`
  - `src/Clovent.Desktop/Configuration/DatabaseConnectionSettings.cs`
  - `src/Clovent.Desktop/Program.cs`
- **Proposed Components:**
  - `[Proposed New Class] src/Clovent.Desktop/Configuration/AtomicFileWriter.cs`
  - `[Proposed New Test File] tests/Clovent.Desktop.Tests/Configuration/AtomicConfigurationWriterTests.cs`
- **Current Defect / Required Behavior:**
  - `DatabaseSecretStore.GetConfigFilePath()` checks user-level config in `%LocalAppData%` *first*, allowing stale user settings to override commissioned `%ProgramData%` machine settings.
  - `DatabaseSecretStore.Save()` uses direct `File.WriteAllText()`, risking corruption or 0-byte truncation if the process or power terminates during write.
  - Required behavior:
    1. Commissioned `%ProgramData%\Clovent\BusinessOperatingSystem\Config\database.config.json` takes strict precedence. `%LocalAppData%` is checked only as a fallback for controlled development/test scenarios.
    2. Implement atomic file writes for Tier-1 critical configuration: write to temporary file (`.tmp`), flush to disk, validate JSON structure, and atomically replace the target file (`File.Replace` / atomic move).
- **Intended Bounded Change:**
  - In `DatabaseSecretStore.GetConfigFilePath()`: check `machinePath` first; if present, return `machinePath`.
  - In `DatabaseSecretStore.Save()`: implement atomic replacement routine `AtomicFileWriter.WriteJsonAtomic(path, toSave, JsonOptions)`.
- **Dependencies:** TASK-01.
- **Existing Tests to Extend & Regression Cases:**
  - Extend: `tests/Clovent.Desktop.Tests/Configuration/DatabaseConnectionSettingsTests.cs`
  - Add: `tests/Clovent.Desktop.Tests/Configuration/AtomicConfigurationWriterTests.cs` [Proposed]
  - Regression cases:
    - When both ProgramData and LocalAppData configs exist, ProgramData config is loaded.
    - Simulated process interruption during write leaves existing valid configuration intact.
- **Acceptance Criteria:**
  - ProgramData machine config takes strict precedence.
  - Critical configuration writes are fully atomic and corruption-safe.
- **Zero-Migration Compliance:** 100% compliant (filesystem configuration management).

#### Main repository verification — 3 December 2026

Commit `a93471b` gives the commissioned machine database settings precedence over the user fallback. A malformed machine file fails with a configuration error. The normal save path updates the commissioned file when it exists, uses DPAPI for secrets and reuses the platform atomic JSON writer. An explicitly requested machine save surfaces an error if it cannot complete.

Three regressions reproduced user precedence, silent fallback from invalid machine JSON and overwrite through a Windows handle that allows writes but blocks replacement. After the fix, the last case left the original file intact, removed the temporary file and saved successfully when the handle was released. Fifteen focused Desktop Release tests passed. The canonical Debug build passed with 20 warnings in unchanged files and zero errors. The tests used temporary configuration paths. A live host configuration change was outside this verification. See `C:/CBOSBuild/Main-Solution-Task08-20261203/tests/task09-before.trx`, `task09-after.trx` and `logs/solution-debug.log`.

---

### TASK-10: Authenticode / Release Verification Pipeline

- **Existing Source Paths & Classes:**
  - `tools/ReleaseGuard/ScanReleasePackage.ps1`
  - `installer/Clovent.BusinessOperatingSystem.iss`
  - `installer/Clovent.Installer.Provisioner/Clovent.Installer.Provisioner.csproj`
  - `src/Clovent.Desktop/Clovent.Desktop.csproj`
  - `docs/release/release-checklist.md`
- **Current Defect / Required Behavior:**
  - Code signing documentation and scripts did not explicitly enumerate the first-party single-file database provisioner (`Clovent.Installer.Provisioner.exe`) in the signing scope alongside the desktop executable and installer.
  - Required behavior:
    1. Explicitly include `Clovent.Installer.Provisioner.exe`, `Clovent.Desktop.exe`, approved first-party DLLs (`Clovent.*.dll`), and final installer in the Authenticode signing scope.
    2. Strictly preserve third-party binaries and vendor digital signatures (DevExpress, Microsoft, SQLite).
    3. Maintain signing credentials in external protected key storage.
    4. Compute and verify SHA-256 integrity hash on the exact signed installer intended for distribution.
- **Intended Bounded Change:**
  - Update `installer/Clovent.BusinessOperatingSystem.iss` and release scripts to sign `Clovent.Installer.Provisioner.exe` before bundling.
  - Ensure `ScanReleasePackage.ps1` verifies the signature of first-party provisioner.
- **Dependencies:** All previous tasks (TASK-01 through TASK-09).
- **Existing Tests to Extend & Regression Cases:**
  - Run `tools/ReleaseGuard/ScanReleasePackage.ps1` against published release directory and extracted installer payload.
  - Assert 0 violations and valid digital signatures on all first-party binaries.
- **Acceptance Criteria:**
  - All first-party executables and DLLs are signed with RFC 3161 timestamps.
  - Third-party signatures remain intact.
  - Release package passes ReleaseGuard scan with exit code 0.
- **Zero-Migration Compliance:** 100% compliant (packaging and signing pipeline).

---

## 3. Identified Commands for Validating Implementation Changes

Identified commands for testing and validating implementation changes once authorized:

```powershell
# 1. Clean Build in Debug and Release Configurations
dotnet build Clovent.BusinessOperatingSystem.slnx -c Debug
dotnet build Clovent.BusinessOperatingSystem.slnx -c Release

# 2. Targeted Test Execution by Task
dotnet test tests/Clovent.Desktop.Tests/Clovent.Desktop.Tests.csproj --filter "FullyQualifiedName~SecurityAndLicensingHardeningTests"
dotnet test tests/Clovent.Desktop.Tests/Clovent.Desktop.Tests.csproj --filter "FullyQualifiedName~ManagerAuthorizationFormTests"
dotnet test tests/Clovent.Restaurant.Tests/Clovent.Restaurant.Tests.csproj --filter "FullyQualifiedName~OrderTests"
dotnet test tests/Clovent.Restaurant.Application.Tests/Clovent.Restaurant.Application.Tests.csproj --filter "FullyQualifiedName~PaymentHandlerTests|FullyQualifiedName~PaymentIdempotencyTests"
dotnet test tests/Clovent.Restaurant.Application.Tests/Clovent.Restaurant.Application.Tests.csproj --filter "FullyQualifiedName~BusinessDayCloseHandlerTests"
dotnet test tests/Clovent.Restaurant.Application.Tests/Clovent.Restaurant.Application.Tests.csproj --filter "FullyQualifiedName~EmergencyJournalReplayerTests"
dotnet test tests/Clovent.Desktop.Tests/Clovent.Desktop.Tests.csproj --filter "FullyQualifiedName~DatabaseConnectionSettingsTests"

# 3. Full Solution Regression Execution
dotnet test Clovent.BusinessOperatingSystem.slnx -c Debug

# 4. Self-Contained Release Publish
dotnet publish src/Clovent.Desktop/Clovent.Desktop.csproj -c Release -r win-x64 --self-contained true -o artifacts/release/Clovent.BusinessOperatingSystem-win-x64

# 5. Automated Security & Release Hygiene Scan
powershell -ExecutionPolicy Bypass -File tools/ReleaseGuard/ScanReleasePackage.ps1 -ReleaseDir artifacts/release/Clovent.BusinessOperatingSystem-win-x64
```

---

## 4. Implementation Readiness Sign-Off

**Status:** **ACCEPTED PLANNING BASELINE — IMPLEMENTATION AND RUNTIME VALIDATION PENDING**

The general governance review is closed for the agreed scope. This implementation handoff specification is formally accepted as a planning baseline, subject to four binding implementation clarifications:
1. **TASK-03 (Calculation Contract):** `AwayFromZero` remains the selected midpoint direction. The currently written tax/discount/service-charge sequence is provisional. Before modifying calculations, TASK-03 must establish the supported contract and include combined examples of order discounts with inclusive/exclusive taxes and applicable service charges. Separate arithmetic examples do not constitute approval of the full sequence. Completed historical snapshots remain immutable; replay must preserve sale-time financial facts rather than reprice transactions under current settings.
2. **TASK-05 (Manager Approval):** A dedicated manager-approval table is not mandatory for the 1.2.3 pilot, and its absence alone is not an implementation blocker. Require trusted application-layer validation binding manager identity, permission, cashier/session, action, order/customer, amount/excess, and PaymentAttemptId, with safe expiry, consumption, and retry behavior. Record durable audit evidence in suitable existing storage. Audit text itself is never authorization. An authorized retry of an already committed payment returns the original result even after its approval token expires. An uncommitted attempt after restart may require fresh approval. If these guarantees cannot be achieved securely without migrations, report the precise demonstrated limitation rather than assuming feasibility.
3. **TASK-05 (Payment Concurrency):** Only the identified IdempotencyKey unique-constraint conflict (`IX_Payments_IdempotencyKey`) may enter duplicate-success recovery. Never treat every `DbUpdateException` as success. Rollback/clean-context handling and immutable-detail checks remain required. Require tests for different attempt IDs competing against the same remaining order balance, in addition to duplicate requests sharing one ID. Do not describe the unique idempotency index as protection against all payment concurrency problems.
4. **TASK-02 (PIN Throttling):** Process-local throttling alone does not satisfy terminal-level protection. TASK-02 must address restart and multiple-instance bypass, using a bounded design compatible with zero database migrations. If not resolved, keep that limitation open for pilot acceptance. Do not silently mark this requirement complete merely because UI delays work.

**Release & Verification Standing:**
- Closing the governance review does **not** mean the software is pilot-ready.
- The CBOS 1.2.2 Windows Sandbox clean-machine acceptance status remains **`PENDING — EVIDENCE INCOMPLETE`** (no new verifiable clean-machine runtime evidence has been supplied).
- Implementation in production code is strictly not launched within this governance closure; development will proceed in authorized feature worktrees under strict zero-migration constraints once implementation is authorized.

## 5. Desktop async and shutdown audit — 2026-12-07

### Findings and fixes

- **Sign in.** Authentication and module authorization already awaited service calls. Enter could submit again while the first authentication was pending, and closing during authentication could leave the continuation targeting a closed form. Login now admits one attempt at a time and defers a requested close until authentication and any necessary session cleanup finish.
- **Back Office.** Closing a dirty document synchronously waited for its save on the WinForms thread. The tab now cancels the initial close and awaits the save before issuing a second close. Shell startup and ribbon refresh check the window and session before applying late results. Print-queue enumeration uses a worker because the Windows spooler API is synchronous.
- **Restaurant POS.** Menu startup and reload read and decoded photos on the UI thread. A worker now loads the photos, and the UI thread applies the current menu snapshot. Menu notifications are dispatched to the UI thread and coalesced. Search already used debounce and cancellation. Closing POS cancels menu reads, search and suggestions, detaches notifications, rejects queued scope calls, and lets the admitted call release the scope before it is disposed. Order and payment rendering guards skip late results during closure. The Designer files were untouched.
- **Outbox and backup.** Outbox stop waits within its existing deadline, detaches the connectivity callback on disposal, and releases worker resources after the loop and cancellation callbacks finish. Shutdown cancellation in a handler no longer records a delivery failure. Interrupted claimed rows follow existing stale-processing recovery. Successful handlers still persist completion. Scheduled backup already interrupted its timer wait and passed the existing shutdown regression.

### Verification

- **Release | x64.** The root solution built in its standard output locations with zero warnings and zero errors. The focused Desktop suite passed 43 tests covering scope serialization and shutdown, outbox lifecycle, backup stop, navigation, sign-in layout, and POS layout and payment rules. The focused Restaurant Application payment suite passed 34 tests, including idempotency.
- **Debug | x64.** Visual Studio launched the existing development app and reached a responding Sign in window. That session was left open for private sign-in as requested. The post-change build compiled but failed copying the Restaurant Infrastructure DLL into the Desktop Debug output with MSB3021 because the process held it open.
- **Live checks still open.** Authentication, Back Office navigation and close, POS startup, search, viewing an already open dining order, and closing each window with work pending need verification using the rebuilt Debug application. The Windows capture helper could not start (`CreateProcessWithLogonW failed: 32`). No existing order was opened or modified in this audit. View an order already marked Open when completing the check, because selecting a Held order through the POS rail can resume it.
- **Remaining code review.** Startup schema validation, guarded backup and migration checks synchronously wait before the main WinForms loop. Menu Item Editor barcode validation and legacy setup-dialog privilege checks still have synchronous bridges. These paths were identified by inspection and were outside the reproduced live checks. Installer and deployment verification remain with Antigravity.

### Debug x64 runtime follow-up

- The previous Debug process exited after a normal window close. Its final log recorded a normal outbox stop. That process preceded the rebuild.
- A full Debug x64 rebuild of the root solution completed with zero warnings and zero errors. Visual Studio had the root solution open with Clovent.Desktop as the Debug x64 startup project. Its new debugger process loaded both Clovent.Desktop.dll and Clovent.Restaurant.Infrastructure.dll from the standard Debug output. Both loaded module paths and SHA-256 hashes matched that output after the Visual Studio launch. No database or launch-profile settings were changed.
- The rebuilt app reached a responding Sign in window. Its log recorded the outbox starting, with no logged errors or outbox delivery failures through the sign-in handoff. This is startup evidence. Shutdown of the rebuilt process while work is pending remains open.
- The rebuilt Debug x64 binaries passed 43 focused Desktop tests and 34 payment tests. The Windows control helper failed with `CreateProcessWithLogonW failed: 32`. Signed-in navigation, menu-search responsiveness, an unchanged Open order view, and closing POS and Back Office during a pending read remain open for live evidence. The rebuilt session was left at Sign in for private authentication. Installer work remains paused.
