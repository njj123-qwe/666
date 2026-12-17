$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$run = Join-Path $root ('tmp/desktop/change-' + [Guid]::NewGuid().ToString('N'))
$old = Join-Path $run 'Before'
$new = Join-Path $run 'Candidate'
$again = Join-Path $run 'Restored'
$build = Join-Path $PSScriptRoot 'Build-Desktop.ps1'
$null = New-Item -ItemType Directory -Path $run
Write-Output "RUN $run"

function Assert-ShiftCopy([string] $Folder, [string] $Original) {
    $src = Join-Path $root $Original
    $copy = Join-Path $Folder 'Data/shifts.csv'
    if ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $src).Hash) {
        throw "Unexpected shift bytes in $Folder. Expected $Original."
    }
}

& $build -Output $old
Assert-ShiftCopy $old 'Rules/Content/shifts.csv'
& $build -ShiftTrial -Output $new
Assert-ShiftCopy $new 'qa/fixtures/shifts-alt.csv'
Copy-Item -LiteralPath $old -Destination $again -Recurse
Assert-ShiftCopy $again 'Rules/Content/shifts.csv'
foreach ($file in Get-ChildItem -LiteralPath $old -File -Recurse) {
    $relative = $file.FullName.Substring($old.Length + 1)
    if ((Get-FileHash -LiteralPath (Join-Path $again $relative)).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
        throw "Rollback did not restore $relative"
    }
}
Write-Output 'PASS release, isolated candidate and complete rollback copy'

# Build once against the shipped public API. The probes only run on disposable copies.
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$exe = Join-Path $run 'Probe.exe'
$sources = 'qa/updates/ShiftTrial.cs','qa/desktop/PackCase.cs','qa/desktop/FrameCapture.cs','qa/desktop/W4Ride.cs','qa/desktop/W3Ride.cs' |
    ForEach-Object { Join-Path $root $_ }
$game = Join-Path $old 'OffDuty.exe'
$manifest = Join-Path $root 'Windows/OffDuty.manifest'
& $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror /target:exe (
    '/main:OffDuty.Desktop.Tests.ShiftTrial') "/out:$exe" "/win32manifest:$manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$game" @sources
if ($LASTEXITCODE) { throw 'Shift probe compilation failed' }
$work = Join-Path $run 'Frames'
$null = New-Item -ItemType Directory -Path $work
Push-Location -LiteralPath $work
try {
    foreach ($stage in 'Before','Candidate','Restored') {
        $probe = Join-Path $run "Probe-$stage"
        $other = if ($stage -eq 'Candidate') { $old } else { $new }
        Copy-Item -LiteralPath (Join-Path $run $stage) -Destination $probe -Recurse
        Copy-Item -LiteralPath $exe -Destination $probe
        & (Join-Path $probe 'Probe.exe') $stage (Join-Path $other 'Data/shifts.csv')
        if ($LASTEXITCODE) { throw "Shift probe failed for $stage" }
        $files = @(Get-ChildItem -LiteralPath 'history' -File)
        if ($stage -eq 'Before') {
            if ($files.Count -ne 1) { throw 'Expected one new QA record' }
            $first = $files[0].FullName
            $written = $files[0].LastWriteTimeUtc
            $hash = (Get-FileHash -LiteralPath $first).Hash
        } elseif ($files.Count -ne 2 -or (Get-FileHash -LiteralPath $first).Hash -ne $hash -or
            (Get-Item -LiteralPath $first).LastWriteTimeUtc -ne $written) {
            throw "Old record missing or rewritten at $stage"
        }
    }
    Write-Output "PASS two distinct QA records. Original bytes and timestamp unchanged. SHA256 $hash"
}
finally { Pop-Location }
