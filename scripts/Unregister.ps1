<#
.SYNOPSIS
    Removes what Register.ps1 did: the shim folder and the COM registration (asks for administrator rights if needed).

.DESCRIPTION
    Deletes the PathReducer shim folder (Customer Paid Plugin location) of the chosen ALPHACAM
    version and removes the COM registration of PathReducer.Extension, wherever it points.
    Don't use it to remove an installed copy: uninstall that from Apps & features.

.EXAMPLE
    .\Unregister.ps1
    .\Unregister.ps1 -AcamVersion 2027
#>
[CmdletBinding()]
param(
    # Installed ALPHACAM major version, e.g. 2026. Default: the newest installed.
    [string] $AcamVersion,
    # Internal: set before the script re-runs itself elevated.
    [string] $ExtensionsDir
)

$ErrorActionPreference = 'Stop'

if (-not $ExtensionsDir) {
    . "$PSScriptRoot\AlphacamVersion.ps1"
    $acam = Resolve-AlphacamVersion -Version $AcamVersion
    if (-not $acam.LicomdirDir) { throw 'LICOMDIR was not found in the registry (HKLM\SOFTWARE\Hexagon\ALPHACAM\ALPHACAM\LICOMDIR).' }
    $ExtensionsDir = Join-Path $acam.LicomdirDir 'AutomationManagerExtensions'
}

. "$PSScriptRoot\Elevation.ps1"
$PSBoundParameters['ExtensionsDir'] = $ExtensionsDir
Invoke-SelfElevated -ScriptPath $PSCommandPath -BoundParameters $PSBoundParameters

$folder = Join-Path $ExtensionsDir 'PathReducer'
if (Test-Path $folder) {
    Remove-Item $folder -Recurse -Force
    Write-Host "Removed $folder"
} else {
    Write-Host "No shim folder: $folder"
}

# The registered DLL, from the class's CodeBase; RegAsm /unregister removes every key it wrote.
$regasm = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'
$clsidKey = 'Registry::HKEY_CLASSES_ROOT\CLSID\{3721A225-7380-466D-828B-FD24A15039D9}\InprocServer32'
$codeBase = (Get-ItemProperty $clsidKey -ErrorAction SilentlyContinue).CodeBase
$dll = if ($codeBase) { ([uri]$codeBase).LocalPath }
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ($dll -and -not $dll.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) {
    Write-Warning "PathReducer.Extension is registered to $dll, not to this repository's build, so it was left alone. Uninstall that copy from Apps & features."
} elseif ($dll -and (Test-Path $dll)) {
    & $regasm /nologo /unregister $dll | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "RegAsm /unregister failed (exit code $LASTEXITCODE)." }
    Write-Host "Unregistered $dll"
} else {
    # The DLL is gone: remove the keys RegAsm wrote by hand.
    foreach ($key in 'HKEY_CLASSES_ROOT\PathReducer.Extension', 'HKEY_CLASSES_ROOT\CLSID\{3721A225-7380-466D-828B-FD24A15039D9}') {
        if (Test-Path "Registry::$key") { Remove-Item "Registry::$key" -Recurse -Force; Write-Host "Removed $key" }
    }
    if (-not $codeBase) { Write-Host 'PathReducer.Extension was not registered.' }
}
Write-Host 'Restart ALPHACAM.'
