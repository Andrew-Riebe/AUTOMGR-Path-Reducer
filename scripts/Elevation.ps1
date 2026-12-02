# Dot-source this from a script that needs administrator rights:
#
#   . "$PSScriptRoot\Elevation.ps1"
#   Invoke-SelfElevated -ScriptPath $PSCommandPath -BoundParameters $PSBoundParameters
#
# If the current process is not elevated, the script is started again as
# administrator (one UAC prompt). This process waits, prints the elevated run's
# output, and exits with its exit code, so it works inside VS Code tasks.

function Test-IsAdministrator {
    ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
        [Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Invoke-SelfElevated {
    param(
        [Parameter(Mandatory)] [string] $ScriptPath,
        [Parameter(Mandatory)] [hashtable] $BoundParameters
    )

    if (Test-IsAdministrator) { return }

    $log = Join-Path ([IO.Path]::GetTempPath()) ("acam-addin-{0}.log" -f [guid]::NewGuid())

    # Rebuild the parameter list for the elevated run.
    $argText = foreach ($entry in $BoundParameters.GetEnumerator()) {
        if ($entry.Value -is [switch]) {
            if ($entry.Value) { "-$($entry.Key)" }
        } else {
            "-$($entry.Key) '$($entry.Value -replace "'", "''")'"
        }
    }

    $command = "& { try { & '$($ScriptPath -replace "'", "''")' $($argText -join ' ') *>&1 | Out-File -LiteralPath '$log' -Encoding utf8; exit `$LASTEXITCODE } catch { `$_ | Out-File -LiteralPath '$log' -Append -Encoding utf8; exit 1 } }"
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))

    Write-Host 'Administrator rights are needed - accept the UAC prompt...'
    try {
        $process = Start-Process -FilePath (Get-Process -Id $PID).Path -Verb RunAs -Wait -PassThru -WindowStyle Hidden `
            -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encoded
    } catch {
        Write-Error 'Elevation was cancelled.'
        exit 1
    }

    if (Test-Path $log) {
        Get-Content -LiteralPath $log | Write-Host
        Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
    }
    exit $process.ExitCode
}
