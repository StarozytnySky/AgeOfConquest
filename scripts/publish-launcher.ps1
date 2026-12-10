param([switch]$FrameworkDependent)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'Launcher/Aoc.PlayerLauncher.App/Aoc.PlayerLauncher.App.csproj'
$output = Join-Path $root 'Builds/Launcher/win-x64'
$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
& dotnet publish $project -c Release -r win-x64 --self-contained $selfContained -o $output
if ($LASTEXITCODE -ne 0) { throw 'Launcher publish failed.' }
if (!(Test-Path (Join-Path $output 'AgeOfConquest.Launcher.exe'))) { throw 'Launcher executable not found.' }
Write-Host "Launcher: $output"
Write-Host 'Keep all published files together. No Unity Editor is required on a player machine.'
