[CmdletBinding()]
param([string] $Output, [switch] $ShiftTrial)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Desktop-Compile.ps1')
$root = Split-Path -Parent $PSScriptRoot
$stamp = [Guid]::NewGuid().ToString('N')
if (-not $Output) {
    $target = if ($ShiftTrial) { "tmp/desktop/trial-$stamp" } else { "build/Windows/OffDuty-$stamp" }
    $Output = Join-Path $root $target
}
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (Test-Path -LiteralPath $Output) { throw "Destination must be new: $Output" }
$stage = Join-Path $root "tmp/desktop/package-$stamp"
$player = Join-Path $stage 'Windows'
$data = Join-Path $player 'Data'
$models = Join-Path $data 'models'
$sounds = Join-Path $data 'sounds'
$null = New-Item -ItemType Directory -Path $models, $sounds
$art = Join-Path $root 'Game/Assets/OffDuty/Art'
foreach ($name in 'PR_Cart','PR_Speaker','PR_Chair','PR_Laptop','EN_Lift','EN_Desk') {
    foreach ($extension in 'obj','mtl') {
        Copy-Item -LiteralPath (Join-Path $root "kit/models/$name.$extension") -Destination $models
    }
}
foreach ($name in 'OffDuty','Load','Skid','Recall','Delivered','Wax','Train') {
    $group = if ($name -in 'Wax','Train') { 'Foley' } else { 'Sounds' }
    Copy-Item -LiteralPath (Join-Path $art "$group/SFX_$name.wav") -Destination $sounds
}
$roster = if ($ShiftTrial) { 'qa/fixtures/shifts-alt.csv' } else { 'Rules/Content/shifts.csv' }
Copy-Item -LiteralPath (Join-Path $root $roster) -Destination (Join-Path $data 'shifts.csv')
$encoding = [Console]::OutputEncoding
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    $probe = Join-Path $player 'PackCheck.exe'
    Invoke-DesktopCompiler $probe 'OffDuty.Desktop.Tests.PackCase' @((Join-Path $root 'qa/desktop/PackCase.cs')) -ShiftTrial:$ShiftTrial
    & $probe
    if ($LASTEXITCODE -ne 0) { throw 'Packaged resources rejected' }
    Move-Item -LiteralPath $probe -Destination $stage
    $game = Join-Path $player 'OffDuty.exe'
    Invoke-DesktopCompiler $game 'OffDuty.Desktop.Program' -Windowed -ShiftTrial:$ShiftTrial
    if (-not $ShiftTrial) {
        Copy-Item -LiteralPath (Join-Path $root 'Windows/四层公司试玩说明.txt') -Destination (Join-Path $player '试玩说明.txt')
    }
    & (Join-Path $root 'qa/desktop/CheckPackage.ps1') -Folder $player -ShiftTrial:$ShiftTrial -Tower:(-not $ShiftTrial)
}
finally { [Console]::OutputEncoding = $encoding }
# Only expose validated content. Never write into a previous build.
$null = New-Item -ItemType Directory -Path $Output
foreach ($part in Get-ChildItem -LiteralPath $player -Force) {
    Copy-Item -LiteralPath $part.FullName -Destination $Output -Recurse
}
Write-Output ("BUILT " + (Join-Path $Output 'OffDuty.exe'))
