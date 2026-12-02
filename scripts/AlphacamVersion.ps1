# Dot-source this from a script that needs an installed ALPHACAM version:
#
#   . "$PSScriptRoot\AlphacamVersion.ps1"
#   $acam = Resolve-AlphacamVersion -Version $AcamVersion     # '' = newest installed
#   $acam.Version; $acam.InstallDir
#
# Uses Get-AlphacamPaths.ps1 from the docs submodule (registry lookup, ALPHACAM_API.md section 1),
# so no ALPHACAM path or version is hard-coded.

function Resolve-AlphacamVersion {
    param([string] $Version)

    $tool = Join-Path $PSScriptRoot '..\docs\ALPHACAM\ALPHACAM-md-files\tools\Get-AlphacamPaths.ps1'
    if (-not (Test-Path $tool)) {
        throw "$tool not found. Run 'git submodule update --init'."
    }

    $installed = @(& $tool -ErrorAction SilentlyContinue | Where-Object { $_.InstallDir -and (Test-Path $_.AcamExe) })
    if ($installed.Count -eq 0) { throw 'No ALPHACAM installation was found in the registry.' }

    if ($Version) {
        $match = $installed | Where-Object { $_.Version -eq $Version } | Select-Object -First 1
        if (-not $match) {
            throw "ALPHACAM $Version is not installed. Installed: $(($installed.Version) -join ', ')."
        }
        return $match
    }

    # Get-AlphacamPaths.ps1 returns the newest first.
    $newest = $installed[0]
    if ($installed.Count -gt 1) {
        Write-Host "Using the newest ALPHACAM, $($newest.Version). Installed: $(($installed.Version) -join ', '). Pick another with -AcamVersion."
    }
    return $newest
}
