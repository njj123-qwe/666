[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$run = Join-Path $root ('tmp/desktop/release-' + [Guid]::NewGuid().ToString('N'))
$player = Join-Path $run '原版 Windows'
$test = Join-Path $root 'qa/desktop/CheckPackage.ps1'
$builder = Join-Path $root 'tools/Build-Desktop.ps1'
$null = New-Item -ItemType Directory -Path $run
Write-Output "RUN $run"
$issues = [Collections.Generic.List[string]]::new()

function Test-Player([string] $Folder, [bool] $Good, [string] $Reason) {
    $caught = ''
    try { & $test -Folder $Folder }
    catch { $caught = $_.Exception.Message }
    if ($Good -ne ($caught -eq '')) {
        $issues.Add($Reason)
        Write-Output "FAIL $Reason $caught"
    } else { Write-Output "PASS $Reason $caught" }
}

Push-Location -LiteralPath $run
try {
    & $builder -Output '原版 Windows'
    Test-Player $player $true 'absolute path'
    Test-Player '.\原版 Windows' $true 'relative path'
    $readme = Join-Path $player '试玩说明.txt'
    if (-not (Test-Path -LiteralPath $readme -PathType Leaf)) { $issues.Add('no player help') }
    $version = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $player 'OffDuty.exe'))
    if ($version.ProductName -cne '下班了，捞人！' -or $version.FileVersion -cne '0.3.0.0' -or
        $version.ProductVersion -cne '0.3.0-preview') { $issues.Add('wrong default 0.3.0 Windows properties') }
    $classic = Join-Path $root 'build/Windows/十六楼-0.2.0'
    if (Test-Path -LiteralPath $classic) {
        Test-Player $classic $true 'archived single-floor release'
        $old = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $classic 'OffDuty.exe'))
        if ($old.ProductName -cne '下班了，捞人！' -or $old.FileVersion -cne '0.2.0.0' -or
            $old.ProductVersion -cne '0.2.0-preview') { $issues.Add('wrong archived 0.2.0 Windows properties') }
    }
    $i = 0
    foreach ($extra in 'Data/shifts-alt.csv','Data/models/spare.mtl','Data/models/test.obj',
        'Data/sounds/unknown.wav','secret.csv','Data/safe/readme.txt','Data/.cache','QA.exe') {
        $copy = Join-Path $run "extra-$i"
        $i++
        Copy-Item -LiteralPath $player -Destination $copy -Recurse
        $added = Join-Path $copy $extra
        $null = New-Item -ItemType File -Path $added -Force
        if ($extra -eq 'secret.csv') { [IO.File]::SetAttributes($added,[IO.FileAttributes]::Hidden) }
        Test-Player $copy $false "extra $extra"
    }
    foreach ($item in 'Data/shifts.csv','Data/models/PR_Cart.obj','Data/models/PR_Chair.mtl',
        'Data/sounds/SFX_Train.wav','试玩说明.txt') {
        $copy = Join-Path $run "damage-$i"
        $i++
        Copy-Item -LiteralPath $player -Destination $copy -Recurse
        $file = Join-Path $copy $item
        if (Test-Path -LiteralPath $file) {
            Move-Item -LiteralPath $file -Destination (Join-Path $run "saved-$i")
        }
        Test-Player $copy $false "missing $item"
        [IO.File]::WriteAllText($file,'damage')
        Test-Player $copy $false "damaged $item"
    }
    $refused = $false
    try { & $builder -Output $player }
    catch { $refused = $true }
    if (-not $refused) { $issues.Add('overwrote a previous release') }
    Test-Player $player $true 'original after failed rebuild'
    if ($issues.Count) { throw ('Package regression(s) ' + ($issues -join ', ')) }
    Write-Output "PASS player release and $i independent copies"
} finally { Pop-Location }
