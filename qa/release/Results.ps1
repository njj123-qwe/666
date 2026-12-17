$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$run = Join-Path $root ('tmp/tests/fixture-' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $run
Write-Output "RUN parser fixtures only (no Unity tests) $run"
$script = Join-Path $root 'tools/Assert-UnityResults.ps1'
$groups = 'Floor','Carry','IncidentView','Reveal','Session','Disconnect','Build'
function Test-Result([string] $Name, [string[]] $Names, [bool] $ShouldPass, [string] $Filter = 'OffDuty') {
    $cases = foreach ($group in $Names) {
        $state = if ($group -eq 'Build' -and $Name -eq 'skipped') { 'Skipped' } else { 'Passed' }
        '<test-case classname="OffDuty.Tests.{0}Case" fullname="OffDuty.Tests.{0}Case.First" result="{1}"/>' -f $group,$state
    }
    $path = Join-Path $run "$Name.xml"
    $xml = '<test-run total="{0}" passed="{0}" failed="0" result="Passed">{1}</test-run>' -f $Names.Count,($cases -join '')
    [IO.File]::WriteAllText($path,$xml)
    $message = ''
    try { $null = & $script -Xml $path -Filter $Filter -Platform PlayMode }
    catch { $message = $_.Exception.Message }
    if ($ShouldPass -ne ($message -eq '')) { throw "Wrong test-report decision for $Name $message" }
    Write-Output "PASS XML fixture $Name"
}
Test-Result 'complete' $groups $true
Test-Result 'filtered' @('Build') $true 'BuildCase'
Test-Result 'empty' @() $false
Test-Result 'skipped' $groups $false
foreach ($group in $groups) {
    $partial = @($groups | Where-Object { $_ -ne $group }) + 'Other'
    Test-Result "without-$group" $partial $false
}
Test-Result 'wrong-filter' @('Carry') $false 'BuildCase'
Test-Result 'partial-default' @('Carry') $false 'OffDuty.Tests'
