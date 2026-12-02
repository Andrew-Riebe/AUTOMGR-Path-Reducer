<#
.SYNOPSIS
    Builds the extension, stages the files to ship and compiles the Inno Setup installer.

.DESCRIPTION
    1. Builds Release into bin\Package. That folder is separate from bin\Release, so this works
       while ALPHACAM has the development build loaded.
    2. Stages exactly the files to ship into installer\dist (ALPHACAM_INSTALLER.md §13.2):
       the extension DLL and its shim, plus any third-party DLLs you add to $ship.
       No .pdb, and none of ALPHACAM's own assemblies.
    3. Compiles installer\PathReducer.iss into
       installer\Output\PathReducer_<version>_Setup.exe. ISCC warnings count as failures.

    Needs Inno Setup 6.3 or later (winget install JRSoftware.InnoSetup).

    The version comes from git unless you pass it:
      HEAD tagged v1.2.0          -> 1.2.0             (file version 1.2.0.0)
      5 commits after v1.2.0      -> 1.2.0-dev.5.<sha> (file version 1.2.0.5)
      no v* tag yet               -> 0.0.0-dev.<n>.<sha>

.EXAMPLE
    .\Build-Installer.ps1
    .\Build-Installer.ps1 -Version 1.3.0 -FileVersion 1.3.0.0
    .\Build-Installer.ps1 -SkipBuild                      # reuse bin\Package
    .\Build-Installer.ps1 -MSBuildArgs '/p:AcamDir=C:\deps'
#>
[CmdletBinding()]
param(
    [string] $Version,
    [string] $FileVersion,
    [switch] $SkipBuild,
    [string[]] $MSBuildArgs = @()
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$script = Join-Path $root 'installer\PathReducer.iss'

function Get-GitVersion {
    $describe = git -C $root describe --tags --match 'v[0-9]*' --long 2>$null
    if ($LASTEXITCODE -eq 0 -and $describe -match '^v(\d+)\.(\d+)\.(\d+)-(\d+)-g([0-9a-f]+)$') {
        $base = "$($Matches[1]).$($Matches[2]).$($Matches[3])"
        $commits = [int]$Matches[4]
        $sha = $Matches[5]
    } else {
        $base = '0.0.0'
        $commits = [int](git -C $root rev-list --count HEAD)
        $sha = git -C $root rev-parse --short HEAD
    }
    $text = if ($commits -eq 0 -and $base -ne '0.0.0') { $base } else { "$base-dev.$commits.$sha" }
    return @{ Version = $text; FileVersion = "$base.$([Math]::Min($commits, 65535))" }
}

if (-not $Version -or -not $FileVersion) {
    $git = Get-GitVersion
    if (-not $Version) { $Version = $git.Version }
    if (-not $FileVersion) { $FileVersion = $git.FileVersion }
}
if ($FileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$') {
    throw "FileVersion must have four numeric parts, e.g. 1.2.0.0 (got '$FileVersion')."
}
Write-Host "Version $Version (file version $FileVersion)"

# 1. Build
$buildDir = Join-Path $root 'bin\Package'
if (-not $SkipBuild) {
    $buildArgs = @("/p:AddInVersion=$FileVersion", "/p:InformationalVersion=$Version", "/p:OutDir=$buildDir\") + $MSBuildArgs
    # The extension only: bin\Package must not get the tests.
    & (Join-Path $PSScriptRoot 'Build.ps1') -Configuration Release -Rebuild -Project PathReducer -MSBuildArgs $buildArgs
    if ($LASTEXITCODE -ne 0) { throw "Build failed (exit code $LASTEXITCODE)." }
}

# 2. Stage exactly the files to ship
$stage = Join-Path $root 'installer\dist'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
$ship = 'PathReducer.dll', 'PathReducer.arb'
foreach ($item in $ship) {
    $source = Join-Path $buildDir $item
    if (-not (Test-Path $source)) { throw "Missing build output: bin\Package\$item" }
    Copy-Item $source (Join-Path $stage $item) -Recurse
}

# 3. Compile
$iscc = @(
    $env:ISCC
    (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 7_is1',
                      'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
                      'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1' -ErrorAction SilentlyContinue).InstallLocation |
        ForEach-Object { Join-Path $_ 'ISCC.exe' }
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) {
    throw 'Inno Setup (ISCC.exe) not found. Install it: winget install JRSoftware.InnoSetup'
}

$output = & $iscc "/DPluginVersion=$Version" $script 2>&1
$exitCode = $LASTEXITCODE
$output | ForEach-Object { "$_" } | Where-Object { $_ -match '^(Warning|Error)' -or $_ -match 'Successful compile' } | Write-Host
if ($exitCode -ne 0) {
    $output | Write-Host
    throw "Inno Setup failed (exit code $exitCode)."
}
$warnings = @($output | ForEach-Object { "$_" } | Where-Object { $_ -match '^Warning' })
if ($warnings.Count -gt 0) { throw "Inno Setup reported $($warnings.Count) warning(s); fix them (ALPHACAM_INSTALLER.md §6)." }

$setup = Join-Path $root "installer\Output\PathReducer_$($Version)_Setup.exe"
if (-not (Test-Path $setup)) { throw "Expected installer not found: $setup" }
Write-Host "Installer: $setup"
if ($env:GITHUB_OUTPUT) {
    "installer=$setup" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "version=$Version" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
}
