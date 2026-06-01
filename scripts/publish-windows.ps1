param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$OutputRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot 'artifacts\windows'
}

$publishRoot = Join-Path $OutputRoot 'publish'
$appPublish = Join-Path $publishRoot 'CopilotIsland.App'
$bridgePublish = Join-Path $publishRoot 'CopilotIsland.Bridge'
$packageRoot = Join-Path $OutputRoot 'package'
$packageApp = Join-Path $packageRoot 'CopilotIsland'
$zipPath = Join-Path $OutputRoot "CopilotIsland-windows-$Runtime.zip"

Remove-Item -LiteralPath $publishRoot, $packageRoot, $zipPath -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $appPublish, $bridgePublish, $packageApp | Out-Null

dotnet publish (Join-Path $repoRoot 'src\CopilotIsland.App\CopilotIsland.App.csproj') `
    -c $Configuration `
    -r $Runtime `
    --self-contained false `
    -o $appPublish

dotnet publish (Join-Path $repoRoot 'src\CopilotIsland.Bridge\CopilotIsland.Bridge.csproj') `
    -c $Configuration `
    -r $Runtime `
    --self-contained false `
    -o $bridgePublish

Copy-Item -Path (Join-Path $appPublish '*') -Destination $packageApp -Recurse -Force
Copy-Item -LiteralPath (Join-Path $bridgePublish 'CopilotIsland.Bridge.exe') -Destination $packageApp -Force
Copy-Item -LiteralPath (Join-Path $bridgePublish 'CopilotIsland.Bridge.dll') -Destination $packageApp -Force
Copy-Item -LiteralPath (Join-Path $bridgePublish 'CopilotIsland.Bridge.deps.json') -Destination $packageApp -Force
Copy-Item -LiteralPath (Join-Path $bridgePublish 'CopilotIsland.Bridge.runtimeconfig.json') -Destination $packageApp -Force

$readme = @'
CopilotIsland Windows package

Contents:
- CopilotIsland.App.exe: WPF overlay app.
- CopilotIsland.Bridge.exe: provider hook bridge executable.

This is an unsigned portable package. Installer/signing integration is staged separately.
'@
Set-Content -LiteralPath (Join-Path $packageApp 'README-windows-package.txt') -Value $readme

Compress-Archive -Path (Join-Path $packageApp '*') -DestinationPath $zipPath -Force

$zipInfo = Get-Item -LiteralPath $zipPath
[pscustomobject]@{
    Package = $zipInfo.FullName
    Bytes = $zipInfo.Length
    Runtime = $Runtime
    Configuration = $Configuration
} | Format-List
