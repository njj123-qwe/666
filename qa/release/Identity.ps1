param([Parameter(Mandatory)][string] $Folder)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$run = Join-Path $root ('tmp/desktop/identity-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $run
Write-Output "RUN $run"
$game = Join-Path $run 'OffDuty.exe'
Copy-Item -LiteralPath (Join-Path $Folder 'OffDuty.exe') -Destination $game
$test = Join-Path $run 'IconTest.exe'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror /target:exe (
    "/out:$test") "/win32manifest:$root/Windows/OffDuty.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll (
    "/r:$game") (Join-Path $PSScriptRoot 'Identity.cs')
if ($LASTEXITCODE) { throw 'Identity probe compilation failed' }
Push-Location -LiteralPath $run
try {
    & $test
    if ($LASTEXITCODE) { throw 'Windows application icon failed' }
} finally { Pop-Location }
