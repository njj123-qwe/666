param(
    [Parameter(Mandatory)][string] $Xml,
    [Parameter(Mandatory)][string] $Filter,
    [Parameter(Mandatory)][string] $Platform
)
$ErrorActionPreference = 'Stop'
[xml] $result = Get-Content -LiteralPath $xml -Raw -Encoding UTF8
$summary = $result.SelectSingleNode('/test-run')
$cases = $result.SelectNodes('/test-run//test-case')
if (-not $summary -or $cases.Count -eq 0 -or [int]$summary.total -eq 0) {
    throw "No tests ran. See $xml"
}
if ($summary.result -ne 'Passed' -or [int]$summary.failed -ne 0 -or [int]$summary.total -ne $cases.Count -or
    [int]$summary.skipped -ne 0 -or [int]$summary.inconclusive -ne 0 -or [int]$summary.passed -ne $cases.Count -or
    $result.SelectSingleNode('/test-run//test-case[not(@result="Passed")]')) {
    throw "Unity tests did not all pass. See $xml"
}
if ($Platform -eq 'PlayMode') {
    $all = 'FloorCase','CarryCase','IncidentViewCase','RevealCase','SessionCase','DisconnectCase','BuildCase'
    $wanted = $Filter -replace '^OffDuty\.Tests\.', ''
    $required = if ($Filter -in 'OffDuty','OffDuty.Tests') { $all } elseif ($wanted -in $all) { $wanted }
    foreach ($class in $required) {
        $full = "OffDuty.Tests.$class"
        $found = $result.SelectSingleNode("/test-run//test-case[@classname='$full' or starts-with(@fullname,'$full.')]")
        if (-not $found) { throw "No passing test in $full. See $xml" }
    }
}
Write-Output "PASS $($cases.Count) tests. $xml"
