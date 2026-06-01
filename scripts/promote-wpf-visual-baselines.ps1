[CmdletBinding()]
param(
    [string]$CurrentRoot = '',
    [string]$BaselineRoot = '',
    [string[]]$Surfaces = @(
        'collapsed',
        'idle',
        'session-list',
        'approval',
        'question',
        'completion',
        'settings'
    )
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($CurrentRoot)) {
    $CurrentRoot = Join-Path $repoRoot 'artifacts\visual-baselines\current'
}

if ([string]::IsNullOrWhiteSpace($BaselineRoot)) {
    $BaselineRoot = Join-Path $repoRoot 'tests\visual-baselines\wpf'
}

Add-Type -AssemblyName System.Drawing

function Get-PngSize {
    param([Parameter(Mandatory = $true)][string]$Path)

    $image = [System.Drawing.Image]::FromFile($Path)
    try {
        return [pscustomobject]@{
            Width = $image.Width
            Height = $image.Height
        }
    }
    finally {
        $image.Dispose()
    }
}

if (-not (Test-Path -LiteralPath $CurrentRoot)) {
    throw "Missing current visual capture directory: $CurrentRoot. Run scripts\capture-wpf-surfaces.ps1 first."
}

New-Item -ItemType Directory -Path $BaselineRoot -Force | Out-Null

$entries = New-Object System.Collections.Generic.List[object]
foreach ($surface in $Surfaces) {
    $currentPath = Join-Path $CurrentRoot "$surface.png"
    if (-not (Test-Path -LiteralPath $currentPath)) {
        throw "Missing current visual capture for '$surface': $currentPath"
    }

    $baselinePath = Join-Path $BaselineRoot "$surface.png"
    Copy-Item -LiteralPath $currentPath -Destination $baselinePath -Force
    $size = Get-PngSize -Path $baselinePath
    $entries.Add([pscustomobject]@{
        surface = $surface
        file = "$surface.png"
        width = $size.Width
        height = $size.Height
    })
}

$manifest = [pscustomobject]@{
    version = 1
    description = 'CopilotIsland WPF visual baselines. Promote only after contact-sheet review.'
    surfaces = $entries.ToArray()
}
$manifestPath = Join-Path $BaselineRoot 'baseline-manifest.json'
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

$entries | Format-Table surface, width, height, file -AutoSize
Write-Host "Promoted WPF visual baselines to $BaselineRoot"
