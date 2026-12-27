#Requires -Version 7.2
param([int]$Repeats=3, [string]$Resolution='1920x1080', [ValidateRange(-1,63)][int]$Screen=-1)
$screenArgs = @()
if ($Screen -ge 0) { $screenArgs = @('--screen', "$Screen") }
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$player = Join-Path $root 'out/windows/Outpost.console.exe'
if (!(Test-Path $player)) { throw 'Run ./dev.ps1 export first.' }
$results = @()
foreach ($run in 1..$Repeats) {
    foreach ($quality in 0..2) {
        $level = ($quality+$run-1)%3
        $log = & $player @screenArgs --resolution $Resolution --disable-vsync --quit-after 900 -- --measure-siege $level 0 2>&1
        $line = $log | Where-Object { $_ -match '^SIEGE_METRICS ' }
        if ($LASTEXITCODE -ne 0 -or !$line -or $log -match 'ERROR:|Unhandled exception') { throw ($log -join "`n") }
        $sample = $line.Substring(14) | ConvertFrom-Json
        $results += $sample
        Write-Host "Run $run  quality $level  p95 $($sample.frameMs.p95) ms  video $($sample.sampledVideoMiB) MiB"
    }
}
foreach ($cap in 60,120) {
    $log = & $player @screenArgs --resolution $Resolution --disable-vsync --quit-after 900 -- --measure-siege 1 $cap 2>&1
    $line = $log | Where-Object { $_ -match '^SIEGE_METRICS ' }
    if ($LASTEXITCODE -ne 0 -or !$line -or $log -match 'ERROR:|Unhandled exception') { throw ($log -join "`n") }
    $results += $line.Substring(14) | ConvertFrom-Json
}
foreach ($s in $results) {
    if ($s.startTick -ne 180 -or $s.endTick -ne 780 -or $s.kills -ne $results[0].kills -or
        $s.peakHorde -ne $results[0].peakHorde -or $s.framebuffer -ne $results[0].framebuffer) {
        throw 'Workloads differ, check resolution or replay before reporting.'
    }
}
$results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $root 'out/siege-metrics.json')
