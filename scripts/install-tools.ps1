param([switch]$Export)
$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot '../.tools'

function Install-VerifiedArchive {
    param($Destination, $Url, $Algorithm, $Digest, [string[]]$Required, [string[]]$Members = @())
    $target = Join-Path $tools $Destination
    $marker = Join-Path $target '.installed'
    $missing = $Required | Where-Object { !(Test-Path -LiteralPath (Join-Path $target $_) -PathType Leaf) }
    if (!$missing -and (Test-Path -LiteralPath $marker) -and (Get-Content -LiteralPath $marker -Raw).Trim() -eq $Digest) {
        return
    }
    $zip = [IO.Path]::GetTempFileName()
    try {
        Write-Host "Downloading $Url"
        & curl.exe --fail --silent --show-error --location --retry 3 --output $zip $Url
        if ($LASTEXITCODE -or (Get-FileHash -LiteralPath $zip -Algorithm $Algorithm).Hash -ne $Digest) {
            throw "Download or integrity check failed for $Url"
        }
        New-Item -ItemType Directory -Force $target | Out-Null
        & tar.exe -xf $zip -C $target @Members
        if ($LASTEXITCODE) { throw "Could not extract $Url" }
        foreach ($file in $Required) {
            if (!(Test-Path -LiteralPath (Join-Path $target $file) -PathType Leaf)) {
                throw "Missing $file after extracting $Url"
            }
        }
        Set-Content -LiteralPath $marker -Value $Digest
    } finally {
        Remove-Item -LiteralPath $zip -Force
    }
}

$release = 'https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono'
if ($Export) {
    Install-VerifiedArchive 'godot/editor_data/export_templates/4.8.stable.mono' `
        "${release}_export_templates.tpz" SHA256 `
        'f2c760514f465d963bd50a213e3f13c8eac1dd225cd2ed1985f854e80ff79cfd' `
        @('windows_release_x86_64.exe', 'windows_release_x86_64_console.exe') `
        @('--strip-components', '1', 'templates/version.txt', 'templates/windows_*_x86_64*.exe')
    return
}
Install-VerifiedArchive 'dotnet' `
    'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip' SHA512 `
    '0f6f74b00a3a610520f722ae54ef00fdd5039df797eae23f42ed705a0d7d156759ca4aedbf888f5039d60d75e9a547e330e03e3f73a567a06c519fb09237c282' `
    @('dotnet.exe', 'sdk/10.0.405/dotnet.dll')
Install-VerifiedArchive 'godot' "${release}_win64.zip" SHA256 `
    'b541d52f0da14d4e568d1bea2a60f3d3d35fd3598d9ccf18c831ba5b276dadf6' `
    @('Godot_v4.8-stable_mono_win64_console.exe', 'Godot_v4.8-stable_mono_win64.exe',
      'GodotSharp/Tools/nupkgs/Godot.NET.Sdk.4.8.0.nupkg') @('--strip-components', '1')
# Keep editor settings and export templates specific to this checkout.
New-Item -ItemType File -Force (Join-Path $tools 'godot/_sc_') | Out-Null
