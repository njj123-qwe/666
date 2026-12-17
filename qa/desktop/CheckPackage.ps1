param([Parameter(Mandatory)][string] $Folder, [switch] $ShiftTrial, [switch] $Tower)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$art = Join-Path $root 'Game/Assets/OffDuty/Art'
$Folder = (Resolve-Path -LiteralPath $Folder).ProviderPath.TrimEnd('\','/')
$exe = Join-Path $Folder 'OffDuty.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Missing shipped resource OffDuty.exe' }
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
# Only the standalone checker may auto-detect an archived 0.2 package.
# A new build and VerifyRelease both explicitly request the tower edition.
if ($ShiftTrial -and $Tower) { throw 'Select exactly one package type' }
$classic = -not $Tower -and -not $ShiftTrial -and $version.ProductVersion -ceq '0.2.0-preview'
$product = if ($ShiftTrial) { '0.2.0-test1' } elseif ($classic) { '0.2.0-preview' } else { '0.5.0-preview' }
$number = if ($ShiftTrial -or $classic) { '0.2.0.0' } else { '0.5.0.0' }
if ($version.ProductName -cne '下班了，捞人！' -or $version.FileVersion -cne $number -or
    $version.ProductVersion -cne $product -or
    [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString() -cne $number) {
    throw 'Incorrect release or version'
}
$expected = @('Data','Data/models','Data/sounds','OffDuty.exe')
function Assert-ShippedResource([string] $Source, [string] $RelativePath) {
    $shipped = Join-Path $Folder $RelativePath
    if (-not (Test-Path -LiteralPath $shipped -PathType Leaf)) { throw "Missing shipped resource $RelativePath" }
    if ((Get-FileHash -LiteralPath $shipped).Hash -ne (Get-FileHash -LiteralPath $Source).Hash) {
        throw "Shipped resource differs from source $RelativePath"
    }
    return $RelativePath
}
if ($ShiftTrial) {
    $expected += Assert-ShippedResource (Join-Path $root 'qa/fixtures/shifts-alt.csv') 'Data/shifts.csv'
} else {
    $expected += Assert-ShippedResource (Join-Path $root 'Rules/Content/shifts.csv') 'Data/shifts.csv'
    $guide = if ($classic) { 'Windows/试玩说明.txt' } else { 'Windows/四层公司试玩说明.txt' }
    $expected += Assert-ShippedResource (Join-Path $root $guide) '试玩说明.txt'
}
foreach ($name in 'PR_Cart','PR_Speaker','PR_Chair','PR_Laptop','EN_Lift','EN_Desk') {
    foreach ($extension in 'obj','mtl') {
        $expected += Assert-ShippedResource (Join-Path $root "kit/models/$name.$extension") "Data/models/$name.$extension"
    }
}
foreach ($name in 'OffDuty','Load','Skid','Recall','Delivered','Wax','Train') {
    $original = if ($name -in 'Wax','Train') { Join-Path $art "Foley/SFX_$name.wav" } else { Join-Path $root "kit/sfx/SFX_$name.wav" }
    $expected += Assert-ShippedResource $original "Data/sounds/SFX_$name.wav"
}
foreach ($entry in Get-ChildItem -LiteralPath $Folder -Force -Recurse) {
    $path = $entry.FullName.Substring($Folder.Length+1).Replace('\','/')
    if ($path -cnotin $expected -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unexpected entry in release $path"
    }
}
$reader = [IO.BinaryReader]::new([IO.File]::OpenRead($exe))
try {
    if ($reader.ReadUInt16() -ne 0x5a4d) { throw 'Missing executable signature' }
    $reader.BaseStream.Position = 0x3c
    $reader.BaseStream.Position = $reader.ReadInt32()
    if ($reader.ReadUInt32() -ne 0x4550) { throw 'Missing PE header' }
    $coff = $reader.BaseStream.Position
    if ($reader.ReadUInt16() -ne 0x8664) { throw 'Expected an x64 executable.' }
    $reader.BaseStream.Position = $coff + 20 + 68
    if ($reader.ReadUInt16() -ne 2) { throw 'Expected a Windows GUI application.' }
}
finally { $reader.Dispose() }
Write-Output "PASS Windows x64 $product, original resources, no developer files"
