param(
    [string]$Version = '0.3.1'
)
$ErrorActionPreference = 'Stop'
# Builds self-contained publishes, then an x64 MSI with WiX v4/v5, and
# verifies the finished MSI really contains both executables exactly once.
# One-time prerequisite: dotnet tool install --global wix

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version '$Version' is not x.y.z" }

$root = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $root 'publish'
$servicePublish = Join-Path $root 'publish-service'
$clientPublish = Join-Path $root 'publish-client'
$out = Join-Path $PSScriptRoot "IpGuard-$Version.msi"

function Invoke-Checked([scriptblock]$Command, [string]$What) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What failed with exit code $LASTEXITCODE" }
}
function Assert-File([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Expected file is missing: $Path" }
}

# The tag / -Version, both project versions and the MSI ProductVersion must
# all agree, otherwise MajorUpgrade compares the wrong numbers.
foreach ($project in @('src\IpGuard.Service\IpGuard.Service.csproj', 'src\IpGuard.Client\IpGuard.Client.csproj')) {
    $text = Get-Content -LiteralPath (Join-Path $root $project) -Raw
    if ($text -notmatch '<Version>([^<]+)</Version>') { throw "No <Version> in $project" }
    if ($Matches[1] -ne $Version) { throw "$project version $($Matches[1]) does not match $Version" }
}

# Start from clean staging folders. The old script published both projects
# straight into a never-cleaned folder, so stale files from an earlier
# build could be harvested into the MSI and mask a missing publish output.
foreach ($dir in @($publish, $servicePublish, $clientPublish)) {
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

Invoke-Checked { wix build (Join-Path $PSScriptRoot 'IpGuard.wxs') -d "PublishDir=$publish" -d "ProductVersion=$Version" -arch x64 -o $out } 'WiX build'
Assert-File $out

# Verify the MSI tables, not just that WiX exited successfully. This is the
# check that would have caught the 0.3.0 package: IpGuard.Service.exe was
# in two components and the client had no component of its own.
# Rows are returned as tab-joined strings: nested PowerShell arrays do not
# survive function returns reliably.
$installer = New-Object -ComObject WindowsInstaller.Installer
$database = $installer.OpenDatabase($out, 0)
function Get-MsiRows([string]$Sql, [int]$Columns) {
    $view = $database.OpenView($Sql)
    $view.Execute()
    $rows = @()
    while ($record = $view.Fetch()) {
        $cells = @()
        for ($i = 1; $i -le $Columns; $i++) {
            # StringData returns $null for integer columns such as
            # Component.Attributes; fall back to IntegerData for those.
            $value = $record.StringData($i)
            if ($null -eq $value) {
                $intValue = $record.IntegerData($i)
                $value = if ($null -eq $intValue) { '' } else { [string]$intValue }
            }
            $cells += [string]$value
        }
        $rows += ($cells -join "`t")
    }
    $view.Close()
    return , $rows
}
try {
    # Every component installing into INSTALLFOLDER must be a 64-bit
    # component (msidbComponentAttributes64bit = 256), i.e. this really is
    # an x64 package installing under Program Files, not Program Files (x86).
    $attributeRows = Get-MsiRows "SELECT Attributes FROM Component WHERE Directory_ = 'INSTALLFOLDER'" 1
    if ($attributeRows.Count -eq 0) { throw 'MSI has no components installing into INSTALLFOLDER' }
    foreach ($attributes in $attributeRows) {
        if ($attributes -eq '' -or (([int]$attributes -band 256) -eq 0)) {
            throw "MSI component with Attributes '$attributes' is not 64-bit"
        }
    }

    $versionRows = Get-MsiRows "SELECT Value FROM Property WHERE Property = 'ProductVersion'" 1
    $productVersion = $versionRows[0]
    if ($productVersion -ne $Version) { throw "MSI ProductVersion $productVersion does not match $Version" }

    $fileRows = Get-MsiRows 'SELECT File.FileName, Component.Directory_ FROM File, Component WHERE File.Component_ = Component.Component' 2
    $files = @($fileRows | ForEach-Object {
        $cells = $_ -split "`t"
        [pscustomobject]@{ Name = ($cells[0] -split '\|')[-1]; Directory = $cells[1] }
    })
    foreach ($exe in @('IpGuard.Client.exe', 'IpGuard.Service.exe')) {
        $count = @($files | Where-Object { $_.Name -eq $exe }).Count
        if ($count -ne 1) { throw "MSI contains $exe $count times, expected exactly once" }
    }
    $duplicates = @($files | Group-Object { "$($_.Directory)|$($_.Name.ToLowerInvariant())" } |
        Where-Object { $_.Count -gt 1 })
    if ($duplicates.Count -gt 0) { throw "MSI installs the same file from multiple components: $($duplicates.Name -join ', ')" }

    $services = Get-MsiRows 'SELECT Name FROM ServiceInstall' 1
    if ($services -notcontains 'IpGuard') { throw 'MSI has no IpGuard ServiceInstall row' }
    $shortcutRows = Get-MsiRows 'SELECT Name FROM Shortcut' 1
    if ($shortcutRows.Count -lt 3) { throw "MSI has only $($shortcutRows.Count) shortcuts, expected desktop + Start Menu" }
    Write-Host "MSI verified: 64-bit components, ProductVersion $productVersion, $($files.Count) files, client and service executables present exactly once."
}
finally {
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($database)
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($installer)
}

Write-Host "MSI built: $out"
