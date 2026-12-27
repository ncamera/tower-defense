#Requires -Version 7.2
param(
    [ValidateSet('setup', 'check', 'play', 'quick', 'classic', 'editor', 'bench', 'export', 'capture', 'frames')]
    [string]$Task = 'play',
    [ValidateSet('forward_plus', 'mobile')]
    [string]$Renderer = 'forward_plus',
    [ValidatePattern('^[1-9]\d{2,3}x[1-9]\d{2,3}$')]
    [string]$Resolution = '1920x1080',
    [ValidateRange(-1, 63)]
    [int]$Screen = -1
)

$ErrorActionPreference = 'Stop'
$engine = "$PSScriptRoot/.tools/godot/Godot_v4.8-stable_mono_win64_console.exe"
$player = "$PSScriptRoot/out/windows/Outpost"
$screenArgs = @()
if ($Screen -ge 0) { $screenArgs = @('--screen', "$Screen") }

function Invoke-CheckedProgram([string]$Program) {
    & $Program @args
    if ($LASTEXITCODE -ne 0) { throw "$Program exited with code $LASTEXITCODE" }
}

function Invoke-GodotCheck([string]$Program) {
    # Some editor failures still return exit code zero.
    $log = & $Program @args 2>&1
    $log
    if ($LASTEXITCODE -ne 0 -or $log -match 'ERROR:|Unhandled exception') {
        throw "Godot failed. Check the log above."
    }
}

function Build-Game {
    Invoke-CheckedProgram dotnet build game/Outpost.csproj --nologo
    $import = !(Test-Path game/.godot/global_script_class_cache.cfg)
    $jacket = Get-Item 'game/.godot/imported/LanternPass.png-*.ctex' -ErrorAction SilentlyContinue
    if (!$jacket -or $jacket.LastWriteTimeUtc -lt (Get-Item game/LanternPass.png).LastWriteTimeUtc) { $import = $true }
    foreach ($font in Get-ChildItem game -Filter *.ttf) {
        $cache = Get-Item "game/.godot/imported/$($font.Name)-*.fontdata" -ErrorAction SilentlyContinue
        if (!$cache -or $cache.LastWriteTimeUtc -lt $font.LastWriteTimeUtc) { $import = $true }
    }
    if ($import) {
        Invoke-GodotCheck $engine --headless --path game --import
    }
}

function Export-WindowsPlayer {
    Invoke-CheckedProgram npm.cmd run check:i18n
    & ./scripts/install-tools.ps1 -Export
    Build-Game
    New-Item -ItemType Directory -Force out/windows | Out-Null
    Invoke-GodotCheck $engine --headless --path game --export-release Windows "$player.exe"
    Copy-Item -LiteralPath 'game/Grenze-OFL.txt','game/Signika-OFL.txt' -Destination (Split-Path $player) -Force
}

$saved = @{}
Push-Location $PSScriptRoot
try {
    $settings = @{
        PATH = "$PSScriptRoot\.tools\dotnet;$env:PATH"
        DOTNET_ROOT = "$PSScriptRoot\.tools\dotnet"
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        DOTNET_CLI_UI_LANGUAGE = 'en'
        DOTNET_NOLOGO = '1'
    }
    foreach ($name in $settings.Keys) {
        $saved[$name] = [Environment]::GetEnvironmentVariable($name)
        [Environment]::SetEnvironmentVariable($name, $settings[$name])
    }
    if ($Task -eq 'setup') {
        & ./scripts/install-tools.ps1
        Invoke-CheckedProgram npm.cmd ci --ignore-scripts
    }
    if (!(Test-Path $engine) -or !(Test-Path "$env:DOTNET_ROOT/dotnet.exe")) {
        throw 'Run ./dev.ps1 setup first.'
    }
    switch ($Task) {
        setup { Build-Game }
        check {
            Invoke-CheckedProgram npm.cmd run check
            Invoke-CheckedProgram dotnet run --project tests/Checks.csproj -c Release
            Build-Game
            Invoke-GodotCheck $engine --headless --path game --quit-after 5
            $replay = Invoke-GodotCheck $engine --headless --path game --quit-after 12 '--' --verify-siege
            $replay
            if (!($replay -match 'Siege input replay passed')) { throw 'Siege replay did not finish.' }
            $localized = Invoke-GodotCheck $engine --headless --path game --quit-after 12 '--' --verify-siege --es --accessible
            if (!($localized -match 'Siege input replay passed') -or $localized -match 'Untranslated:') {
                throw 'Localized replay failed.'
            }
            Write-Output 'Spanish accessibility replay passed.'
            $quiet = Invoke-GodotCheck $engine --headless --path game --quit-after 12 '--' --verify-siege --es --quiet
            if (!($quiet -match 'Siege input replay passed') -or $quiet -match 'Untranslated:') {
                throw 'Reduced-effects replay failed.'
            }
            Write-Output 'Reduced-effects replay passed.'
            Invoke-GodotCheck $engine --headless --path game --quit-after 5 '--' --classic
            Invoke-GodotCheck $engine --headless --path game --quit-after 5 '--' --classic --es
        }
        play {
            Build-Game
            Invoke-CheckedProgram $engine --path game @screenArgs --rendering-method $Renderer
        }
        quick {
            Build-Game
            Invoke-CheckedProgram $engine --path game @screenArgs --rendering-method $Renderer '--' --quick
        }
        classic {
            Build-Game
            Invoke-CheckedProgram $engine --path game @screenArgs --rendering-method $Renderer '--' --classic
        }
        editor {
            Build-Game
            Invoke-CheckedProgram $engine --path game --editor
        }
        bench { Invoke-CheckedProgram dotnet run --project tests/Checks.csproj -c Release '--' --bench }
        export { Export-WindowsPlayer }
        frames {
            Export-WindowsPlayer
            $report = Invoke-GodotCheck "$player.console.exe" @screenArgs --disable-vsync --resolution $Resolution --rendering-method $Renderer --quit-after 800 '--' --bench
            $report
            if (!($report -match 'Frame intervals')) { throw 'Missing frame measurements.' }
        }
        capture {
            Build-Game
            New-Item -ItemType Directory -Force out | Out-Null
            Invoke-GodotCheck $engine --path game @screenArgs --resolution $Resolution --rendering-method $Renderer --quit-after 30 '--' --capture "$PSScriptRoot/out/preview.png"
        }
    }
} finally {
    foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) }
    Pop-Location
}
