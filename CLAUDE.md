# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## ALPHACAM API
This project is an ALPHACAM **Automation Manager extension** written in C# (.NET Framework 4.7.2).
- Read `docs/ALPHACAM/ALPHACAM-md-files/ALPHACAM_AUTOMATION_MANAGER.md` (§4 *Events and extensions*, §5 *Class reference*) before writing or changing code that uses Automation Manager objects. For the wider ALPHACAM API (`App`, drawings, geometry), read `ALPHACAM_API.md`.
- Before using any API member, grep `docs/ALPHACAM/ALPHACAM-md-files/ALPHACAM_AUTOMATION_MANAGER.md` or `ALPHACAM_API_REFERENCE.md` to confirm it exists and to check its exact signature. Do not invent member names. The .NET enum names have no VBA prefix (`AutomationManagerExtensionDataRowType.Boolean`, not `..._Boolean`).
- Never hard-code ALPHACAM paths or versions. Resolve them with `docs/ALPHACAM/ALPHACAM-md-files/tools/Get-AlphacamPaths.ps1` (or the registry), as described in §1 of `ALPHACAM_API.md`.
- Installers are always Inno Setup. Follow `docs/ALPHACAM/ALPHACAM-md-files/ALPHACAM_INSTALLER.md` §13 (Automation Manager extensions). This plugin's type is already decided (see *Installer and CI*).
- No UI: Automation Manager can run unattended. Don't show message boxes or forms. Report problems with `AutomationManagerExtension.AddError` or by throwing (the shim reports the exception).

`docs/ALPHACAM/ALPHACAM-md-files` is a git submodule; run `git submodule update --init` if it is empty.

## What it does

Simplifies toolpath geometry (path reduction) as a post-processing step in Automation Manager. It is the migration of the legacy `AcamCaptiveAire` extension (Azure DevOps) onto this project's shim + COM structure.

After a material is nested (`AfterNestingMaterial`) it reads three settings rows (matched by caption, as in the legacy `.arb`): **Tolerance** (default 0.005), **Generate Reports (pre-optimisation)** and **Optimisation Type** (`None` | `Common Line Cutting` | `Linear`; default `None`). It then optionally outputs the nested reports to `<report folder>\<job>\ReportsPreOptimisation`, and optimises the nested sheets' toolpaths:

- **Linear**: explode and break toolpaths, delete those outside the sheet, delete cuts that lie on another cut, join straight cuts end to end, then order them (outside to inside, parallel cuts together, nearest next).
- **Common Line Cutting**: run the separate ALPHACAM macro `CommonLineCut.Events.CommonLineCut` (not part of this repository), then break toolpaths at the sheet edge and delete everything outside the sheet.

The extension is licensed by ALPHACAM named option 387 `captiveaire` (`Settings.LicenseAccessCode/LicenseName`); without it nothing runs and an error is reported.

## Commands

All scripts are PowerShell (`pwsh`). Run the tests after every change; what they can't reach (anything that uses Automation Manager objects) still has to be checked in ALPHACAM.

```powershell
.\scripts\Test.ps1                       # build Release, run the xUnit tests and the repository checks (VS Code task "Run Tests")
.\scripts\Test.ps1 -SkipBuild -Filter 'FullyQualifiedName~JobLog'
.\scripts\Build.ps1                      # Release -> bin\Release + bin\Tests\Release (default VS Code build task)
.\scripts\Build.ps1 -Configuration Debug
.\scripts\Build.ps1 -Project PathReducer      # the extension only
.\scripts\Register.ps1                   # copy the shim + RegAsm /codebase bin\Release (self-elevates, UAC prompt)
.\scripts\Unregister.ps1
.\scripts\Build-Installer.ps1            # Release -> bin\Package, stage installer\dist, ISCC -> installer\Output\PathReducer_<version>_Setup.exe
.\scripts\Export-BuildDeps.ps1           # build-deps.zip for CI (see below)
```

- Requires the .NET SDK 8+ (no Visual Studio needed) and ALPHACAM 2026 or later. Inno Setup 6.3+ for the installer, Pester 5.5+ for the repository checks.
- A running ALPHACAM locks `bin\Release\PathReducer.dll` once Automation Manager has used it, so the build fails until ALPHACAM is closed. `Build-Installer.ps1` builds into `bin\Package` to avoid this.
- No ALPHACAM path or version is hard-coded. `src/PathReducer/FindAlphacam.props` finds `AcamDir` in the registry: the newest installed version from 2026 to 2040, or `/p:AcamVersion=<year>`. `/p:AcamDir=<folder>` overrides it (CI passes the expanded `build-deps.zip`). Keep the range in step with `MinAcamVer`/`MaxAcamVer` in the `.iss` (a repository check enforces it).
- `AddInVersion` (four-part) sets the DLL's file version. Keep `AssemblyVersion` at 1.0.0.0: the COM registration names it.

## Architecture

Automation Manager runs extensions as VBA macros. At start-up it loads every `.arb` in `<ALPHACAM>\SysMacro\AutomationManager\AutomationManagerExtensions\*\` and `<LICOMDIR>\AutomationManagerExtensions\*\` and calls `App.Run "<VBA project>.Events.AutomationManager..."` for each event. It keys extensions by **VBA project name**.

- **The shim** (`shim/PathReducer.arb`, VBA project `PathReducer`, module `Events`, source in `shim/Events.bas`) has no logic. It reads its project name at run time (`Err.Source`; `App.Frame.PathOfThisAddin2` returns Automation Manager's own DLL during these calls), runs `CreateObject("PathReducer.Extension")`, calls `Attach App` once, and forwards each event. Errors are passed to `AddError` and appended to `%TEMP%\AutomationManagerShim.log`; it never shows a message box.
- **Never edit the `.arb` in the VBA editor or rename it.** It was made by the `new-automation-manager-plugin` skill from its shim container, with only the project name changed. ALPHACAM runs the compiled code saved in it and rejects an `.arb` whose compiled code was removed. If `Events.bas` must change, re-save the container in the skill and regenerate (`New-ShimArb.ps1` in the skill's `shim\` folder), then copy the new `.arb` and `Events.bas` here.
- **The extension** (`Extension.cs`): `IExtension` is an IDispatch interface with one method per event (the VBA event name without `AutomationManager`). `Extension` implements it with `[ProgId("PathReducer.Extension")]` and fixed GUIDs. Never change the ProgID or GUIDs (a repository check pins them).
- **COM-visible signatures use only `object`, `string`, `int`, `bool`.** RegAsm loads the DLL from its install folder, where `AcamAddIns.dll` isn't, so an ALPHACAM type in a signature breaks registration. Cast inside: Automation Manager's objects arrive as the real `Alphacam.AddIns` types (`(AutomationManagerJob)job`), and `App` arrives as a COM object (`(AlphaCAMMill.App)App`).
- `NestingComplete` (unused) returns `[return: MarshalAs(UnmanagedType.IDispatch)]` so that `null` reaches VBA as `Nothing`.
- `Initialise` sets the name, description and `ExtensionVersion`, and adds the settings rows (Optimisation Type is a `CustomList` whose items are in `ConfigurationData1`, separated by `;`) (`AutomationManagerExtensionDataRow` + `Add...Value(default, uniqueKey)`). Raise `Settings.ExtensionVersion` when you add, remove or change a row. Never change a row's unique key: saved settings would be lost. `SetProcessingData` gets the rows back with `UserValue` (text) for the job being processed; match rows by `Caption`.
- ALPHACAM's assemblies (`AcamAddIns`, `AcamAddInsInterface`, `Interop.AlphaCAMMill`) are referenced with `Private=false` and never shipped. They keep assembly version 1.0.0.0 across releases, so one DLL works in every ALPHACAM version; the CLR loads them from the running ALPHACAM's folder. Check this again after an ALPHACAM upgrade. A new ALPHACAM reference goes in the `.csproj` and in `Export-BuildDeps.ps1` (a repository check enforces it).
- **Events not forwarded yet**: `BeforePartMachining`, `AfterPartMachining`, `Before/AfterReportsGeneration`, `AfterReadFileInformation` and the CDM events, because no sample shows their parameters. `BeforeOutputNc`/`AfterOutputNc` are forwarded but were not seen firing in the first test run (ALPHACAM 2026). Confirm an event in ALPHACAM before you rely on it.

**Layout.** `Extension.cs` only casts the objects and calls `Acam\OptimisationRunner`. Everything else is split so the logic can be tested:

- Pure (no ALPHACAM or WPF types, unit-tested): `Settings.cs`, `ReportPaths.cs`, `Geometry\` (`Point2D`, `Segment2D`, `Rect2D`, `GeometryMath`) and `Optimisation\` (`OverlapDetector`, `JoinMatcher`, `CutOrderPlanner`). Put new logic that doesn't need ALPHACAM in such files.
- ALPHACAM-facing (`Acam\`, not testable without ALPHACAM): `LinearCutOptimiser`, `CommonLineCutter`, `ReportExporter`, `OptimisationRunner`, plus `ComScope` (releases COM objects; replaces the legacy `COMPool`), `ViewUpdateSuspender`, `NestSheetReader` and `AcamGeometry` (reads ALPHACAM objects into the pure types). Wrap every COM object you get in a `ComScope`.
- Problems go through `IProblemReporter` (the extension implements it with `AddError`). Never show a message box.

## Tests

- `tests/PathReducer.Tests` (xUnit, net472, x64) tests the pure helpers and the COM contract by reflection (ProgID, IDispatch, no ALPHACAM types in `IExtension`, `NestingComplete` marshalling). ALPHACAM's assemblies aren't in the test output, so a test must not run code that touches `Alphacam.AddIns` types.
- `tests/Repository.Tests.ps1` (Pester 5.5+) checks what must agree across files: the shim's VBA project name, ProgID, GUIDs, every shim call has an `IExtension` method, references, the version range (props vs `.iss`), shipped files, the development registration and CI.

## Installer and CI

- This is a **Customer Paid Plugin**. `installer/PathReducer.iss` is the `ALPHACAM_INSTALLER.md` §13 template; edit only its section 1. The installer puts the DLL and the shim in `<LICOMDIR>\AutomationManagerExtensions\PathReducer` and registers the DLL for COM. Every ALPHACAM (2026–2040) that uses that LICOMDIR offers the extension. Keep `AppGuid` unchanged, or upgrades and uninstall break.
- `Register.ps1` copies the shim to the same kind of folder for the chosen ALPHACAM and registers `bin\<Config>` for COM. COM has one registration per computer: the last `Register.ps1` or installer run wins. `Unregister.ps1` leaves an installed copy's registration alone.
- `Build-Installer.ps1` builds with `-Project PathReducer` and stages `$ship` (the DLL and the shim) into `installer\dist`. When the extension needs a third-party DLL, add it to `$ship`.
- `.github/workflows/tests.yml` runs `Test.ps1 -RequirePester` on pushes to `main`, pull requests, and as a reusable workflow; `build.yml`'s `build` job needs it, so a failing test stops a release or nightly. Both run on `windows-2025` with `actions/setup-dotnet`.
- Runners have no ALPHACAM. CI downloads `build-deps.zip` (ALPHACAM's reference assemblies) from the `build-deps` release and builds with `/p:AcamDir=<folder>`. Regenerate it with `Export-BuildDeps.ps1` and re-upload it after an ALPHACAM update.
