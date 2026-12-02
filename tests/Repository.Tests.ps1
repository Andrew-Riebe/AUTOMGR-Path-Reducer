# Repository checks (Pester 5): things in different files that must agree, which no
# compiler checks. Run with scripts\Test.ps1, or: Invoke-Pester tests\Repository.Tests.ps1
#
# The xUnit tests (tests\PathReducer.Tests) cover the extension's code; these cover
# the shim, the COM names, the build, the installer and CI.

BeforeAll {
    $root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
    $src = Join-Path $root 'src\PathReducer'
    $iss = Get-Content (Join-Path $root 'installer\PathReducer.iss') -Raw
    $props = Get-Content (Join-Path $src 'FindAlphacam.props') -Raw
    [xml] $csproj = Get-Content (Join-Path $src 'PathReducer.csproj') -Raw
    $extension = Get-Content (Join-Path $src 'Extension.cs') -Raw
    $events = Get-Content (Join-Path $root 'shim\Events.bas') -Raw
    $arbBytes = [IO.File]::ReadAllBytes((Join-Path $root 'shim\PathReducer.arb'))
    $arbText = [Text.Encoding]::GetEncoding(1252).GetString($arbBytes)

    function Get-IssDefine([string] $name) {
        if ($iss -match "(?m)^#define\s+$name\s+(.+?)\s*$") { return $Matches[1].Trim('"') }
        throw "#define $name not found in the .iss"
    }

    # The body of "public interface IExtension { ... }".
    function Get-InterfaceBody {
        if ($extension -notmatch '(?s)public interface IExtension\s*\{(.*?)\n    \}') { throw 'IExtension not found in Extension.cs' }
        return $Matches[1]
    }
}

Describe 'Shim and COM names' {
    It 'the shim''s VBA project is named PathReducer (Automation Manager keys extensions by it)' {
        # The PROJECT stream is plain text inside the compound file.
        $arbText | Should -Match ([regex]::Escape('Name="PathReducer"'))
        $arbText | Should -Not -Match ([regex]::Escape('Name="AutomationManagerShim"'))
    }

    It 'the shim''s code matches shim\Events.bas' {
        # Events.bas is a copy of what the shim was made from (the compiled code in the .arb is what runs).
        $events | Should -Match 'Private Const ProgIdSuffix As String = "\.Extension"'
        $events | Should -Match 'Err\.Source'
    }

    It 'the ProgID is PathReducer.Extension' {
        $extension | Should -Match ([regex]::Escape('[ProgId("PathReducer.Extension")]'))
    }

    It 'the assembly is named PathReducer' {
        $csproj.Project.PropertyGroup.AssemblyName | Where-Object { $_ } | Should -Be 'PathReducer'
    }

    It 'keeps its COM GUIDs (installed shims and registrations use them)' {
        $extension | Should -Match ([regex]::Escape('[Guid("040AE24F-0C23-4939-AE6E-F7BC1A19024D")]'))
        $extension | Should -Match ([regex]::Escape('[Guid("3721A225-7380-466D-828B-FD24A15039D9")]'))
        Get-Content (Join-Path $root 'scripts\Unregister.ps1') -Raw | Should -Match ([regex]::Escape('{3721A225-7380-466D-828B-FD24A15039D9}'))
    }

    It 'IExtension has a method for every call the shim makes' {
        $calls = [regex]::Matches($events, 'Target\(\)\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
        $calls += [regex]::Matches($events, 'mTarget\.(\w+)') | ForEach-Object { $_.Groups[1].Value }
        $methods = [regex]::Matches((Get-InterfaceBody), '(?m)^\s*(?:\[[^\]]*\]\s*)*\w+\s+(\w+)\s*\(') | ForEach-Object { $_.Groups[1].Value }
        $calls | Where-Object { $_ -notin $methods } | Should -BeNullOrEmpty
    }

    It 'IExtension uses only object, string, int and bool (RegAsm runs without ALPHACAM''s assemblies)' {
        $body = [regex]::Replace((Get-InterfaceBody), '(?m)^\s*(///|//).*$', '')
        $types = [regex]::Matches($body, '(?m)^\s*(?:\[[^\]]*\]\s*)*(\w+)\s+\w+\s*\(([^)]*)\)') | ForEach-Object {
            $_.Groups[1].Value
            $_.Groups[2].Value -split ',' | Where-Object { $_.Trim() } | ForEach-Object { ($_.Trim() -split '\s+')[0] }
        }
        $types | Where-Object { $_ -notin 'void', 'object', 'string', 'int', 'bool' } | Should -BeNullOrEmpty
    }
}

Describe 'ALPHACAM references' {
    It 'every ALPHACAM assembly is referenced with Private=false (never copied or shipped)' {
        $refs = @($csproj.Project.ItemGroup.Reference | Where-Object { $_ })
        $refs | Should -Not -BeNullOrEmpty
        foreach ($ref in $refs) {
            $ref.HintPath | Should -Match '^\$\(AcamDir\)\\'
            $ref.Private | Should -Be 'false' -Because "$($ref.Include) comes from the running ALPHACAM"
        }
    }

    It 'Export-BuildDeps.ps1 packs every ALPHACAM assembly the project references (for CI)' {
        $deps = Get-Content (Join-Path $root 'scripts\Export-BuildDeps.ps1') -Raw
        foreach ($ref in $csproj.Project.ItemGroup.Reference | Where-Object { $_ }) {
            $deps | Should -Match ([regex]::Escape("'$($ref.Include).dll'"))
        }
    }

    It 'targets .NET Framework 4.7.2, x64' {
        $csproj.Project.PropertyGroup.TargetFramework | Where-Object { $_ } | Should -Be 'net472'
        $csproj.Project.PropertyGroup.PlatformTarget | Where-Object { $_ } | Should -Be 'x64'
    }
}

Describe 'ALPHACAM version range' {
    It 'FindAlphacam.props tries every version from MinAcamVer to MaxAcamVer in the .iss, newest first' {
        $min = [int](Get-IssDefine 'MinAcamVer')
        $max = [int](Get-IssDefine 'MaxAcamVer')
        $found = [regex]::Matches($props, "'\`$\(AcamVersion\)' == '(\d{4})'") | ForEach-Object { [int]$_.Groups[1].Value }
        ($found | Sort-Object) | Should -Be ($min..$max)
        $found | Should -Be ($found | Sort-Object -Descending)
    }

    It 'each version reads ProgramPath from its own registry key' {
        foreach ($m in [regex]::Matches($props, "(?s)<PropertyGroup Condition=""[^""]*'(\d{4})'\)"">(.*?)</PropertyGroup>")) {
            $year = $m.Groups[1].Value
            $m.Groups[2].Value | Should -Match "ALPHACAM_$year'"
            $m.Groups[2].Value | Should -Match "<AcamFoundVersion[^>]*>$year<"
        }
    }
}

Describe 'Installer' {
    It 'is a Customer Paid Plugin' {
        Get-IssDefine 'PluginType' | Should -Be 'Customer'
    }

    It 'keeps its AppGuid (changing it breaks upgrades and uninstall)' {
        Get-IssDefine 'AppGuid' | Should -Be '{{65AC7135-D89C-47F0-97EF-C706FF1B4256}'
    }

    It 'PluginFolder is the shim''s project name and the ProgID prefix' {
        Get-IssDefine 'PluginFolder' | Should -Be 'PathReducer'
    }

    It 'installs the DLL the project builds' {
        Get-IssDefine 'MainDll' | Should -Be 'PathReducer.dll'
    }

    It 'Build-Installer.ps1 ships the DLL and the shim, and nothing of ALPHACAM''s' {
        $script = Get-Content (Join-Path $root 'scripts\Build-Installer.ps1') -Raw
        $script -match '(?s)\$ship\s*=\s*(.+?)\r?\n\s*foreach' | Should -BeTrue
        $ship = [regex]::Matches($Matches[1], "'([^']+)'") | ForEach-Object { $_.Groups[1].Value }
        $ship | Should -Contain (Get-IssDefine 'MainDll')
        $ship | Should -Contain ((Get-IssDefine 'PluginFolder') + '.arb')
        $ship | Where-Object { $_ -match '^(AcamAddIns|Interop\.AlphaCAM)|\.pdb$' } | Should -BeNullOrEmpty
    }

    It 'the build copies the shim next to the DLL' {
        $none = $csproj.Project.ItemGroup.None | Where-Object { $_ -and $_.Include -like '*PathReducer.arb' }
        $none.CopyToOutputDirectory | Should -Be 'PreserveNewest'
        $none.Link | Should -Be 'PathReducer.arb'
    }

    It 'Build-Installer.ps1 builds only the extension project (bin\Package must not get the tests)' {
        Get-Content (Join-Path $root 'scripts\Build-Installer.ps1') -Raw | Should -Match '-Project PathReducer\s'
    }

    It 'registers the DLL for COM, and unregisters it on uninstall' {
        $iss | Should -Match 'AfterInstall: RegisterExtension'
        $iss | Should -Match "RunRegAsm\('/unregister"
    }
}

Describe 'Development registration' {
    It 'Register.ps1 copies the shim to the same kind of folder as the installer' {
        $register = Get-Content (Join-Path $root 'scripts\Register.ps1') -Raw
        if ((Get-IssDefine 'PluginType') -eq 'Hexagon') {
            $register | Should -Match ([regex]::Escape("'SysMacro\AutomationManager\AutomationManagerExtensions'"))
        } else {
            $register | Should -Match ([regex]::Escape("LicomdirDir 'AutomationManagerExtensions'"))
        }
    }

    It 'no script or source hard-codes an ALPHACAM or LICOMDIR path' {
        $files = Get-ChildItem (Join-Path $root 'scripts'), $src -Recurse -File -Include *.ps1, *.cs, *.csproj, *.props
        foreach ($file in $files) {
            Get-Content $file.FullName -Raw | Should -Not -Match '(?i)[A-Z]:\\(Program Files\\Hexagon|ALPHACAM)' -Because $file.Name
        }
    }
}

Describe 'CI' {
    BeforeAll {
        $build = Get-Content (Join-Path $root '.github\workflows\build.yml') -Raw
        $tests = Get-Content (Join-Path $root '.github\workflows\tests.yml') -Raw
    }

    It 'the release/nightly build waits for the tests' {
        $build | Should -Match '(?m)^\s+uses:\s+\./\.github/workflows/tests\.yml'
        $build | Should -Match '(?m)^\s+needs:\s+\[\s*plan\s*,\s*test\s*\]'
    }

    It 'the tests workflow can be called by other workflows and runs on pushes and pull requests' {
        $tests | Should -Match '(?m)^\s+workflow_call:'
        $tests | Should -Match '(?m)^\s+pull_request:'
        $tests | Should -Match '(?m)^\s+push:'
    }

    It 'the tests run with the repository checks required' {
        $tests | Should -Match 'Test\.ps1.*-RequirePester'
    }

    It 'both workflows build against the build-deps assemblies' {
        $build | Should -Match '/p:AcamDir=\$env:DEPS'
        $tests | Should -Match '/p:AcamDir=\$env:DEPS'
    }
}
