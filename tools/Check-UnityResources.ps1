# Offline preflight of the serialized Floor16 references. The editor build
# and PlayMode fixture also inspect real imported assets when Unity can run.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assets = 'Game/Assets/OffDuty'
$art = "$assets/Art"

function Require-Asset([string] $File) {
    $path = Join-Path $root $File
    if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item -LiteralPath $path).Length -eq 0) {
        throw "Release asset missing or empty $File"
    }
    return $path
}
function Read-Asset([string] $File) { return [IO.File]::ReadAllText((Require-Asset $File)) }
function Read-Guid([string] $File) {
    $null = Require-Asset $File
    $meta = Read-Asset "$File.meta"
    if ($meta -notmatch '(?m)^guid:\s*([0-9a-f]{32})\s*$') { throw "Release asset has no GUID $File" }
    return $Matches[1]
}
function Assert-Binding([string] $Body, [string] $Field, [string] $File, [long] $Id) {
    $guid = Read-Guid $File
    $key = [regex]::Escape($Field)
    $pattern = "(?m)^\s*$key\s+\{fileID:\s*$Id,\s*guid:\s*$guid,"
    if ([regex]::Matches($Body,$pattern).Count -ne 1) { throw "Release asset binding $Field $File" }
}
function Assert-Digest([string] $File, [string] $Hash) {
    if ((Get-FileHash -LiteralPath (Require-Asset $File)).Hash -cne $Hash) { throw "Release asset differs $File" }
}
function Compare-Original([string] $File, [string] $Kit) {
    Assert-Digest $File (Get-FileHash -LiteralPath (Require-Asset $Kit)).Hash
}

$sceneFile = 'Assets/OffDuty/Scenes/Floor16.unity'
$scene = Read-Asset "Game/$sceneFile"
$guid = Read-Guid "Game/$sceneFile"
$build = Read-Asset 'Game/ProjectSettings/EditorBuildSettings.asset'
if ([regex]::Matches($build,'(?m)^\s*- enabled: 1\s*$').Count -ne 1 -or
    $build -notmatch ('- enabled: 1\s+path: ' + [regex]::Escape($sceneFile) + '\s+guid: ' + $guid)) {
    throw 'Release asset Floor16 must be the one enabled scene'
}
foreach ($script in 'Level/Floor16','Player/CarryController','Play/RoundDriver') {
    Assert-Binding $scene 'm_Script:' "$assets/$script.cs" 11500000
}
$csv = 'Rules/Content/shifts.csv'
Assert-Binding $scene 'shifts:' $csv 4900000
Assert-Digest $csv 'D765A12DBDD7E4A298AF192AD3D6E4D8461E6A52B18D84C054466B66F4826236'
Assert-Binding $scene 'controls:' "$assets/Player/Actions.inputactions" -944628639613478452
Assert-Binding $scene 'surface:' "$art/Office.mat" 2100000
if ((Read-Asset "$art/Office.mat") -notmatch 'm_Shader: \{fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7,') {
    throw 'Release asset Office.mat needs the URP Lit shader'
}
foreach ($sound in 'OffDuty','Load','Skid','Recall','Delivered') {
    $wav = "SFX_$sound.wav"
    Assert-Binding $scene '-' "$art/Sounds/$wav" 8300000
    Compare-Original "$art/Sounds/$wav" "kit/sfx/$wav"
}
Assert-Binding $scene 'waxCue:' "$art/Foley/SFX_Wax.wav" 8300000
Assert-Binding $scene 'trainCue:' "$art/Foley/SFX_Train.wav" 8300000
Assert-Digest "$art/Foley/SFX_Wax.wav" '60341F294C45C12FE10BCC0F93C4C5AE4EB6B0C86E7AADF4EF727E6E3CC22010'
Assert-Digest "$art/Foley/SFX_Train.wav" '294ACB3BE4C9D750E79D9285A6DE787EC679763F798E8D8763AE27FFFF0B3FFD'
$kit = "$art/Resources/OfficeKit.officekit"
Assert-Binding (Read-Asset "$kit.meta") 'script:' 'Game/Assets/OffDutyEditor/OfficeKitImporter.cs' 11500000
$models = 'EN_Desk','EN_Lift','PR_Cart','PR_Chair','PR_Laptop','PR_Speaker'
$actual = @((Read-Asset $kit) -split '\s+' | Where-Object { $_ })
if ($actual.Count -ne 6 -or (Compare-Object $actual $models -CaseSensitive)) {
    throw 'Release asset OfficeKit needs the six shipped meshes'
}
foreach ($model in $models) {
    foreach ($extension in 'obj','mtl') {
        Compare-Original "$art/Models/$model.$extension" "kit/models/$model.$extension"
    }
}
$pipeline = "$assets/Settings/OfficePipeline.asset"
Assert-Binding (Read-Asset 'Game/ProjectSettings/GraphicsSettings.asset') 'm_CustomRenderPipeline:' $pipeline 11400000
Assert-Binding (Read-Asset 'Game/ProjectSettings/QualitySettings.asset') 'customRenderPipeline:' $pipeline 11400000
Assert-Binding (Read-Asset $pipeline) '-' "$assets/Settings/OfficeRenderer.asset" 11400000
Write-Output 'PASS serialized Floor16, shifts, input, 7 clips, 6 meshes and materials, URP. No import or PlayMode.'
