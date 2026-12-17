param([ValidateNotNullOrEmpty()][string] $Case = 'All')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root 'tmp/play'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$folders = 'Rules/Runtime', 'Game/Assets/OffDuty/Portable', 'Game/Assets/OffDuty/Net', 'qa/rules', 'qa/play' |
    ForEach-Object { Join-Path $root $_ }
foreach ($required in 'qa/rules/Runner.cs', 'qa/rules/QuotaCase.cs', 'qa/play/FloorCase.cs', 'qa/play/KitCase.cs', 'qa/play/SessionCase.cs') {
    if (-not (Test-Path -LiteralPath (Join-Path $root $required) -PathType Leaf)) {
        throw "Missing test file $required"
    }
}
$sources = @(Get-ChildItem -LiteralPath $folders -Filter '*.cs' -File -Recurse |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
$null = New-Item -ItemType Directory -Force -Path $work
$output = Join-Path $work ("Play-{0}.exe" -f [Guid]::NewGuid().ToString('N'))
$encoding = [Console]::OutputEncoding
# Existing Rule fixtures intentionally resolve ../../Rules relative to this directory.
Push-Location -LiteralPath $work
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    Write-Output "RUN $output -Case $Case"
    & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /warnaserror /target:exe "/out:$output" @sources
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $output $Case
    exit $LASTEXITCODE
}
finally {
    [Console]::OutputEncoding = $encoding
    Pop-Location
}
