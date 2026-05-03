# Build a distribution zip of SandboxMode.
#
# Output: dist/SandboxMode-<version>.zip
# Layout inside zip: BepInEx/plugins/SandboxMode/SandboxMode.dll
# Users extract directly into their game folder.

[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$repoRoot   = Split-Path -Parent $PSScriptRoot
$csproj     = Join-Path $repoRoot 'src\SandboxMode.csproj'
$distDir    = Join-Path $repoRoot 'dist'
$stagingDir = Join-Path $distDir 'staging'

if (-not (Test-Path $csproj)) {
    throw "csproj not found at $csproj"
}

# 1. Build
Write-Host "Building $csproj ($Configuration)..." -ForegroundColor Cyan
& dotnet build $csproj -c $Configuration -nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed (exit $LASTEXITCODE)"
}

# 2. Resolve built DLL + version
$dllPath = Join-Path $repoRoot "src\bin\$Configuration\SandboxMode.dll"
if (-not (Test-Path $dllPath)) {
    throw "Built DLL not found at $dllPath"
}

$fileVersion = ([System.Diagnostics.FileVersionInfo]::GetVersionInfo($dllPath).FileVersion)
# Strip the trailing ".0" that MSBuild adds when csproj <Version> is "x.y.z"
$version = $fileVersion -replace '\.0$', ''
Write-Host "Version: $version" -ForegroundColor Cyan

# 3. Stage tree mirroring the user's game folder
if (Test-Path $stagingDir) { Remove-Item -Recurse -Force $stagingDir }
$pluginDir = Join-Path $stagingDir 'BepInEx\plugins\SandboxMode'
New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null

Copy-Item $dllPath -Destination $pluginDir
$readme = Join-Path $repoRoot 'README.md'
if (Test-Path $readme) {
    Copy-Item $readme -Destination $pluginDir
}

# 4. Zip it
$zipName = "SandboxMode-$version.zip"
$zipPath = Join-Path $distDir $zipName
if (Test-Path $zipPath) { Remove-Item $zipPath }

Write-Host "Packaging $zipName..." -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $stagingDir 'BepInEx') -DestinationPath $zipPath

# 5. Cleanup staging
Remove-Item -Recurse -Force $stagingDir

# 6. Report
$sizeKB = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)
Write-Host ""
Write-Host "Built $zipPath ($sizeKB KB)" -ForegroundColor Green
Write-Host ""
Write-Host "Friends install by extracting the zip into:" -ForegroundColor Gray
Write-Host "  [Steam]\steamapps\common\Gamble With Your Friends\" -ForegroundColor Gray
Write-Host "(BepInEx 5.4.23.5+ must already be installed there.)" -ForegroundColor Gray
