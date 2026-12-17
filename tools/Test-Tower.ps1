[CmdletBinding()]
param(
    [ValidateSet('All','Route','Trip','Together','Performance','Movie','Showdown','Leave')]
    [string] $Case='All',
    [string] $Folder,
    [string] $Encoder
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($Case -eq 'Movie' -and -not $Encoder) {
    throw 'Movie requires -Encoder with the path to a local FFmpeg executable'
}
if ($Encoder) {
    $Encoder = (Resolve-Path -LiteralPath $Encoder).ProviderPath
    if (-not (Test-Path -LiteralPath $Encoder -PathType Leaf)) { throw 'Expected an encoder file' }
}
$run = Join-Path $root ('tmp/desktop/tower-' + [Guid]::NewGuid().ToString('N'))
$frames = Join-Path $run 'Frames'
$null = New-Item -ItemType Directory -Path $frames
Write-Output "RUN $Case $run"
if (-not $Folder) {
    $Folder = Join-Path $run 'Package'
    & (Join-Path $PSScriptRoot 'Build-Desktop.ps1') -Output $Folder
}
$Folder = (Resolve-Path -LiteralPath $Folder).ProviderPath
& (Join-Path $root 'qa/desktop/CheckPackage.ps1') -Folder $Folder
# Leave the checked installation untouched. Only the probe and the copied
# public application will be in the same CLR load directory.
$copy = Join-Path $run 'Tower Windows'
Copy-Item -LiteralPath $Folder -Destination $copy -Recurse
& (Join-Path $root 'qa/desktop/CheckPackage.ps1') -Folder $copy
$application = Join-Path $copy 'OffDuty.exe'
$expected = (Get-FileHash -LiteralPath (Join-Path $Folder 'OffDuty.exe')).Hash
if ((Get-FileHash -LiteralPath $application).Hash -ne $expected) { throw 'Different application copy' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$test = Join-Path $copy 'Tower tests.exe'
$files = @(Get-ChildItem -LiteralPath (Join-Path $root 'qa/tower') -File -Filter '*.cs' |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
$files += Join-Path $root 'qa/play/TowerRouteCase.cs'
$files += 'PackCase','FrameCapture','C1Keys','C2Room','W4bTrip','TowerTripCase','TowerTogetherCase','TowerPerformanceCase','ShowdownSceneCase','ShowdownTour','ShowdownBranches','ShowdownTogetherCase','ShowdownCollection','LeaveSceneCase' |
    ForEach-Object { Join-Path $root "qa/desktop/$_.cs" }
$encoding = [Console]::OutputEncoding
Push-Location -LiteralPath $frames
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror /target:exe (
        '/main:OffDuty.Desktop.Tests.Record') "/out:$test" "/win32manifest:$root/Windows/OffDuty.manifest" (
        '/r:System.Windows.Forms.dll') /r:System.Drawing.dll "/r:$application" @files
    if ($LASTEXITCODE) { throw 'Tower QA compilation failed' }
    & $test $Case $Encoder
    if ($LASTEXITCODE) { throw "Tower $Case failed ($LASTEXITCODE)" }
    if ((Get-FileHash -LiteralPath $application).Hash -ne $expected) { throw 'Player changed during test' }
    Write-Output "PASS $Case $frames"
}
finally {
    [Console]::OutputEncoding = $encoding
    Pop-Location
}
