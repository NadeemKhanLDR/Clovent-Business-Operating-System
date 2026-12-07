# CBOS Build & Compilation Guide

| Attribute | Details |
| :--- | :--- |
| **Area** | Build Engineering & Compilation Pipelines |
| **Audience** | Software Developers, Build Engineers, CI/CD Maintainers |
| **Last Reviewed Version** | CBOS 1.2.2 |
| **Status** | **PROCEDURAL STANDARD** |
| **Classification** | **PUBLIC-SAFE** |

---

## 1. Canonical Build Commands Reference

All commands listed below have been verified against the CBOS repository and solution file (`Clovent.BusinessOperatingSystem.slnx`). Execute these commands from the root directory of the repository:

The solution supports Debug | x64 and Release | x64. Select x64 in Visual Studio for both configurations.

### 1.1 Dependency Restoration
```powershell
dotnet restore Clovent.BusinessOperatingSystem.slnx -p:Platform=x64
```

### 1.2 Debug Build (Local Development & Incremental Testing)
```powershell
dotnet build Clovent.BusinessOperatingSystem.slnx -c Debug -p:Platform=x64
```
- **Policy:** Zero warnings and zero errors tolerated (`TreatWarningsAsErrors = true`).

### 1.3 Release Build (Optimization & Pre-Publish Verification)
```powershell
dotnet build Clovent.BusinessOperatingSystem.slnx -c Release -p:Platform=x64
```
- **Policy:** Optimized compiler IL emission, dead code elimination, 0 warnings, 0 errors.

### 1.4 Automated Test Suite Execution
```powershell
# Provisioner parser tests require a compiled assembly. This only builds the tool.
dotnet build installer/Clovent.Installer.Provisioner/Clovent.Installer.Provisioner.csproj -c Release

# Run the 21 test projects in the canonical solution.
dotnet test Clovent.BusinessOperatingSystem.slnx -c Release --no-build -p:Platform=x64

# Run targeted Desktop tests:
dotnet test tests\Clovent.Desktop.Tests\Clovent.Desktop.Tests.csproj -c Release -p:Platform=x64

# Run startup verification & workstation test isolation tests:
dotnet test tests\Clovent.Desktop.Tests\Clovent.Desktop.Tests.csproj --filter "FullyQualifiedName~WorkstationStartupVerificationTests" -p:Platform=x64
```

When using external build output for the provisioner, set
CBOS_TEST_PROVISIONER_ASSEMBLY to the built Clovent.Installer.Provisioner.dll.
Leave CBOS_TEST_SQL_CONNECTION unset unless it names an explicitly disposable, seeded database.

### 1.5 Publishing Self-Contained Desktop Client (`win-x64`)
Publishes a self-contained executable package requiring zero pre-installed .NET runtimes on target workstations:

```powershell
dotnet publish src\Clovent.Desktop\Clovent.Desktop.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -o artifacts\release\Clovent.BusinessOperatingSystem-win-x64
```

### 1.6 Running Automated Security & Hygiene Scan (ReleaseGuard)
```powershell
powershell -ExecutionPolicy Bypass -File tools\ReleaseGuard\ScanReleasePackage.ps1 `
    -ReleaseDir artifacts\release\Clovent.BusinessOperatingSystem-win-x64
```

---

## 2. Compilation Flags & Project Properties

- **`<ApplicationHighDpiMode>PerMonitorV2</ApplicationHighDpiMode>`**: Configures Windows PerMonitorV2 High-DPI mode on `Clovent.Desktop`.
- **`<ForceDesignerDPIUnaware>true</ForceDesignerDPIUnaware>`**: Deliberate host setting preventing repeated Visual Studio Designer coordinate multiplication.
- **`<Nullable>enable</Nullable>`**: Enforces C# 13 nullable reference types across all projects.
- **`<ImplicitUsings>enable</ImplicitUsings>`**: Enables global usings for standard .NET namespaces.

---

## 3. Cross References
- [Environment Setup](environment-setup.md)
- [Project Structure](project-structure.md)
- [Testing Strategy](../testing/testing-strategy.md)
- [Release Process](../release/release-process.md)
- [ReleaseGuard Documentation](../release/releaseguard.md)
