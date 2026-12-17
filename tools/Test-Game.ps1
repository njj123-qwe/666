param(
    [ValidateNotNullOrEmpty()][string] $Filter = 'OffDuty.Tests',
    [ValidateSet('PlayMode','EditMode')][string] $Platform = 'PlayMode',
    [string] $Editor = $env:UNITY_EDITOR
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$unity = & (Join-Path $PSScriptRoot 'Resolve-Unity.ps1') -Editor $Editor
$project = Join-Path $root 'Game'
$run = Join-Path $root ("tmp/tests/{0}-{1}" -f $Platform, [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $run
$xml = Join-Path $run 'results.xml'
$log = Join-Path $run 'editor.log'
Write-Output "RUN $Platform $Filter $run"
if ($Filter.Contains('"')) { throw 'Test filter cannot contain quotes.' }
# Unity is a GUI process. Wait for the runner to exit before opening its report.
$argsList = @('-batchmode', '-runTests', '-projectPath', ('"{0}"' -f $project),
    '-testPlatform', $Platform, '-testFilter', ('"{0}"' -f $Filter),
    '-testResults', ('"{0}"' -f $xml), '-logFile', ('"{0}"' -f $log))
$process = Start-Process -FilePath $unity -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
if (-not (Test-Path -LiteralPath $xml -PathType Leaf)) { throw "Unity produced no NUnit XML. See $log" }
& (Join-Path $PSScriptRoot 'Assert-UnityResults.ps1') -Xml $xml -Filter $Filter -Platform $Platform
