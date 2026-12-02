<#
.SYNOPSIS
    Builds the Path Reducer extension and its tests with the .NET SDK.

.DESCRIPTION
    The extension targets net472 (Automation Manager runs in ALPHACAM's .NET Framework 4.x).
    Any .NET SDK 8 or later builds it; the .NET Framework 4.7.2 targeting pack comes from NuGet.
    ALPHACAM's assemblies are found through src\PathReducer\FindAlphacam.props (registry), or /p:AcamDir=.

.EXAMPLE
    .\Build.ps1                      # Release: extension (bin\Release) and tests (bin\Tests\Release)
    .\Build.ps1 -Configuration Debug
    .\Build.ps1 -Rebuild
    .\Build.ps1 -Project PathReducer   # the extension only
    .\Build.ps1 -MSBuildArgs '/p:AcamVersion=2026'
#>
[CmdletBinding()]
param(
    [ValidateSet('Release', 'Debug')]
    [string] $Configuration = 'Release',
    [switch] $Rebuild,
    # Build one project (and what it depends on).
    [ValidateSet('', 'PathReducer', 'PathReducer.Tests')]
    [string] $Project = '',
    # Extra MSBuild arguments, e.g. '/p:AcamDir=C:\deps'
    [string[]] $MSBuildArgs = @()
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET SDK not found. Install it: winget install Microsoft.DotNet.SDK.10'
}

$target = switch ($Project) {
    ''                  { Join-Path $root 'AUTOMGR-Path-Reducer.slnx' }
    'PathReducer'       { Join-Path $root 'src\PathReducer\PathReducer.csproj' }
    'PathReducer.Tests' { Join-Path $root 'tests\PathReducer.Tests\PathReducer.Tests.csproj' }
}

$buildArgs = @('build', $target, '-c', $Configuration, '-nologo', '-v', 'minimal')
if ($Rebuild) { $buildArgs += '--no-incremental' }
& dotnet @buildArgs @MSBuildArgs
exit $LASTEXITCODE
