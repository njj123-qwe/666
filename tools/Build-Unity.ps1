[CmdletBinding()]
param([string] $Editor = $env:UNITY_EDITOR)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$unity = & (Join-Path $PSScriptRoot 'Resolve-Unity.ps1') -Editor $Editor
$project = Join-Path $root 'Game'
$run = Join-Path $root ('tmp/tests/build-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $run
$log = Join-Path $run 'build-windows.log'
Write-Output "RUN Unity Windows x64 $run"
& (Join-Path $PSScriptRoot 'Check-UnityResources.ps1')
$start = [DateTime]::UtcNow
$list = @('-batchmode','-quit','-projectPath',('"{0}"' -f $project),
          '-executeMethod','OffDuty.Editor.BuildWindows.Run','-logFile',('"{0}"' -f $log))
$job = Start-Process -FilePath $unity -WindowStyle Hidden -Wait -PassThru -ArgumentList $list
if ($job.ExitCode -ne 0) { throw "Unity exited $($job.ExitCode). See $log" }
$line = Select-String -LiteralPath $log -Encoding UTF8 -Pattern 'BUILT Windows x64 0\.2\.0 \S+ (.+OffDuty\.exe)$'
if (@($line).Count -ne 1) { throw "Unity did not confirm the build. See $log" }
$exe = $line.Matches[0].Groups[1].Value
if (-not (Test-Path -LiteralPath $exe -PathType Leaf) -or (Get-Item -LiteralPath $exe).CreationTimeUtc -lt $start) {
    throw "Unity did not create a new player. See $log"
}
Write-Output "BUILT $exe"
