[CmdletBinding()]
param(
    [string]$CurrentRoot = '',
    [string]$BaselineRoot = '',
    [string]$DiffRoot = '',
    [string[]]$Surfaces = @(
        'collapsed',
        'idle',
        'session-list',
        'approval',
        'question',
        'completion',
        'settings'
    ),
    [int]$PerChannelTolerance = 3,
    [double]$MaxChangedPixelPercent = 0.50,
    [double]$MaxMeanChannelDelta = 1.50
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

if ([string]::IsNullOrWhiteSpace($DiffRoot)) {
    $DiffRoot = Join-Path $repoRoot 'artifacts\visual-baselines\diff'
}

Add-Type -AssemblyName System.Drawing

function Compare-Png {
    param(
        [Parameter(Mandatory = $true)][string]$Surface,
        [Parameter(Mandatory = $true)][string]$BaselinePath,
        [Parameter(Mandatory = $true)][string]$CurrentPath,
        [Parameter(Mandatory = $true)][string]$DiffPath
    )

    if (-not (Test-Path -LiteralPath $BaselinePath)) {
        throw "Missing visual baseline for '$Surface': $BaselinePath"
    }

    if (-not (Test-Path -LiteralPath $CurrentPath)) {
        throw "Missing current visual capture for '$Surface': $CurrentPath"
    }

    $baseline = [System.Drawing.Bitmap]::FromFile($BaselinePath)
    $current = [System.Drawing.Bitmap]::FromFile($CurrentPath)
    $diff = $null
    try {
        if ($baseline.Width -ne $current.Width -or $baseline.Height -ne $current.Height) {
            return [pscustomobject]@{
                Surface = $Surface
                Width = $current.Width
                Height = $current.Height
                BaselineWidth = $baseline.Width
                BaselineHeight = $baseline.Height
                Pixels = 0
                ChangedPixels = 0
                ChangedPixelPercent = 100.0
                MeanChannelDelta = 255.0
                MaxChannelDelta = 255
                DiffPath = ''
                Passed = $false
                Message = "dimension mismatch: baseline $($baseline.Width)x$($baseline.Height), current $($current.Width)x$($current.Height)"
            }
        }

        $width = $current.Width
        $height = $current.Height
        $pixelCount = [long]$width * [long]$height
        $changedPixels = [long]0
        $channelDeltaTotal = [long]0
        $maxChannelDelta = 0
        $diff = [System.Drawing.Bitmap]::new($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

        for ($y = 0; $y -lt $height; $y++) {
            for ($x = 0; $x -lt $width; $x++) {
                $expected = $baseline.GetPixel($x, $y)
                $actual = $current.GetPixel($x, $y)
                $deltaA = [Math]::Abs($expected.A - $actual.A)
                $deltaR = [Math]::Abs($expected.R - $actual.R)
                $deltaG = [Math]::Abs($expected.G - $actual.G)
                $deltaB = [Math]::Abs($expected.B - $actual.B)
                $pixelMaxDelta = [Math]::Max([Math]::Max($deltaA, $deltaR), [Math]::Max($deltaG, $deltaB))
                $channelDeltaTotal += $deltaA + $deltaR + $deltaG + $deltaB
                if ($pixelMaxDelta -gt $maxChannelDelta) {
                    $maxChannelDelta = $pixelMaxDelta
                }

                if ($pixelMaxDelta -gt $PerChannelTolerance) {
                    $changedPixels++
                    $diff.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(255, 255, 32, 32))
                }
                else {
                    $shade = [byte][Math]::Min(255, [int](($actual.R + $actual.G + $actual.B) / 3))
                    $diff.SetPixel($x, $y, [System.Drawing.Color]::FromArgb(96, $shade, $shade, $shade))
                }
            }
        }

        $changedPercent = if ($pixelCount -eq 0) { 0.0 } else { ($changedPixels * 100.0) / $pixelCount }
        $meanChannelDelta = if ($pixelCount -eq 0) { 0.0 } else { $channelDeltaTotal / ($pixelCount * 4.0) }
        $passed = $changedPercent -le $MaxChangedPixelPercent -and $meanChannelDelta -le $MaxMeanChannelDelta
        if (-not $passed -or $changedPixels -gt 0) {
            $diff.Save($DiffPath, [System.Drawing.Imaging.ImageFormat]::Png)
        }

        return [pscustomobject]@{
            Surface = $Surface
            Width = $width
            Height = $height
            BaselineWidth = $baseline.Width
            BaselineHeight = $baseline.Height
            Pixels = $pixelCount
            ChangedPixels = $changedPixels
            ChangedPixelPercent = [Math]::Round($changedPercent, 4)
            MeanChannelDelta = [Math]::Round($meanChannelDelta, 4)
            MaxChannelDelta = $maxChannelDelta
            DiffPath = if (Test-Path -LiteralPath $DiffPath) { $DiffPath } else { '' }
            Passed = $passed
            Message = if ($passed) { 'ok' } else { 'pixel diff exceeded threshold' }
        }
    }
    finally {
        if ($null -ne $diff) {
            $diff.Dispose()
        }

        $current.Dispose()
        $baseline.Dispose()
    }
}

if (-not (Test-Path -LiteralPath $CurrentRoot)) {
    throw "Missing current visual capture directory: $CurrentRoot. Run scripts\capture-wpf-surfaces.ps1 first."
}

if (-not (Test-Path -LiteralPath $BaselineRoot)) {
    throw "Missing tracked visual baseline directory: $BaselineRoot. Run scripts\promote-wpf-visual-baselines.ps1 after reviewing current captures."
}

New-Item -ItemType Directory -Path $DiffRoot -Force | Out-Null
Get-ChildItem -LiteralPath $DiffRoot -Filter '*.png' -File -ErrorAction SilentlyContinue |
    Remove-Item -Force

$results = New-Object System.Collections.Generic.List[object]
foreach ($surface in $Surfaces) {
    $baselinePath = Join-Path $BaselineRoot "$surface.png"
    $currentPath = Join-Path $CurrentRoot "$surface.png"
    $diffPath = Join-Path $DiffRoot "$surface.diff.png"
    $results.Add((Compare-Png -Surface $surface -BaselinePath $baselinePath -CurrentPath $currentPath -DiffPath $diffPath))
}

$reportPath = Join-Path $DiffRoot 'visual-diff-report.json'
$results.ToArray() | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $reportPath -Encoding UTF8

$results | Format-Table Surface, Width, Height, ChangedPixelPercent, MeanChannelDelta, MaxChannelDelta, Passed, Message -AutoSize
Write-Host "Visual diff report: $reportPath"

$failures = @($results | Where-Object { -not $_.Passed })
if ($failures.Count -gt 0) {
    $summary = ($failures | ForEach-Object { "$($_.Surface): $($_.Message)" }) -join '; '
    throw "WPF visual baseline comparison failed: $summary"
}

Write-Host "WPF visual baseline comparison passed for $($results.Count) surfaces."
