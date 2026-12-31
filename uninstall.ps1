param([switch]$Purge)
$ErrorActionPreference = 'Continue'
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole(
        [Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run uninstall.ps1 in PowerShell as administrator.'
}
Stop-Service IpGuard -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
sc.exe delete IpGuard | Out-Null

# Remove any firewall rules the service created.
$rulesFile = Join-Path $env:ProgramData 'IpGuard\rules.txt'
if (Test-Path $rulesFile) {
    foreach ($name in Get-Content $rulesFile) {
        if ($name.Trim()) {
            netsh advfirewall firewall delete rule name="$($name.Trim())" | Out-Null
        }
    }
}
Remove-Item (Join-Path $env:ProgramFiles 'IpGuard') -Recurse -Force -ErrorAction SilentlyContinue
if ($Purge) {
    Remove-Item (Join-Path $env:ProgramData 'IpGuard') -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host 'IpGuard removed.'
