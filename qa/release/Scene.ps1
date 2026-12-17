[CmdletBinding()]
param([switch] $TryEditor)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$run = Join-Path $root ('tmp/tests/scene-' + [Guid]::NewGuid().ToString('N'))
$game = Join-Path $run 'Game'
$tools = Join-Path $run 'tools'
$null = New-Item -ItemType Directory -Path $game,$tools
Write-Output "RUN $run"
foreach ($folder in 'Assets','Packages','ProjectSettings') {
    Copy-Item -LiteralPath (Join-Path $root "Game/$folder") -Destination $game -Recurse
}
foreach ($folder in 'Rules','kit') {
    Copy-Item -LiteralPath (Join-Path $root $folder) -Destination $run -Recurse
}
foreach ($script in Get-ChildItem (Join-Path $root 'tools') -File -Filter '*.ps1') {
    Copy-Item -LiteralPath $script.FullName -Destination $tools
}
$path = Join-Path $game 'Assets/OffDuty/Scenes/Floor16.unity'
$source = [IO.File]::ReadAllText($path)
$utf8 = [Text.UTF8Encoding]::new($false)
$check = Join-Path $tools 'Check-UnitySources.ps1'
& $check
$damaged = $source -replace 'trainCue: \{[^\n\r]+', 'trainCue: {fileID: 0}'
if ($damaged -eq $source) { throw 'Fixture did not disconnect the train sound' }
[IO.File]::WriteAllText($path,$damaged,$utf8)
if ($TryEditor) {
    & (Join-Path $tools 'Test-Game.ps1') -Platform PlayMode -Filter BuildCase
    throw 'PlayMode accepted a missing train sound'
}

function Assert-Blocked([string] $Label, [string] $Script) {
    $hit = ''
    try { & $Script }
    catch { $hit = $_.Exception.Message }
    if ($hit.Length -eq 0) { throw "Accepted broken resource: $Label" }
    if ($hit -notmatch 'Release asset') { throw "Unrelated failure for $Label $hit" }
    Write-Output "PASS $Label blocked. $hit"
}

Assert-Blocked 'missing train sound reference' $check
$assets = Join-Path $tools 'Check-UnityResources.ps1'
foreach ($field in 'surface','controls','shifts','waxCue') {
    $damaged = $source -replace ($field+': \{[^\n\r]+'), ($field+': {fileID: 0}')
    if ($damaged -eq $source) { throw "Fixture did not disconnect $field" }
    [IO.File]::WriteAllText($path,$damaged,$utf8)
    Assert-Blocked "missing $field reference" $assets
}
[IO.File]::WriteAllText($path,$source,$utf8)
$csv = Join-Path $run 'Rules/Content/shifts.csv'
$bytes = [IO.File]::ReadAllBytes($csv)
[IO.File]::WriteAllText($csv,$utf8.GetString($bytes).Replace("`n","`r`n"),$utf8)
Assert-Blocked 'unapproved roster line endings' $assets
[IO.File]::WriteAllBytes($csv,$bytes)
foreach ($name in 'Art/Models/PR_Cart.mtl','Art/Sounds/SFX_Load.wav','Art/Foley/SFX_Wax.wav',
                   'Art/Office.mat','Settings/OfficeRenderer.asset') {
    $file = Join-Path $game "Assets/OffDuty/$name"
    $bytes = [IO.File]::ReadAllBytes($file)
    [IO.File]::WriteAllBytes($file,[byte[]]@())
    Assert-Blocked "empty $name" $assets
    [IO.File]::WriteAllBytes($file,$bytes)
}
& $check
Write-Output 'PASS disconnected and damaged assets stopped, restored source rechecked'
