[CmdletBinding()]
param([Parameter(Mandatory)][string] $Folder)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$Folder = (Resolve-Path -LiteralPath $Folder).ProviderPath.TrimEnd('\','/')
$check = Join-Path $root 'qa/desktop/CheckPackage.ps1'
$run = Join-Path $root ('tmp/desktop/verify-' + [Guid]::NewGuid().ToString('N'))
$frames = Join-Path $run 'Frames'
$zip = Join-Path $run '四层 Windows.zip'
$unpacked = Join-Path $run '完整 解压'
$null = New-Item -ItemType Directory -Path $frames
Write-Output "RUN $run"

function Assert-TowerPackage([string] $Path) {
    $exe = Join-Path $Path 'OffDuty.exe'
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($version.FileVersion -cne '0.9.0.0' -or $version.ProductVersion -cne '0.9.0-preview' -or
        $version.ProductName -cne '下班了，捞人！' -or -not $version.FileDescription.Contains('四层公司') -or
        [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString() -cne '0.9.0.0') {
        throw "Expected 四层公司 0.9.0-preview. Found $($version.ProductVersion)"
    }
    & $check -Folder $Path -Tower
}

function Get-PlayerInventory([string] $Path) {
    foreach ($file in Get-ChildItem -LiteralPath $Path -File -Force -Recurse | Sort-Object FullName) {
        [pscustomobject]@{
            File = $file.FullName.Substring($Path.Length+1).Replace('\','/')
            Bytes = $file.Length
            SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }
    }
}

function Assert-IdenticalFiles([string] $Path) {
    $copy = @(Get-PlayerInventory $Path)
    $changed = Compare-Object $original $copy -Property File,Bytes,SHA256 -CaseSensitive
    if ($changed) { throw "Different release file(s) in $Path $($changed.File -join ', ')" }
    Write-Output "PASS $($copy.Count) file paths, lengths and SHA256 hashes in $Path"
}

function Assert-Rejected([string] $Path, [string] $Expected) {
    try { Assert-TowerPackage $Path }
    catch {
        if (-not $_.Exception.Message.StartsWith($Expected, [StringComparison]::Ordinal)) { throw }
        Write-Output "PASS rejected $($_.Exception.Message)"
        return
    }
    throw "Accepted an invalid package. Expected $Expected"
}

Assert-TowerPackage $Folder
$original = @(Get-PlayerInventory $Folder)
if ($original.Count -ne 22) { throw 'Expected EXE, guide, roster, 12 geometry/material files and 7 sounds' }
$original | Export-Csv -LiteralPath (Join-Path $run 'files.csv') -Encoding UTF8
[IO.Compression.ZipFile]::CreateFromDirectory($Folder, $zip,
    [IO.Compression.CompressionLevel]::Optimal, $false, [Text.Encoding]::UTF8)
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $unpacked, [Text.Encoding]::UTF8)
Assert-TowerPackage $unpacked
Assert-IdenticalFiles $unpacked
Write-Output ("Temporary ZIP SHA256 " + (Get-FileHash -LiteralPath $zip).Hash)
& (Join-Path $root 'qa/release/Identity.ps1') -Folder $unpacked
if ($LASTEXITCODE -ne 0) { throw 'Icon check failed' }

# Damage separate copies only. Never move a file from the input or the clean extraction.
$missing = Join-Path $run '缺少 文件'
$extra = Join-Path $run '多余 工具'
$wrong = Join-Path $run '错误 版本'
$bad = Join-Path $run '损坏 班表'
$good = Join-Path $run '正常 游戏'
foreach ($copy in $missing,$extra,$wrong,$bad,$good) {
    Copy-Item -LiteralPath $unpacked -Destination $copy -Recurse
}
Move-Item -LiteralPath (Join-Path $missing 'Data/shifts.csv') -Destination (Join-Path $run 'removed.csv')
Assert-Rejected $missing 'Missing shipped resource Data/shifts.csv'
$unwanted = Join-Path $extra 'QA.exe'
Copy-Item -LiteralPath (Join-Path $unpacked 'OffDuty.exe') -Destination $unwanted
[IO.File]::SetAttributes($unwanted,[IO.FileAttributes]::Hidden)
Assert-Rejected $extra 'Unexpected entry in release QA.exe'
$legacy = Join-Path $root 'build/Windows/十六楼-0.2.0'
if (-not (Test-Path -LiteralPath $legacy)) {
    # A clean source-only checkout has no binary archive. Use the existing test-only build.
    $legacy = Join-Path $run '旧版 试验'
    & (Join-Path $root 'tools/Build-Desktop.ps1') -ShiftTrial -Output $legacy
}
Copy-Item -LiteralPath (Join-Path $legacy 'OffDuty.exe') -Destination $wrong
Assert-Rejected $wrong 'Expected 四层公司 0.9.0-preview'
[IO.File]::WriteAllBytes((Join-Path $bad 'Data/shifts.csv'), [byte[]](0xff,0x80))
Assert-Rejected $bad 'Shipped resource differs from source Data/shifts.csv'

# Keep both QA and simulated profiles away from the original player and the ZIP.
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$test = Join-Path $run 'InstalledRelease.exe'
$exe = Join-Path $unpacked 'OffDuty.exe'
$encoding = [Console]::OutputEncoding
Push-Location -LiteralPath $frames
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror /target:exe (
        '/main:OffDuty.Desktop.Tests.InstalledRelease') "/out:$test" "/win32manifest:$root/Windows/OffDuty.manifest" (
        '/r:System.Windows.Forms.dll') /r:System.Drawing.dll "/r:$exe" (Join-Path $PSScriptRoot 'InstalledRelease.cs') (
        Join-Path $root 'qa/desktop/PackCase.cs') (Join-Path $root 'qa/desktop/FrameCapture.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Installed release probe compilation failed' }
    foreach ($case in @('normal',$good), @('broken',$bad), @('missing',$missing)) {
        $app = Join-Path $case[1] 'OffDuty.exe'
        if ((Get-FileHash -LiteralPath $app).Hash -cne (Get-FileHash -LiteralPath $exe).Hash) {
            throw 'Unexpected probe executable'
        }
        Copy-Item -LiteralPath $test -Destination $case[1]
        & (Join-Path $case[1] 'InstalledRelease.exe') $case[0] $app
        if ($LASTEXITCODE -ne 0) { throw "Installed release $($case[0]) failed ($LASTEXITCODE)" }
    }
}
finally {
    [Console]::OutputEncoding = $encoding
    Pop-Location
}
Assert-IdenticalFiles $Folder
Assert-IdenticalFiles $unpacked
Write-Output "PASS 四层公司 0.9.0-preview $frames"
