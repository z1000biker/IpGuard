$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
dotnet publish "$root\src\IpGuard.Service\IpGuard.Service.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "$root\publish"
dotnet publish "$root\src\IpGuard.Client\IpGuard.Client.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "$root\publish"
Write-Host "Built into $root\publish"
