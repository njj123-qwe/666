[CmdletBinding()]
param([Parameter(Mandatory)][string] $Output)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ([IO.Path]::GetExtension($target) -ine '.zip') { throw 'Expected a new .zip file' }
if (Test-Path -LiteralPath $target) { throw "Destination must be new: $target" }

# Include only code, runtime resources and reproducible QA inputs. Skip captures,
# previous deliverables, local editor state, personal files and intermediates.
$dirs = @(
    'Windows','Rules','Game/Assets','Game/Packages','Game/ProjectSettings',
    'qa/desktop','qa/fixtures','qa/play','qa/release','qa/rules','qa/tower',
    'qa/updates','kit/models','kit/sfx','tools'
)
$extensions = @(
    '.cs','.meta','.asmdef','.asset','.mtl','.obj','.inputactions','.mat','.officekit',
    '.unity','.wav','.json','.csv','.ps1','.manifest','.txt'
)
$items = [Collections.Generic.SortedDictionary[string,string]]::new([StringComparer]::Ordinal)
foreach ($dir in $dirs) {
    $base = Get-Item -LiteralPath (Join-Path $root $dir)
    if ($base.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected link: $base" }
    foreach ($file in Get-ChildItem -LiteralPath $base.FullName -Recurse -File) {
        if ($file.Extension -notin $extensions) { continue }
        if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Unexpected link: $file" }
        $prefix = $root.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
        $relative = $file.FullName.Substring($prefix.Length).Replace('\','/')
        if (-not $relative.StartsWith("$dir/",[StringComparison]::Ordinal)) { throw "Invalid source path: $relative" }
        $items.Add($relative,$file.FullName)
    }
}
$items.Add('.gitignore',(Join-Path $root '.gitignore'))
$items.Add('README.md',(Join-Path $root 'docs/反加班构建.md'))
$items.Add('docs/反加班构建.md',(Join-Path $root 'docs/反加班构建.md'))
foreach ($entry in $items.Values) {
    if (-not (Test-Path -LiteralPath $entry -PathType Leaf)) { throw "Missing $entry" }
}
$null = [IO.Directory]::CreateDirectory((Split-Path -Parent $target))
$zip = [IO.Compression.ZipFile]::Open($target,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
try {
    foreach ($pair in $items.GetEnumerator()) {
        $entry = $zip.CreateEntry($pair.Key,[IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
        $source = [IO.File]::OpenRead($pair.Value)
        try {
            $stream = $entry.Open()
            try { $source.CopyTo($stream) }
            finally { $stream.Dispose() }
        }
        finally { $source.Dispose() }
    }
}
finally { $zip.Dispose() }
Write-Output "BUILT $($items.Count) source files $target"
Write-Output "SHA256 $((Get-FileHash -LiteralPath $target).Hash)"
