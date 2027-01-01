param(
    [string]$Version = '0.3.1'
)
$ErrorActionPreference = 'Stop'
# Builds self-contained publishes, then an x64 MSI with WiX v4/v5, and
# verifies the finished MSI really contains both executables.
# One-time prerequisite: dotnet tool install --global wix

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version '$Version' is not x.y.z" }

$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root 'publish'
$servicePublish = Join-Path $root 'publish-service'
$clientPublish = Join-Path $root 'publish-client'
$extract = Join-Path $root 'msi-extract'
$out = Join-Path $PSScriptRoot "IpGuard-$Version.msi"

function Invoke-Checked([scriptblock]$Command, [string]$What) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What failed with exit code $LASTEXITCODE" }
}
function Assert-File([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Expected file is missing: $Path" }
}

# The tag / -Version and both project versions must all agree, otherwise
# MajorUpgrade compares the wrong numbers. The MSI ProductVersion is taken
# from the same $Version below.
foreach ($project in @('src\IpGuard.Service\IpGuard.Service.csproj', 'src\IpGuard.Client\IpGuard.Client.csproj')) {
    $text = Get-Content -LiteralPath (Join-Path $root $project) -Raw
    if ($text -notmatch '<Version>([^<]+)</Version>') { throw "No <Version> in $project" }
    if ($Matches[1] -ne $Version) { throw "$project version $($Matches[1]) does not match $Version" }
}

# Start from clean staging folders. The old script published both projects
# straight into a never-cleaned folder, so stale files from an earlier
# build could be harvested into the MSI and mask a missing publish output.
foreach ($dir in @($publish, $servicePublish, $clientPublish, $extract)) {
    if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    New-Item -ItemType Directory -Path $dir | Out-Null
}
if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Force }

# Publish separately so each executable is proven to exist, then merge.
# Shared self-contained runtime files are identical; the client copy wins.
Invoke-Checked { dotnet publish (Join-Path $root 'src\IpGuard.Service\IpGuard.Service.csproj') -c Release -r win-x64 --self-contained true -o $servicePublish } 'Service publish'
Assert-File (Join-Path $servicePublish 'IpGuard.Service.exe')
Invoke-Checked { dotnet publish (Join-Path $root 'src\IpGuard.Client\IpGuard.Client.csproj') -c Release -r win-x64 --self-contained true -o $clientPublish } 'Client publish'
Assert-File (Join-Path $clientPublish 'IpGuard.Client.exe')

Copy-Item -Path (Join-Path $servicePublish '*') -Destination $publish -Recurse -Force
Copy-Item -Path (Join-Path $clientPublish '*') -Destination $publish -Recurse -Force
foreach ($name in @('IpGuard.Client.exe', 'IpGuard.Client.dll', 'IpGuard.Client.deps.json',
                    'IpGuard.Service.exe', 'IpGuard.Service.dll', 'IpGuard.Service.deps.json')) {
    Assert-File (Join-Path $publish $name)
}

# -arch x64 makes this an x64 package; authored components also declare
# Bitness="always64" and INSTALLFOLDER is under ProgramFiles64Folder.
Invoke-Checked { wix build (Join-Path $PSScriptRoot 'IpGuard.wxs') -d "PublishDir=$publish" -d "ProductVersion=$Version" -arch x64 -o $out } 'WiX build'
Assert-File $out

# Verify the finished MSI, not just that WiX exited successfully. An
# administrative install extracts the package payload without installing
# it; this is the check that would have caught the 0.3.0 package, where
# IpGuard.Service.exe belonged to two components and the client had no
# explicit component of its own.
$log = Join-Path $extract 'admin-install.log'
$process = Start-Process -FilePath 'msiexec.exe' -Wait -PassThru -ArgumentList @(
    '/a', "`"$out`"", '/qn', "TARGETDIR=`"$extract`"", '/l*v', "`"$log`""
)
if ($process.ExitCode -ne 0) {
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 50 | Write-Host }
    throw "MSI administrative extraction failed with exit code $($process.ExitCode)"
}

$installed = @{}
foreach ($exe in @('IpGuard.Client.exe', 'IpGuard.Service.exe')) {
    $found = @(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter $exe)
    if ($found.Count -ne 1) { throw "MSI payload contains $exe $($found.Count) times, expected exactly once" }
    $installed[$exe] = $found[0]
    $fileVersion = $found[0].VersionInfo.FileVersion
    if ($fileVersion -notlike "$Version*") { throw "$exe file version '$fileVersion' does not match $Version" }
}
if ($installed['IpGuard.Client.exe'].DirectoryName -ne $installed['IpGuard.Service.exe'].DirectoryName) {
    throw 'Client and service executables are not installed into the same folder'
}
$installDir = $installed['IpGuard.Client.exe'].DirectoryName
foreach ($name in @('IpGuard.Client.dll', 'IpGuard.Client.deps.json', 'IpGuard.Service.dll', 'IpGuard.Service.deps.json')) {
    Assert-File (Join-Path $installDir $name)
}
$fileCount = @(Get-ChildItem -LiteralPath $installDir -Recurse -File).Count
Write-Host "MSI verified: version $Version, $fileCount files in the install folder, client and service executables present exactly once."

Write-Host "MSI built: $out"
