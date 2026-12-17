param([string] $Editor = $env:UNITY_EDITOR)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Check-UnityResources.ps1')
$unity = & (Join-Path $PSScriptRoot 'Resolve-Unity.ps1') -Editor $Editor
$data = Join-Path (Split-Path -Parent $unity) 'Data'
$dotnet = Join-Path $data 'NetCoreRuntime/dotnet.exe'
$csc = Join-Path $data 'DotNetSdkRoslyn/csc.dll'
$pm = Join-Path $data 'Resources/PackageManager'
$cache = Get-ChildItem -LiteralPath (Join-Path $pm 'ProjectTemplates/libcache') -Directory |
    Where-Object Name -Like 'com.unity.template.3d-cross-platform-*' |
    Sort-Object Name -Descending | Select-Object -First 1
if (-not $cache) { throw 'Installed 3D template script assemblies unavailable.' }
$packages = Join-Path $cache.FullName 'ScriptAssemblies'
$framework = @(Join-Path $data 'NetStandard/ref/2.1.0/netstandard.dll')
$framework += @(Get-ChildItem -LiteralPath (Join-Path $data 'NetStandard/compat/2.1.0/shims') -Recurse -Filter '*.dll' |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
$engine = @(Get-ChildItem -LiteralPath (Join-Path $data 'Managed/UnityEngine') -Filter 'UnityEngine*.dll' |
    Select-Object -ExpandProperty FullName)
$editorApi = @(Join-Path $data 'Managed/UnityEditor.dll')
$editorApi += @(Get-ChildItem -LiteralPath (Join-Path $data 'Managed/UnityEngine') -Filter 'UnityEditor*.dll' |
    Select-Object -ExpandProperty FullName)
$run = Join-Path $root ("tmp/tests/source-{0}" -f [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $run
Write-Output "DRY COMPILE ONLY - does not import assets or execute Unity tests. $run"
Write-Output "Editor $((Get-Item -LiteralPath $unity).VersionInfo.ProductVersion). Template $($cache.Name)"

# Compile every assembly separately. Respect package references from the asmdef,
# so package or test-only types cannot silently leak into the portable rules.
function Compile-UnityAssembly([string] $folder, [string[]] $platformRefs) {
    $directory = Join-Path $root $folder
    $defs = @(Get-ChildItem -LiteralPath $directory -Filter '*.asmdef' -File)
    if ($defs.Count -ne 1) { throw "Expected one assembly definition in $folder" }
    $definition = Get-Content -LiteralPath $defs[0].FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    $name = $definition.name
    $refs = $framework + $platformRefs
    foreach ($assembly in $definition.references) {
        $base = if ($assembly -like 'OffDuty.*') { $run } else { $packages }
        $refs += Join-Path $base "$assembly.dll"
    }
    foreach ($dll in $definition.precompiledReferences) {
        if ($dll -ne 'nunit.framework.dll') { throw "No installed reference mapped for $dll" }
        $refs += Join-Path $pm "BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/$dll"
    }
    $sources = @(Get-ChildItem -LiteralPath $directory -Recurse -File -Filter '*.cs' | Sort-Object FullName)
    if (-not $sources.Count) { throw "No sources found in $folder" }
    $rsp = Join-Path $run "$name.rsp"
    $lines = foreach ($reference in $refs) { '-r:"{0}"' -f $reference }
    $lines += foreach ($source in $sources) { '"{0}"' -f $source.FullName }
    [IO.File]::WriteAllLines($rsp, [string[]]$lines, [Text.UTF8Encoding]::new($true))
    $output = Join-Path $run "$name.dll"
    & $dotnet $csc -noConfig -nologo -nostdlib -target:library -warnaserror -langversion:9 "-out:$output" "@$rsp"
    if ($LASTEXITCODE -ne 0) { throw "Dry compile failed for $name" }
    Write-Output "COMPILED $name ($($sources.Count) source files)"
}

Compile-UnityAssembly 'Rules/Runtime' @()
Compile-UnityAssembly 'Game/Assets/OffDuty' $engine
Compile-UnityAssembly 'Game/Assets/OffDutyEditor' ($engine + $editorApi)
Compile-UnityAssembly 'Game/Assets/OffDutyTests' ($engine + $editorApi)

# The batch entry point is named by string, not referenced by Unity code.
# Compile a caller against the actual assembly without loading editor
# dependencies into PowerShell. No build is invoked by this offline probe.
$caller = Join-Path $run 'Caller.cs'
$signature = 'class Caller { public static System.Action Entry = OffDuty.Editor.BuildWindows.Run; }'
[IO.File]::WriteAllText($caller, $signature)
$library = Join-Path $run 'OffDuty.Editor.dll'
$output = Join-Path $run 'Caller.dll'
$refs = Get-Content -LiteralPath (Join-Path $run 'OffDuty.Editor.rsp') -Encoding UTF8 |
    Where-Object { $_ -like '-r:*' }
$file = Join-Path $run 'Caller.rsp'
[IO.File]::WriteAllLines($file,[string[]]$refs,[Text.UTF8Encoding]::new($true))
& $dotnet $csc -noConfig -nologo -nostdlib -target:library -warnaserror -langversion:5 "-out:$output" "-r:$library" "@$file" $caller
if ($LASTEXITCODE) { throw 'Missing public static void BuildWindows.Run()' }
Write-Output 'PASS batch build method signature. No Unity player was built.'
