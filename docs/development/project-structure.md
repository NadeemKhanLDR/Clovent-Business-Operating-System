# CBOS Solution Architecture & Project Structure

| Attribute | Details |
| :--- | :--- |
| **Area** | Solution Layout & Code Organization |
| **Audience** | Software Engineers, Architects, Code Reviewers |
| **Last Reviewed Version** | CBOS 1.2.2 |
| **Status** | **CANONICAL REFERENCE** |
| **Classification** | **PUBLIC-SAFE** |

---

## 1. Solution Root Organization

The root solution contains 42 projects and defines Debug and Release with x64 as its only platform. The original Obsidian vault is absent from this checkout. The CBOS repository is structured using the modern XML-based Visual Studio solution format: `Clovent.BusinessOperatingSystem.slnx`. The repository layout enforces strict separation between domain code, presentation hosts, build utilities, installers, and documentation:

```text
D:\CBOS\Repository\
├── .agents/                 # AI coding agent operational guidelines and domain rules
├── docs/                    # Authoritative technical, architectural, and operational documentation
├── installer/               # Inno Setup sources, templates, provisioner and candidate scripts
├── Clovent.BusinessOperatingSystem.slnx  # Canonical solution
├── src/                     # Application projects organized by bounded context
├── tests/                   # Automated test projects
├── README.md                # Master repository overview
├── CHANGELOG.md             # Semantic version history and release notes
└── AGENTS.md                # Single authoritative source of truth for engineering agents
```

---

## 2. Bounded Context Structure (`src/`)

Every business capability follows the 3-project Clean Architecture pattern:
$$\mathbf{src/Clovent.\{Context\}} \quad \longrightarrow \quad \mathbf{src/Clovent.\{Context\}.Application} \quad \longrightarrow \quad \mathbf{src/Clovent.\{Context\}.Infrastructure}$$

| Context / Project | Layer | Target Framework | Purpose & Contained Types |
| :--- | :--- | :---: | :--- |
| **`Clovent.Domain`** | Shared Core | `net10.0` | Shared domain primitives: `AggregateRoot<TId>`, `Entity<TId>`, `ValueObject`, `IDomainEvent`. |
| **`Clovent.Platform`** | Cross-Cutting | `net10.0` | Infrastructure abstractions: `ICircuitBreakerRegistry`, `ApplicationBootstrapper`, logging. |
| **`Clovent.Authentication`** | Domain | `net10.0` | `SessionToken`, `LoginAttempt`, `AuthenticationAuditEvent`. |
| **`Clovent.Authentication.Application`** | Application | `net10.0` | MediatR login commands, token queries, audit handlers. |
| **`Clovent.Authentication.Infrastructure`** | Persistence | `net10.0` | `AuthenticationDbContext`, entity configurations, migrations. |
| **`Clovent.Identity`** | Domain | `net10.0` | `User`, `Role`, `Permission`, `Organization`, `Company`, `Branch`. |
| **`Clovent.Identity.Application`** | Application | `net10.0` | User creation, role assignment, `IPermissionCache` abstraction. |
| **`Clovent.Identity.Infrastructure`** | Persistence | `net10.0` | `IdentityDbContext`, `MemoryPermissionCache`, migrations. |
| **`Clovent.MasterData`** | Domain | `net10.0` | `Terminal`, `Warehouse`, `Currency`, `UnitOfMeasure`, `NumberSequence`. |
| **`Clovent.MasterData.Application`** | Application | `net10.0` | Terminal commands, currency queries, sequence generators. |
| **`Clovent.MasterData.Infrastructure`** | Persistence | `net10.0` | `MasterDataDbContext`, migrations. |
| **`Clovent.Catalog`** | Domain | `net10.0` | `Category`, `Product`, `ProductVariant`, `Barcode`, `PricingTier`. |
| **`Clovent.Catalog.Application`** | Application | `net10.0` | Variant management, barcode scanning queries, price lookups. |
| **`Clovent.Catalog.Infrastructure`** | Persistence | `net10.0` | `CatalogDbContext`, migrations. |
| **`Clovent.Inventory`** | Domain | `net10.0` | `WarehouseStock`, `InventoryTransaction`, `InventoryAdjustment`. |
| **`Clovent.Inventory.Application`** | Application | `net10.0` | Stock receipt, issue, transfer, and adjustment commands. |
| **`Clovent.Inventory.Infrastructure`** | Persistence | `net10.0` | `InventoryDbContext`, migrations. |
| **`Clovent.Restaurant`** | Domain | `net10.0` | `Order`, `OrderLine`, `Payment`, `Shift`, `CashMovement`, `Customer`, `DiningArea`, `Table`, `OutboxMessage`. |
| **`Clovent.Restaurant.Application`** | Application | `net10.0` | Checkout commands, shift reconciliation, Outbox handlers. |
| **`Clovent.Restaurant.Infrastructure`** | Persistence | `net10.0` | `RestaurantDbContext`, `OutboxProcessor`, `ProtectedOperationalCacheStore`, `ProtectedContinuityJournalStore`. |
| **`Clovent.Desktop`** | Presentation | `net10.0-windows` | WinForms UI, DevExpress ribbon, `RestaurantPosForm`, `FirstRunWizardForm`, composition root (`Program.cs`). |

---

### Reviewed dependencies

- Inventory uses Catalog's product variant identifiers and Master Data's warehouse identifiers in its stock, adjustment and transfer contracts. Its application and persistence projects declare the domain references they use directly. Inventory does not depend on another context's application or persistence layer.
- Restaurant Application declares its Catalog, Inventory, Identity and Master Data references directly. Its Platform use is limited to execution scope, sync contracts, printer payloads and circuit breakers. Desktop composition and concrete persistence stay outside Restaurant Application.
- SolutionArchitectureTests assert the reviewed project reference sets, the allowed Restaurant Application Platform namespaces and the root x64 project inventory.

---

## 3. Test Suites Structure (tests/)

Test projects live under tests/. Each bounded context maintains matching unit, application, and infrastructure suites:
- `Clovent.<Context>.Tests`: Fast, in-memory domain aggregate tests.
- `Clovent.<Context>.Application.Tests`: MediatR handler pipeline and business rule tests.
- `Clovent.<Context>.Infrastructure.Tests`: SQLite in-memory integration tests and Outbox atomicity verification.
- `Clovent.Desktop.Tests`: UI formatting, layout docking, High-DPI typography, and workstation test isolation tests (`WorkstationStartupVerificationTests`).

---

## 4. Release tooling

Desktop development tests skip the release tooling category by default. Antigravity can opt in with CBOS_RUN_RELEASE_TOOLING_TESTS=1 and select Category=ReleaseTooling. Set CBOS_TEST_PROVISIONER_ASSEMBLY to the compiled provisioner and CBOS_TEST_RELEASE_GUARD_DIR to the directory containing ScanReleasePackage.ps1 and SignReleaseArtifacts.ps1. An opted-in check reports any missing prerequisite explicitly. Installer generation, signing, Windows Sandbox qualification and deployment are separate release tasks.

---

## 5. Cross References
- [Environment Setup](environment-setup.md)
- [Build Guide](build.md)
- [Coding Guidelines](coding-guidelines.md)
- [System Architecture](../architecture/system-architecture.md)
