<#
.SYNOPSIS
    Builds and runs the tests: the xUnit tests and the repository checks (Pester).

.DESCRIPTION
    1. Builds the solution (extension and tests) for the configuration, unless -SkipBuild.
    2. Runs tests\PathReducer.Tests (xUnit) with dotnet test. These test everything in the
       extension that runs without ALPHACAM, and the COM contract the shim relies on.
    3. Runs tests\Repository.Tests.ps1 with Pester 5: checks that files which must agree
       (shim name, ProgID, GUIDs, version range, shipped files, ...) do.

    Results go to TestResults\ (TRX from xUnit, NUnit XML from Pester).
    Exit code 0 when everything passed.

    Pester 5 is needed for step 3. Without it the step is skipped with a warning, unless
    -RequirePester (CI). Install it with:
        Install-Module Pester -MinimumVersion 5.5 -Scope CurrentUser -Force -SkipPublisherCheck

.EXAMPLE
    .\Test.ps1                                   # Release
    .\Test.ps1 -Configuration Debug
    .\Test.ps1 -SkipBuild -Filter 'FullyQualifiedName~JobLog'
    .\Test.ps1 -MSBuildArgs '/p:AcamDir=C:\deps'
#>
[CmdletBinding()]
param(
    [ValidateSet('Release', 'Debug')]
    [string] $Configuration = 'Release',
    [switch] $SkipBuild,
    # dotnet test --filter expression. The repository checks always run.
    [string] $Filter,
    [switch] $RequirePester,
    [switch] $SkipPester,
    [string[]] $MSBuildArgs = @()
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$results = Join-Path $root 'TestResults'
New-Item -ItemType Directory -Force $results | Out-Null
$failed = $false

# 1. Build
if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'Build.ps1') -Configuration $Configuration -MSBuildArgs $MSBuildArgs
    if ($LASTEXITCODE -ne 0) { throw "Build failed (exit code $LASTEXITCODE)." }
}

# 2. xUnit tests
Write-Host "`n=== .NET tests ($Configuration) ===" -ForegroundColor Cyan
$testArgs = @('test', (Join-Path $root 'tests\PathReducer.Tests\PathReducer.Tests.csproj'), '-c', $Configuration,
    '--no-build', '-nologo', '--logger', 'console;verbosity=normal',
    '--logger', 'trx;LogFileName=dotnet-tests.trx', '--results-directory', $results)
if ($Filter) { $testArgs += @('--filter', $Filter) }
& dotnet @testArgs @MSBuildArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host ".NET tests failed (exit code $LASTEXITCODE)." -ForegroundColor Red
    $failed = $true
}

# 3. Repository checks
if (-not $SkipPester) {
    $pester = Get-Module Pester -ListAvailable | Where-Object { $_.Version -ge [version]'5.5' } |
        Sort-Object Version -Descending | Select-Object -First 1
    if (-not $pester) {
        $message = 'Pester 5.5+ is not installed, so the repository checks (tests\Repository.Tests.ps1) did not run. ' +
            'Install-Module Pester -MinimumVersion 5.5 -Scope CurrentUser -Force -SkipPublisherCheck'
        if ($RequirePester) { throw $message }
        Write-Warning $message
    } else {
        Write-Host "`n=== Repository checks (Pester $($pester.Version)) ===" -ForegroundColor Cyan
        Import-Module $pester -Force
        $config = New-PesterConfiguration
        $config.Run.Path = Join-Path $root 'tests\Repository.Tests.ps1'
        $config.Run.PassThru = $true
        $config.Output.Verbosity = 'Detailed'
        $config.TestResult.Enabled = $true
        $config.TestResult.OutputFormat = 'NUnitXml'
        $config.TestResult.OutputPath = Join-Path $results 'repository-tests.xml'
        $run = Invoke-Pester -Configuration $config
        if ($run.FailedCount -gt 0 -or $run.Result -ne 'Passed') {
            Write-Host "Repository checks failed ($($run.FailedCount) failed)." -ForegroundColor Red
            $failed = $true
        }
    }
}

if ($failed) {
    Write-Host "`nTESTS FAILED" -ForegroundColor Red
    exit 1
}
Write-Host "`nAll tests passed. Results: $results" -ForegroundColor Green
exit 0
