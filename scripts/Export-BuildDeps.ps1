<#
.SYNOPSIS
    Packs the ALPHACAM assemblies the CI build references into build-deps.zip.

.DESCRIPTION
    GitHub Actions runners have no ALPHACAM. The extension compiles against these assemblies
    from the ALPHACAM install folder (reference only: they are never shipped):

      AcamAddIns.dll, AcamAddInsInterface.dll, Interop.AlphaCAMMill.dll, Interop.AlphaCAMNesting.dll
      VERSIONS.txt   which ALPHACAM they came from

    CI expands the zip and builds with /p:AcamDir=<that folder>. If the extension later
    references another ALPHACAM assembly, add it to $assemblies here and to the .csproj.

    Upload the zip as an asset of the 'build-deps' release in this (private) repository:

      gh release create build-deps build-deps.zip --title "Build dependencies" --notes "Used by CI" --prerelease
      gh release upload build-deps build-deps.zip --clobber      # to replace it later

    Re-run this after an ALPHACAM update.

.EXAMPLE
    .\Export-BuildDeps.ps1
    .\Export-BuildDeps.ps1 -AcamVersion 2026     # a specific installed version (default: the newest)
    .\Export-BuildDeps.ps1 -AcamDir 'E:\Acam2026' -OutFile C:\Temp\build-deps.zip
#>
[CmdletBinding()]
param(
    # ALPHACAM install folder. Default: found in the registry with Get-AlphacamPaths.ps1.
    [string] $AcamDir,
    [string] $AcamVersion,
    [string] $OutFile = (Join-Path $PSScriptRoot '..\build-deps.zip')
)

$ErrorActionPreference = 'Stop'
$assemblies = 'AcamAddIns.dll', 'AcamAddInsInterface.dll', 'Interop.AlphaCAMMill.dll', 'Interop.AlphaCAMNesting.dll'

if (-not $AcamDir) {
    . "$PSScriptRoot\AlphacamVersion.ps1"
    $acam = Resolve-AlphacamVersion -Version $AcamVersion
    $AcamDir = $acam.InstallDir
    Write-Host "Using ALPHACAM $($acam.Version) in $AcamDir"
}
$acamExe = Join-Path $AcamDir 'Acam.exe'
if (-not (Test-Path $acamExe)) { throw "Acam.exe not found in '$AcamDir'. Use -AcamDir." }

$staging = Join-Path ([IO.Path]::GetTempPath()) ("acam-am-deps-{0}" -f [guid]::NewGuid())
try {
    New-Item -ItemType Directory -Force $staging | Out-Null
    foreach ($name in $assemblies) {
        $file = Join-Path $AcamDir $name
        if (-not (Test-Path $file)) { throw "$name not found in $AcamDir." }
        Copy-Item $file $staging
    }

    $acamVersion = (Get-Item $acamExe).VersionInfo.ProductVersion
    $lines = @("ALPHACAM reference assemblies from $AcamDir (Acam.exe $acamVersion)", "Created $(Get-Date -Format s)")
    $lines += $assemblies | ForEach-Object { "  $_  $([Reflection.AssemblyName]::GetAssemblyName((Join-Path $staging $_)).Version)" }
    $lines | Set-Content (Join-Path $staging 'VERSIONS.txt')

    $OutFile = [IO.Path]::GetFullPath($OutFile)
    if (Test-Path $OutFile) { Remove-Item $OutFile }
    Compress-Archive -Path "$staging\*" -DestinationPath $OutFile
    Write-Host "Wrote $OutFile ($([math]::Round((Get-Item $OutFile).Length / 1MB, 1)) MB), ALPHACAM $acamVersion"
} finally {
    Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue
}
