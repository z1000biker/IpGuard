$ErrorActionPreference = 'Stop'
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole(
        [Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run install.ps1 in PowerShell as administrator.'
}
$src = Join-Path $PSScriptRoot 'publish'
$dst = Join-Path $env:ProgramFiles 'IpGuard'
if (-not (Test-Path (Join-Path $src 'IpGuard.Service.exe'))) {
    throw 'publish folder missing. Run build.ps1 first.'
}
Stop-Process -Name IpGuard.Client -Force -ErrorAction SilentlyContinue
Stop-Service IpGuard -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
New-Item -ItemType Directory -Force $dst | Out-Null
Copy-Item "$src\*" $dst -Recurse -Force

# Enable dropped-connection logging so the client can count blocks.
netsh advfirewall set allprofiles logging droppedconnections enable | Out-Null

$existing = Get-Service IpGuard -ErrorAction SilentlyContinue
if ($existing) {
    Stop-Service IpGuard -Force -ErrorAction SilentlyContinue
    sc.exe delete IpGuard | Out-Null
    Start-Sleep -Seconds 2
}
sc.exe create IpGuard binPath= "`"$dst\IpGuard.Service.exe`"" start= auto obj= LocalSystem | Out-Null
sc.exe description IpGuard "Local IP blocklist guard (inbound and outbound)" | Out-Null
Start-Service IpGuard
Write-Host "IpGuard service installed and started (Monitor mode by default)."
Write-Host "Client: $dst\IpGuard.Client.exe  (run as administrator to change settings)"
