[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Folder,
    [ValidateSet('Journey','Stress','Timing','Movie','All')][string] $Case='All',
    [string] $Encoder
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$folder = (Resolve-Path -LiteralPath $Folder).ProviderPath
& (Join-Path $root 'qa/desktop/CheckPackage.ps1') -Folder $folder
if ($Case -eq 'Movie' -and -not $Encoder) { throw 'Movie requires -Encoder with a local FFmpeg executable' }
if ($Encoder) { $Encoder = (Resolve-Path -LiteralPath $Encoder).ProviderPath }
$run = Join-Path $root ('tmp/desktop/installed-' + [Guid]::NewGuid().ToString('N'))
$player = Join-Path $run '十六楼 Windows'
$work = Join-Path $run '实测 Frames'
$null = New-Item -ItemType Directory -Path $work
$exe = Join-Path $player 'OffDuty.exe'
$test = Join-Path $player 'QA.exe'
Write-Output "RUN $Case $run"
Copy-Item -LiteralPath $folder -Destination $player -Recurse
& (Join-Path $root 'qa/desktop/CheckPackage.ps1') -Folder $player
# The probe references only this copy of the actual executable, without
# compiling any Windows or rules sources or opening a hardware audio device.
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$files = @(Get-ChildItem -LiteralPath (Join-Path $root 'qa/release') -File -Filter '*.cs' |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
$files += 'PackCase','FrameCapture','C1Keys','C2Room','W4bTrip','W4bPcm' |
    ForEach-Object { Join-Path $root "qa/desktop/$_.cs" }
& $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror /target:exe (
    '/main:OffDuty.Desktop.Tests.Release') "/out:$test" "/win32manifest:$root/Windows/OffDuty.manifest" (
    '/r:System.Windows.Forms.dll') /r:System.Drawing.dll "/r:$exe" @files
if ($LASTEXITCODE) { throw 'Release probe compilation failed' }
Push-Location -LiteralPath $work
try {
    & $test $Case $Encoder
    if ($LASTEXITCODE) { throw "Release $Case failed" }
    if ((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath (Join-Path $folder 'OffDuty.exe')).Hash) {
        throw 'Executable changed during QA'
    }
    Write-Output "PASS $Case $work"
}
finally { Pop-Location }
