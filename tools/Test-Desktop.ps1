param([ValidateNotNullOrEmpty()][string] $Case = 'All')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Desktop-Compile.ps1')
$root = Split-Path -Parent $PSScriptRoot
$run = Join-Path $root ('tmp/desktop/test-' + [Guid]::NewGuid().ToString('N'))
$package = Join-Path $run 'OffDuty Windows'
$testDir = Join-Path $run 'QA'
$work = Join-Path $run 'Frames'
$null = New-Item -ItemType Directory -Path $testDir, $work
$tests = Join-Path $root 'qa/desktop'
$extra = @(Get-ChildItem -LiteralPath $tests -Filter '*.cs' -File -Recurse |
    Sort-Object FullName | Select-Object -ExpandProperty FullName)
# Reuse the walking navigator in the temporary QA assembly only. Its suite
# belongs to OffDuty.Play.Tests, outside the desktop test discovery namespace.
$extra += Join-Path $root 'qa/play/TowerRouteCase.cs'
$exe = Join-Path $testDir 'Desktop tests.exe'
$encoding = [Console]::OutputEncoding
Push-Location -LiteralPath $work
try {
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
    Write-Output "RUN $run -Case $Case"
    & (Join-Path $PSScriptRoot 'Build-Desktop.ps1') -Output $package
    & (Join-Path $tests 'CheckPackage.ps1') -Folder $package
    Copy-Item -LiteralPath (Join-Path $package 'Data') -Destination $testDir -Recurse
    Invoke-DesktopCompiler $exe 'OffDuty.Desktop.Tests.Runner' $extra
    & $exe $Case
    if ($LASTEXITCODE -ne 0) { throw "Desktop tests failed ($LASTEXITCODE)" }
}
finally {
    [Console]::OutputEncoding = $encoding
    Pop-Location
}
