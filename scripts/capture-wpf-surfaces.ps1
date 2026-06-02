param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $repoRoot "src\CopilotIsland.App\bin\$Configuration\net10.0-windows\CopilotIsland.App.exe"
$outputRoot = Join-Path $repoRoot 'artifacts\visual-baselines\current'

if (-not (Test-Path -LiteralPath $appPath)) {
    throw "Missing app executable: $appPath. Run 'dotnet build CopilotIsland.slnx' first."
}

$existingProcesses = Get-Process CopilotIsland.App, CopilotIsland.Bridge -ErrorAction SilentlyContinue
if ($null -ne $existingProcesses) {
    $processSummary = ($existingProcesses | ForEach-Object { "$($_.ProcessName):$($_.Id)" }) -join ', '
    throw "WPF capture requires exclusive access to CopilotIsland runtime processes. Stop existing processes first: $processSummary"
}

function New-IsolatedSettingsFile {
    $settingsPath = Join-Path $env:TEMP "copilotisland-capture-settings-$PID-$([Guid]::NewGuid().ToString('N')).json"
    @'
{
  "sound": {
    "enabled": false
  },
  "tray": {
    "enabled": false
  },
  "hooks": {
    "autoRepairEnabled": false,
    "enabledSources": [],
    "customClis": []
  },
  "remote": {
    "autoConnectEnabled": false,
    "hosts": []
  },
  "buddy": {
    "enabled": false
  }
}
'@ | Set-Content -LiteralPath $settingsPath -Encoding UTF8
    return $settingsPath
}

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class CopilotIslandCaptureNative
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int nIndex);

    public static IntPtr FindVisibleWindow(int processId, bool largest)
    {
        IntPtr result = IntPtr.Zero;
        long largestArea = -1;
        EnumWindows((hWnd, lParam) =>
        {
            if (!IsWindowVisible(hWnd))
            {
                return true;
            }

            uint windowProcessId;
            GetWindowThreadProcessId(hWnd, out windowProcessId);
            if (windowProcessId == (uint)processId)
            {
                if (!largest)
                {
                    result = hWnd;
                    return false;
                }

                Rect rect;
                if (GetWindowRect(hWnd, out rect))
                {
                    long area = Math.Max(0, rect.Right - rect.Left) * Math.Max(0, rect.Bottom - rect.Top);
                    if (area > largestArea)
                    {
                        largestArea = area;
                        result = hWnd;
                    }
                }
            }

            return true;
        }, IntPtr.Zero);

        return result;
    }
}
'@

function Move-CursorAwayFromOverlay {
    $screenHeight = [CopilotIslandCaptureNative]::GetSystemMetrics(1)
    if ($screenHeight -le 0) {
        $screenHeight = 1024
    }

    [CopilotIslandCaptureNative]::SetCursorPos(8, [Math]::Max(8, $screenHeight - 8)) | Out-Null
}

function Capture-WindowPng {
    param(
        [Parameter(Mandatory = $true)][IntPtr]$WindowHandle,
        [Parameter(Mandatory = $true)][string]$Path
    )

    $rect = New-Object CopilotIslandCaptureNative+Rect
    if (-not [CopilotIslandCaptureNative]::GetWindowRect($WindowHandle, [ref]$rect)) {
        throw "GetWindowRect failed for window handle $WindowHandle."
    }

    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top

    $bitmap = [System.Drawing.Bitmap]::new($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $hdc = $graphics.GetHdc()
        try {
            $flags = 0x00000002
            if (-not [CopilotIslandCaptureNative]::PrintWindow($WindowHandle, $hdc, $flags)) {
                throw "PrintWindow failed for window handle $WindowHandle."
            }
        }
        finally {
            $graphics.ReleaseHdc($hdc)
        }

        $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }

    return [pscustomobject]@{
        Path = $Path
        Width = $width
        Height = $height
    }
}

function Get-ExpectedBoundsRule {
    param([Parameter(Mandatory = $true)][string]$Surface)

    switch ($Surface) {
        'collapsed' { return @{ Width = 236; MinHeight = 37; MaxHeight = 37 } }
        'idle' { return @{ Width = 190; MinHeight = 37; MaxHeight = 37 } }
        'settings' { return @{ Width = 880; MinHeight = 620; MaxHeight = 760 } }
        default { return @{ Width = 620; MinHeight = 90; MaxHeight = 520 } }
    }
}

function Test-ImageNonBlank {
    param([Parameter(Mandatory = $true)][string]$Path)

    $bitmap = [System.Drawing.Bitmap]::FromFile($Path)
    try {
        $sampleStepX = [Math]::Max(1, [int]($bitmap.Width / 24))
        $sampleStepY = [Math]::Max(1, [int]($bitmap.Height / 24))
        $first = $null
        $differentPixels = 0
        $visiblePixels = 0

        for ($y = 0; $y -lt $bitmap.Height; $y += $sampleStepY) {
            for ($x = 0; $x -lt $bitmap.Width; $x += $sampleStepX) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($null -eq $first) {
                    $first = $pixel.ToArgb()
                }

                if ($pixel.A -gt 0) {
                    $visiblePixels++
                }

                if ($pixel.ToArgb() -ne $first) {
                    $differentPixels++
                }
            }
        }

        return $visiblePixels -gt 0 -and $differentPixels -gt 0
    }
    finally {
        $bitmap.Dispose()
    }
}

function Test-ImageHasDarkPixels {
    param([Parameter(Mandatory = $true)][string]$Path)

    $bitmap = [System.Drawing.Bitmap]::FromFile($Path)
    try {
        $sampleStepX = [Math]::Max(1, [int]($bitmap.Width / 48))
        $sampleStepY = [Math]::Max(1, [int]($bitmap.Height / 48))
        $left = [int]($bitmap.Width * 0.08)
        $top = [int]($bitmap.Height * 0.08)
        $right = [int]($bitmap.Width * 0.95)
        $bottom = [int]($bitmap.Height * 0.95)
        $darkPixels = 0

        for ($y = $top; $y -lt $bottom; $y += $sampleStepY) {
            for ($x = $left; $x -lt $right; $x += $sampleStepX) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($pixel.A -gt 0 -and ($pixel.R + $pixel.G + $pixel.B) -lt 96) {
                    $darkPixels++
                }
            }
        }

        return $darkPixels -gt 16
    }
    finally {
        $bitmap.Dispose()
    }
}

function New-ContactSheet {
    param(
        [Parameter(Mandatory = $true)][object[]]$Captures,
        [Parameter(Mandatory = $true)][string]$Path
    )

    $padding = 16
    $labelHeight = 28
    $columns = 2
    $maxWidth = ($Captures | ForEach-Object { $_.Width } | Measure-Object -Maximum).Maximum
    $maxHeight = ($Captures | ForEach-Object { $_.Height } | Measure-Object -Maximum).Maximum
    $rows = [int][Math]::Ceiling($Captures.Count / $columns)
    $sheetWidth = ($columns * $maxWidth) + (($columns + 1) * $padding)
    $sheetHeight = ($rows * ($maxHeight + $labelHeight)) + (($rows + 1) * $padding)

    $sheet = [System.Drawing.Bitmap]::new($sheetWidth, $sheetHeight, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($sheet)
    try {
        $graphics.Clear([System.Drawing.Color]::FromArgb(255, 24, 24, 24))
        $font = [System.Drawing.Font]::new('Consolas', 12)
        $brush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
        try {
            for ($i = 0; $i -lt $Captures.Count; $i++) {
                $capture = $Captures[$i]
                $row = [int][Math]::Floor($i / $columns)
                $column = $i % $columns
                $x = $padding + ($column * ($maxWidth + $padding))
                $y = $padding + ($row * ($maxHeight + $labelHeight + $padding))

                $graphics.DrawString($capture.Surface, $font, $brush, $x, $y)
                $image = [System.Drawing.Image]::FromFile($capture.Path)
                try {
                    $graphics.DrawImageUnscaled($image, $x, $y + $labelHeight)
                }
                finally {
                    $image.Dispose()
                }
            }
        }
        finally {
            $brush.Dispose()
            $font.Dispose()
        }

        $sheet.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $graphics.Dispose()
        $sheet.Dispose()
    }
}

$surfaces = @(
    'collapsed',
    'idle',
    'session-list',
    'approval',
    'question',
    'completion',
    'settings'
)

$oldSurface = $env:COPILOTISLAND_SURFACE
$oldCaptureTarget = $env:COPILOTISLAND_CAPTURE_TARGET
$oldSettingsStorePath = $env:SettingsStore__FilePath
$smokeSettingsPath = $null
$captures = New-Object System.Collections.Generic.List[object]

New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
Remove-Item -LiteralPath (Join-Path $outputRoot '*.png') -ErrorAction SilentlyContinue

try {
    $smokeSettingsPath = New-IsolatedSettingsFile
    $env:SettingsStore__FilePath = $smokeSettingsPath

    foreach ($surface in $surfaces) {
        $process = $null
        try {
            Move-CursorAwayFromOverlay
            if ($surface -eq 'settings') {
                $env:COPILOTISLAND_SURFACE = 'idle'
                $env:COPILOTISLAND_CAPTURE_TARGET = 'settings'
            }
            else {
                $env:COPILOTISLAND_SURFACE = $surface
                $env:COPILOTISLAND_CAPTURE_TARGET = $null
            }

            $process = Start-Process -FilePath $appPath -PassThru
            Start-Sleep -Milliseconds 1800
            $process.Refresh()

            if ($process.HasExited) {
                throw "Surface '$surface' process exited before capture. ExitCode=$($process.ExitCode)"
            }

            $handle = [CopilotIslandCaptureNative]::FindVisibleWindow($process.Id, $surface -eq 'settings')
            if ($handle -eq [IntPtr]::Zero) {
                throw "Surface '$surface' has no visible top-level window."
            }

            $capturePath = Join-Path $outputRoot "$surface.png"
            $capture = Capture-WindowPng -WindowHandle $handle -Path $capturePath
            $expected = Get-ExpectedBoundsRule -Surface $surface
            if ([Math]::Abs($capture.Width - $expected.Width) -gt 2 -or $capture.Height -lt $expected.MinHeight -or $capture.Height -gt $expected.MaxHeight) {
                throw "Surface '$surface' expected capture width $($expected.Width) and height in [$($expected.MinHeight), $($expected.MaxHeight)], got $($capture.Width)x$($capture.Height)."
            }

            if (-not (Test-ImageNonBlank -Path $capturePath)) {
                throw "Surface '$surface' capture appears blank: $capturePath"
            }

            if ($surface -eq 'settings' -and -not (Test-ImageHasDarkPixels -Path $capturePath)) {
                throw "Surface 'settings' capture is missing the dark settings content: $capturePath"
            }

            $captures.Add([pscustomobject]@{
                Surface = $surface
                Path = $capture.Path
                Width = $capture.Width
                Height = $capture.Height
            })
        }
        finally {
            if ($null -ne $process -and -not $process.HasExited) {
                Stop-Process -Id $process.Id -Force
                $process.WaitForExit(5000) | Out-Null
            }
        }
    }
}
finally {
    $env:COPILOTISLAND_SURFACE = $oldSurface
    $env:COPILOTISLAND_CAPTURE_TARGET = $oldCaptureTarget
    $env:SettingsStore__FilePath = $oldSettingsStorePath
    if ($null -ne $smokeSettingsPath) {
        Remove-Item -LiteralPath $smokeSettingsPath -ErrorAction SilentlyContinue
    }
}

$contactSheetPath = Join-Path $outputRoot 'contact-sheet.png'
New-ContactSheet -Captures $captures.ToArray() -Path $contactSheetPath

$captures | Format-Table Surface, Width, Height, Path -AutoSize
Write-Host "WPF surface captures written to $outputRoot"
Write-Host "Contact sheet: $contactSheetPath"
