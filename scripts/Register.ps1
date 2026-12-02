<#
.SYNOPSIS
    Makes Automation Manager offer the Path Reducer extension from this build (asks for administrator rights if needed).

.DESCRIPTION
    1. Copies the shim, shim\PathReducer.arb, to where Automation Manager looks for extensions
       (Customer Paid Plugin, the same place the installer uses):
         <LICOMDIR>\AutomationManagerExtensions\PathReducer\
    2. Registers bin\<Configuration>\PathReducer.dll for COM with 64-bit RegAsm /codebase, so the
       shim's CreateObject("PathReducer.Extension") loads the DLL from bin.

    COM keeps one registration per computer: the last Register.ps1 or installer run wins.
    Restart ALPHACAM afterwards; Automation Manager reads the extensions when it starts.

    The ALPHACAM version is found in the registry (Get-AlphacamPaths.ps1): the newest installed
    one unless -AcamVersion names another.

.EXAMPLE
    .\Register.ps1                        # bin\Release, newest ALPHACAM
    .\Register.ps1 -Configuration Debug   # then attach the debugger to Acam.exe
    .\Register.ps1 -AcamVersion 2027
#>
[CmdletBinding()]
param(
    [ValidateSet('Release', 'Debug')]
    [string] $Configuration = 'Release',
    [string] $DllPath,
    # Installed ALPHACAM major version, e.g. 2026. Default: the newest installed.
    [string] $AcamVersion,
    # Internal: set before the script re-runs itself elevated.
    [string] $ExtensionsDir
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

if (-not $ExtensionsDir) {
    . "$PSScriptRoot\AlphacamVersion.ps1"
    $acam = Resolve-AlphacamVersion -Version $AcamVersion
    $AcamVersion = $acam.Version
    if (-not $acam.LicomdirDir) { throw 'LICOMDIR was not found in the registry (HKLM\SOFTWARE\Hexagon\ALPHACAM\ALPHACAM\LICOMDIR).' }
    $ExtensionsDir = Join-Path $acam.LicomdirDir 'AutomationManagerExtensions'
}

if (-not $DllPath) { $DllPath = Join-Path $root "bin\$Configuration\PathReducer.dll" }
if (-not (Test-Path $DllPath)) { throw "Extension not found: $DllPath - build the $Configuration configuration first." }
$DllPath = (Resolve-Path $DllPath).Path
$shim = Join-Path (Split-Path $DllPath) 'PathReducer.arb'
if (-not (Test-Path $shim)) { throw "The shim is missing next to the DLL: $shim" }

# Program Files and HKEY_CLASSES_ROOT need administrator rights; re-launch elevated if necessary.
. "$PSScriptRoot\Elevation.ps1"
$PSBoundParameters['DllPath'] = $DllPath
$PSBoundParameters['ExtensionsDir'] = $ExtensionsDir
Invoke-SelfElevated -ScriptPath $PSCommandPath -BoundParameters $PSBoundParameters

$folder = Join-Path $ExtensionsDir 'PathReducer'
New-Item -ItemType Directory -Force $folder | Out-Null
Copy-Item $shim $folder -Force
Write-Host "Shim: $(Join-Path $folder 'PathReducer.arb')"

$regasm = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'
# RA0000 (no strong name) is expected with /codebase.
& $regasm /nologo /codebase $DllPath | Where-Object { $_ -notmatch 'RA0000' } | Out-Host
if ($LASTEXITCODE -ne 0) { throw "RegAsm failed (exit code $LASTEXITCODE)." }

Write-Host "Registered PathReducer.Extension -> $DllPath"
Write-Host 'Restart ALPHACAM, open Automation Manager and add "Path Reducer" to a configuration setting.'
