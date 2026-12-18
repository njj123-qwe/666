# Shared .NET Framework toolchain. The Windows build pulls no sources from qa/.
function Invoke-DesktopCompiler([string] $Out, [string] $Entry, [string[]] $Extra = @(), [switch] $Windowed, [switch] $ShiftTrial) {
    $project = Split-Path -Parent $PSScriptRoot
    $folders = 'Rules/Runtime', 'Game/Assets/OffDuty/Portable', 'Game/Assets/OffDuty/Net', 'Windows' |
        ForEach-Object { Join-Path $project $_ }
    $sources = @(Get-ChildItem -LiteralPath $folders -Filter '*.cs' -File -Recurse |
        Sort-Object FullName | Select-Object -ExpandProperty FullName)
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $target = if ($Windowed) { '/target:winexe' } else { '/target:exe' }
    $manifest = Join-Path $project 'Windows/OffDuty.manifest'
    # A response file also supports many long absolute CJK paths under Windows PowerShell.
    $rsp = Join-Path $project ('tmp/desktop/compile-' + [Guid]::NewGuid().ToString('N') + '.rsp')
    $lines = foreach ($source in ($sources + $Extra)) { '"{0}"' -f $source }
    $audioPack = Join-Path $project 'Windows/AudioPack.bin'
    if (Test-Path -LiteralPath $audioPack) { $lines = @('/resource:"{0}",OffDuty.AudioPack' -f $audioPack) + $lines }
    if ($ShiftTrial) { $lines = @('/define:OFFDUTY_SHIFT_TRIAL') + $lines }
    if ($Windowed) {
        $iconTool = "$rsp.exe"
        $icon = "$rsp.ico"
        & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror (
            "/out:$iconTool") /r:System.Drawing.dll (Join-Path $PSScriptRoot 'Make-Icon.cs')
        if ($LASTEXITCODE) { throw 'Application icon compiler failed' }
        & $iconTool $icon
        if ($LASTEXITCODE) { throw 'Application icon generation failed' }
        $lines = @('/define:OFFDUTY_APPLICATION', ('/win32icon:"{0}"' -f $icon)) + $lines
    }
    [IO.File]::WriteAllLines($rsp, [string[]]$lines, [Text.UTF8Encoding]::new($true))
    & $compiler /nologo /langversion:5 /codepage:65001 /utf8output /platform:x64 /optimize+ /warnaserror $target (
        "/main:$Entry") "/out:$Out" "/win32manifest:$manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll "@$rsp"
    if ($LASTEXITCODE -ne 0) { throw "Desktop compilation failed ($LASTEXITCODE)" }
}
