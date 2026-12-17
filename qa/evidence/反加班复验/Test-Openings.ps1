$ErrorActionPreference='Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).ProviderPath
$case = Join-Path $PSScriptRoot 'OpeningAudit.cs'
$folder=Join-Path $root ('tmp/expand-proof/audit-'+[Guid]::NewGuid().ToString("N"))
$null=New-Item -ItemType Directory -Force -Path (Split-Path -Parent $folder)
Copy-Item -LiteralPath (Join-Path $root 'build/Windows/四层公司-0.4.0') -Destination $folder -Recurse
Push-Location -LiteralPath $folder
try {
 $csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
 & $csc /nologo /target:exe /optimize+ /platform:x64 /langversion:5 /codepage:65001 /utf8output /warnaserror /r:OffDuty.exe /out:OpeningAudit.exe $case
 if($LASTEXITCODE){throw 'sample failed to compile'}
 ./OpeningAudit.exe
 if($LASTEXITCODE){throw 'sample failed'}
}finally{Pop-Location}
