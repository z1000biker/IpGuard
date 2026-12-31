$ErrorActionPreference = 'Stop'
# Builds a self-contained publish, then an MSI with WiX v4/v5.
# One-time prerequisite: dotnet tool install --global wix
$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root 'publish'
$out = Join-Path $PSScriptRoot 'IpGuard-0.3.0.msi'

dotnet publish (Join-Path $root 'src\IpGuard.Service\IpGuard.Service.csproj') `
    -c Release -r win-x64 --self-contained true -o $publish
dotnet publish (Join-Path $root 'src\IpGuard.Client\IpGuard.Client.csproj') `
    -c Release -r win-x64 --self-contained true -o $publish

wix build (Join-Path $PSScriptRoot 'IpGuard.wxs') `
    -d PublishDir=$publish -arch x64 -o $out
Write-Host "MSI built: $out"
