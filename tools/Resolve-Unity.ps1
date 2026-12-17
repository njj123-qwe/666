param([string] $Editor = $env:UNITY_EDITOR)
$ErrorActionPreference = 'Stop'
if (-not $Editor) {
    $project = Join-Path (Split-Path -Parent $PSScriptRoot) 'Game/ProjectSettings/ProjectVersion.txt'
    $version = ((Get-Content -LiteralPath $project -First 1) -split ': ')[1]
    $locations = @($env:ProgramFiles, (Split-Path -Qualifier $PSScriptRoot)) |
        ForEach-Object { Join-Path $_ "Unity/Hub/Editor/$version/Editor/Unity.exe" }
    $Editor = $locations | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if ($Editor -and (Test-Path -LiteralPath $Editor -PathType Container)) {
    $Editor = Join-Path $Editor 'Unity.exe'
}
if (-not $Editor -or -not (Test-Path -LiteralPath $Editor -PathType Leaf)) {
    throw 'Set UNITY_EDITOR or pass -Editor with the installed Editor folder or Unity.exe path.'
}
(Resolve-Path -LiteralPath $Editor).Path
