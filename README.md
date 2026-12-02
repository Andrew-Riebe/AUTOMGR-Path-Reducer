# Path Reducer

An ALPHACAM Automation Manager extension (.NET Framework 4.7.2) for ALPHACAM 2026 and later. Simplifies toolpath geometry (path reduction) as a post-processing step in Automation Manager.

## How it works

Automation Manager runs extensions as VBA macros. This one has two parts:

- **The shim**, `shim/PathReducer.arb`: a generic VBA project named `PathReducer` with no logic of its own. Automation Manager loads it from its `AutomationManagerExtensions\PathReducer\` folder. The shim creates the COM class `PathReducer.Extension` and passes every event on to it. `shim/Events.bas` is its source.
- **The extension**, `src/PathReducer` → `PathReducer.dll`: the class `Extension` (`Extension.cs`), registered for COM with `RegAsm /codebase`.

In Automation Manager, add **Path Reducer** to a configuration setting. It has one setting:

| Setting | What it does |
|---|---|
| Enabled | Yes: when a job finishes, add a line to the job's processing log. No: do nothing. |

That starter behaviour is a placeholder. Replace it with the real feature, and describe each setting here.

## Getting started

Requirements:

- .NET SDK 8 or later (`winget install Microsoft.DotNet.SDK.10`). Visual Studio isn't needed.
- ALPHACAM 2026 or later (the build references `AcamAddIns.dll` from its install folder)
- PowerShell 7 (`pwsh`)
- Inno Setup 6.3+ for the installer: `winget install JRSoftware.InnoSetup`
- Pester 5.5+ for the repository checks: `Install-Module Pester -MinimumVersion 5.5 -Scope CurrentUser -Force -SkipPublisherCheck`

```powershell
git clone --recurse-submodules <this repository>
# or, in an existing clone:
git submodule update --init

.\scripts\Test.ps1                 # build Release and run all tests
.\scripts\Register.ps1             # copy the shim and register bin\Release for COM (UAC prompt)
```

Restart ALPHACAM, open **Automation Manager**, and add **Path Reducer** to a configuration setting. Process a job.

To debug, register the Debug build (`.\scripts\Register.ps1 -Configuration Debug`), start ALPHACAM, and attach a debugger to `Acam.exe` (.NET Framework code).

Close ALPHACAM before you rebuild: it locks the DLL once Automation Manager has loaded it.

## Commands

| Command | What it does |
|---|---|
| `.\scripts\Build.ps1 [-Configuration Debug] [-Rebuild] [-Project PathReducer]` | Build with the .NET SDK |
| `.\scripts\Test.ps1 [-SkipBuild] [-Filter '<dotnet test filter>']` | Build, then run the xUnit tests and the repository checks |
| `.\scripts\Register.ps1 [-Configuration Debug] [-AcamVersion <year>]` | Copy the shim and register the DLL for COM |
| `.\scripts\Unregister.ps1 [-AcamVersion <year>]` | Remove both |
| `.\scripts\Build-Installer.ps1` | Build `installer\Output\PathReducer_<version>_Setup.exe` |
| `.\scripts\Export-BuildDeps.ps1` | Create `build-deps.zip` for CI |

The same commands are VS Code tasks (*Terminal → Run Task*).

## Layout

```
shim/PathReducer.arb        the shim Automation Manager loads (VBA project PathReducer; binary, don't edit)
shim/Events.bas             its source, for reference
src/PathReducer/            the extension DLL
  Extension.cs              the COM class the shim calls (IExtension: one method per event)
  Settings.cs, JobLog.cs    pure helpers (no ALPHACAM types), tested by the xUnit tests
  FindAlphacam.props        finds ALPHACAM in the registry (no hard-coded paths)
tests/PathReducer.Tests/    xUnit tests
tests/Repository.Tests.ps1  Pester checks that files which must agree do
installer/                  Inno Setup script (Customer Paid Plugin)
docs/ALPHACAM/ALPHACAM-md-files   ALPHACAM API docs (git submodule)
```

## Installer

This is a **Customer Paid Plugin**. The installer puts the DLL and the shim in `<LICOMDIR>\AutomationManagerExtensions\PathReducer` and registers the DLL for COM. Every ALPHACAM (2026–2040) that uses that LICOMDIR offers the extension.

```powershell
.\scripts\Build-Installer.ps1                 # version from git: v1.2.0 tag -> 1.2.0
.\scripts\Build-Installer.ps1 -Version 1.3.0 -FileVersion 1.3.0.0
```

Silent install: `PathReducer_<version>_Setup.exe /VERYSILENT`.

## CI and releases

GitHub Actions (`.github/workflows`):

- `tests.yml` builds and tests every push to `main` and every pull request.
- `build.yml` builds the installer: a `v1.2.3` tag creates a release, a nightly schedule refreshes the `nightly` pre-release when `main` has changed, and a manual run always builds a nightly.

The runners have no ALPHACAM, so the build references ALPHACAM's assemblies from `build-deps.zip` on a release called `build-deps`. Create it once on a computer with ALPHACAM, and again after each ALPHACAM update:

```powershell
.\scripts\Export-BuildDeps.ps1
gh release create build-deps build-deps.zip --title "Build dependencies" --notes "Used by CI" --prerelease
# later: gh release upload build-deps build-deps.zip --clobber
```
