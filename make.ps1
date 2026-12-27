# Developer builds for OpenRA release-20250330 (Windows x64).
param([string]$Command, [string]$Option)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$settings = @{}
foreach ($file in 'mod.config','user.config') {
    if (Test-Path -LiteralPath $file) {
        foreach ($line in Get-Content -LiteralPath $file) {
            if ($line -match '^([A-Z_]+)="(.*)"$') { $settings[$Matches[1]] = $Matches[2] }
        }
    }
}
$version = $settings.ENGINE_VERSION
$commit = $settings.ENGINE_COMMIT
if (!$version -or $commit -notmatch '^[0-9a-f]{40}$' -or $settings.ENGINE_DIRECTORY -ne './engine') {
    throw 'Invalid SDK settings. The solution expects ./engine.'
}
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Set-ManifestVersion([string]$File, [string]$Tag) {
    if ($Tag -notmatch '^[a-zA-Z0-9_.-]+$') { throw 'Invalid version tag.' }
    $text = [IO.File]::ReadAllText($File)
    $text = $text -replace '(?m)^(\s*Version: )[^\r\n]+', ('${1}' + $Tag)
    $text = $text -replace '/[^/\r\n]+: User', ("/$Tag" + ': User')
    [IO.File]::WriteAllText($File, $text, $utf8)
}

function Initialize-Engine {
    if (Test-Path -LiteralPath engine) {
        if ((Test-Path engine/Directory.Build.props) -and (Test-Path engine/OpenRA.sln) -and
            (Test-Path engine/VERSION) -and ((Get-Content engine/VERSION -Raw).Trim() -eq $version)) { return }
        throw "Existing engine directory preserved. Move it aside or supply $version in ./engine."
    }
    if ($settings.AUTOMATIC_ENGINE_MANAGEMENT -ne 'True') { throw "Supply $version in ./engine." }
    $stage = Join-Path $PSScriptRoot ('.engine-stage.' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        $zip = Join-Path $stage 'src.zip'
        Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/OpenRA/OpenRA/archive/$commit.zip" -OutFile $zip
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($zip, $stage)
        $src = Join-Path $stage "OpenRA-$commit"
        if (!(Test-Path "$src/OpenRA.sln") -or !(Test-Path "$src/Directory.Build.props")) {
            throw 'Unexpected engine archive layout.'
        }
        foreach ($mod in Get-ChildItem "$src/mods/*/mod.yaml") { Set-ManifestVersion $mod.FullName $version }
        [IO.File]::WriteAllText("$src/VERSION", "$version" + [Environment]::NewLine, $utf8)
        [IO.Directory]::Move($src, (Join-Path $PSScriptRoot 'engine'))
    } finally {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

function Invoke-Utility([string]$Check) {
    & "$PSScriptRoot\utility.cmd" $settings.MOD_ID $Check
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (!$Command) { $Command = Read-Host 'Choose engine, all, test, check, clean or version' }
if ($Command -eq 'version') {
    if (!$Option) { $Option = 'git-' + (git rev-parse --short HEAD); if ($LASTEXITCODE) { exit 1 } }
    Set-ManifestVersion "$PSScriptRoot/mods/yr/mod.yaml" $Option
    exit 0
}
if ($Command -eq 'check-scripts') {
    foreach ($script in Get-ChildItem mods -Recurse -Filter *.lua) {
        & luac -p $script.FullName
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
    }
    exit 0
}
if ($Command -notin 'engine','all','clean','check','test') { throw "Unknown command: $Command" }
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install the .NET 6 SDK.' }
if ($Command -eq 'clean' -and !(Test-Path engine)) { exit 0 }
Initialize-Engine
$cfg = 'Release'
if ($Option -eq 'CONFIGURATION=Debug' -or $Command -eq 'check') { $cfg = 'Debug' }
if ($Command -eq 'clean') {
    Invoke-Dotnet clean OpenRA.Mods.YR.sln -c $cfg
    Invoke-Dotnet clean engine/OpenRA.sln -c $cfg
    exit 0
}
Invoke-Dotnet build engine/OpenRA.sln --nologo -c $cfg -p:TargetPlatform=win-x64
if ($Command -eq 'engine') { exit 0 }
Invoke-Dotnet build OpenRA.Mods.YR.sln --nologo -c $cfg -p:TargetPlatform=win-x64
if ($Command -eq 'test') { Invoke-Utility '--check-yaml' }
if ($Command -eq 'check') {
    Invoke-Utility '--check-explicit-interfaces'
    Invoke-Utility '--check-conditional-trait-interface-overrides'
}
