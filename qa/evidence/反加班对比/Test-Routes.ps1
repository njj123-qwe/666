[CmdletBinding()]
param([ValidateRange(1,360)][int]$Pairs=360,[switch]$Podium,[switch]$Studio)
$ErrorActionPreference='Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).ProviderPath
$src = Join-Path $root 'build/Windows/四层公司-0.4.0'
$hash = (Get-FileHash -LiteralPath (Join-Path $src 'OffDuty.exe')).Hash
if($hash -cne '50C9697A285A2D3023DBBCBDA0C69BFACD98E870E324673B585B46168CDC52A9'){throw 'Expected 0.4.0 preview'}
$folder = Join-Path $root ('tmp/compare-office-04/run-'+[Guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Force -Path (Split-Path -Parent $folder)
Copy-Item -LiteralPath $src -Destination $folder -Recurse
Write-Output "Data $folder"
Push-Location -LiteralPath $folder
try {
 $csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
 $test=if($Studio){'StudioCheck.cs'}else{'OfficeComparison.cs'}
 $sources=$test,'Leg.cs','WalkNet.cs'|ForEach-Object {Join-Path $PSScriptRoot $_}
 & $csc /nologo /target:exe /optimize+ /platform:x64 /langversion:5 /codepage:65001 /utf8output /warnaserror /r:OffDuty.exe /out:Compare.exe @sources
 if($LASTEXITCODE){throw 'Compile error'}
 if($Studio){ ./Compare.exe | Tee-Object -FilePath 'studio.csv' }
 elseif($Podium){./Compare.exe 360 podium}else{./Compare.exe $Pairs}
 if($LASTEXITCODE){throw 'Comparison failed'}
 if((Get-FileHash -LiteralPath 'OffDuty.exe').Hash -cne $hash){throw 'Build copy changed'}
}finally{Pop-Location}
