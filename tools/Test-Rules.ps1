param(
    [ValidateNotNullOrEmpty()]
    [string] $Case = 'All'
)

$ErrorActionPreference = 'Stop'
$compiler = 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root 'tmp/rules'
$runtime = Join-Path $root 'Rules/Runtime'
$tests = Join-Path $root 'qa/rules'
# Keep the baseline suite mandatory even when other cases are present.
foreach ($required in 'Runner.cs', 'QuotaCase.cs') {
    $path = Join-Path $tests $required
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing test file $path" }
}
$sources = @(Get-ChildItem -LiteralPath $runtime, $tests -Filter '*.cs' -File -Recurse |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)

$null = New-Item -ItemType Directory -Force -Path $work
$output = Join-Path $work ("Rules-{0}.exe" -f [Guid]::NewGuid().ToString('N'))
$encoding = [Console]::OutputEncoding
Push-Location -LiteralPath $work
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    Write-Output "RUN $output -Case $Case"
    & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /target:exe "/out:$output" @sources
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    & $output $Case
    exit $LASTEXITCODE
}
finally {
    [Console]::OutputEncoding = $encoding
    Pop-Location
}
