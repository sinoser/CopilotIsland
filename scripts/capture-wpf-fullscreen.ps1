param(
    [ValidateSet('collapsed', 'idle', 'session-list', 'approval', 'question', 'completion')]
    [string]$Surface = 'approval'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $repoRoot 'src\CopilotIsland.App\bin\Debug\net10.0-windows\CopilotIsland.App.exe'
$outputRoot = Join-Path $repoRoot 'artifacts\visual-baselines\current'

if (-not (Test-Path -LiteralPath $appPath)) {
    throw "Missing app executable: $appPath. Run 'dotnet build CopilotIsland.slnx' first."
}

$existingProcesses = Get-Process CopilotIsland.App, CopilotIsland.Bridge -ErrorAction SilentlyContinue
if ($null -ne $existingProcesses) {
    $processSummary = ($existingProcesses | ForEach-Object { "$($_.ProcessName):$($_.Id)" }) -join ', '
    throw "Full-screen capture requires exclusive access to CopilotIsland runtime processes. Stop existing processes first: $processSummary"
}

function New-IsolatedSettingsFile {
    $settingsPath = Join-Path $env:TEMP "copilotisland-fullscreen-capture-settings-$PID-$([Guid]::NewGuid().ToString('N')).json"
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
Add-Type -AssemblyName System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class CopilotIslandFullscreenCaptureNative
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
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

    [DllImport("gdi32.dll")]
    public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    public static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

    [DllImport("gdi32.dll")]
    public static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    public static extern bool DeleteDC(IntPtr hdc);

    public static IntPtr FindVisibleWindow(int processId)
    {
        IntPtr result = IntPtr.Zero;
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
                result = hWnd;
                return false;
            }

            return true;
        }, IntPtr.Zero);

        return result;
    }
}
'@

function Move-CursorAwayFromOverlay {
    $screenHeight = [CopilotIslandFullscreenCaptureNative]::GetSystemMetrics(1)
    if ($screenHeight -le 0) {
        $screenHeight = 1024
    }

    [CopilotIslandFullscreenCaptureNative]::SetCursorPos(8, [Math]::Max(8, $screenHeight - 8)) | Out-Null
}

function Get-ExpectedBoundsRule {
    param([Parameter(Mandatory = $true)][string]$Surface)

    switch ($Surface) {
        'collapsed' { return @{ Width = 236; MinHeight = 37; MaxHeight = 37 } }
        'idle' { return @{ Width = 190; MinHeight = 37; MaxHeight = 37 } }
        default { return @{ Width = 620; MinHeight = 90; MaxHeight = 520 } }
    }
}

function Save-FullscreenPng {
    param(
        [Parameter(Mandatory = $true)][System.Drawing.Rectangle]$Bounds,
        [Parameter(Mandatory = $true)][string]$Path
    )

    $screenDc = [CopilotIslandFullscreenCaptureNative]::GetDC([IntPtr]::Zero)
    if ($screenDc -eq [IntPtr]::Zero) {
        throw "GetDC failed for the desktop."
    }

    $memoryDc = [IntPtr]::Zero
    $bitmapHandle = [IntPtr]::Zero
    $oldObject = [IntPtr]::Zero
    try {
        $memoryDc = [CopilotIslandFullscreenCaptureNative]::CreateCompatibleDC($screenDc)
        if ($memoryDc -eq [IntPtr]::Zero) {
            throw "CreateCompatibleDC failed for the desktop."
        }

        $bitmapHandle = [CopilotIslandFullscreenCaptureNative]::CreateCompatibleBitmap($screenDc, $Bounds.Width, $Bounds.Height)
        if ($bitmapHandle -eq [IntPtr]::Zero) {
            throw "CreateCompatibleBitmap failed for ${Bounds.Width}x$($Bounds.Height)."
        }

        $oldObject = [CopilotIslandFullscreenCaptureNative]::SelectObject($memoryDc, $bitmapHandle)
        $srccopy = 0x00CC0020
        $captureBlt = 0x40000000
        if (-not [CopilotIslandFullscreenCaptureNative]::BitBlt($memoryDc, 0, 0, $Bounds.Width, $Bounds.Height, $screenDc, $Bounds.Left, $Bounds.Top, $srccopy -bor $captureBlt)) {
            throw "BitBlt failed for desktop capture."
        }

        $bitmap = [System.Drawing.Image]::FromHbitmap($bitmapHandle)
        try {
            $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally {
            $bitmap.Dispose()
        }
    }
    finally {
        if ($oldObject -ne [IntPtr]::Zero -and $memoryDc -ne [IntPtr]::Zero) {
            [CopilotIslandFullscreenCaptureNative]::SelectObject($memoryDc, $oldObject) | Out-Null
        }

        if ($bitmapHandle -ne [IntPtr]::Zero) {
            [CopilotIslandFullscreenCaptureNative]::DeleteObject($bitmapHandle) | Out-Null
        }

        if ($memoryDc -ne [IntPtr]::Zero) {
            [CopilotIslandFullscreenCaptureNative]::DeleteDC($memoryDc) | Out-Null
        }

        [CopilotIslandFullscreenCaptureNative]::ReleaseDC([IntPtr]::Zero, $screenDc) | Out-Null
    }
}

function Test-CapturedWindowRegionVisible {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][CopilotIslandFullscreenCaptureNative+Rect]$WindowRect,
        [Parameter(Mandatory = $true)][System.Drawing.Rectangle]$ScreenBounds
    )

    $bitmap = [System.Drawing.Bitmap]::FromFile($Path)
    try {
        $left = [Math]::Max(0, $WindowRect.Left - $ScreenBounds.Left)
        $top = [Math]::Max(0, $WindowRect.Top - $ScreenBounds.Top)
        $right = [Math]::Min($bitmap.Width, $WindowRect.Right - $ScreenBounds.Left)
        $bottom = [Math]::Min($bitmap.Height, $WindowRect.Bottom - $ScreenBounds.Top)

        if ($right -le $left -or $bottom -le $top) {
            return $false
        }

        $sampleStepX = [Math]::Max(1, [int](($right - $left) / 48))
        $sampleStepY = [Math]::Max(1, [int](($bottom - $top) / 24))
        $nonBlackPixels = 0
        $differentPixels = 0
        $first = $null

        for ($y = $top; $y -lt $bottom; $y += $sampleStepY) {
            for ($x = $left; $x -lt $right; $x += $sampleStepX) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($null -eq $first) {
                    $first = $pixel.ToArgb()
                }

                if (($pixel.R + $pixel.G + $pixel.B) -gt 24) {
                    $nonBlackPixels++
                }

                if ($pixel.ToArgb() -ne $first) {
                    $differentPixels++
                }
            }
        }

        return $nonBlackPixels -gt 12 -and $differentPixels -gt 12
    }
    finally {
        $bitmap.Dispose()
    }
}

$oldSurface = $env:COPILOTISLAND_SURFACE
$oldSettingsStorePath = $env:SettingsStore__FilePath
$smokeSettingsPath = $null
$process = $null

New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null

try {
    $smokeSettingsPath = New-IsolatedSettingsFile
    $env:SettingsStore__FilePath = $smokeSettingsPath

    Move-CursorAwayFromOverlay
    $env:COPILOTISLAND_SURFACE = $Surface
    $process = Start-Process -FilePath $appPath -PassThru
    Start-Sleep -Milliseconds 1800
    $process.Refresh()

    if ($process.HasExited) {
        throw "Surface '$Surface' process exited before full-screen capture. ExitCode=$($process.ExitCode)"
    }

    $handle = [CopilotIslandFullscreenCaptureNative]::FindVisibleWindow($process.Id)
    if ($handle -eq [IntPtr]::Zero) {
        throw "Surface '$Surface' has no visible top-level window."
    }

    $rect = New-Object CopilotIslandFullscreenCaptureNative+Rect
    if (-not [CopilotIslandFullscreenCaptureNative]::GetWindowRect($handle, [ref]$rect)) {
        throw "GetWindowRect failed for window handle $handle."
    }

    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    $expected = Get-ExpectedBoundsRule -Surface $Surface
    if ([Math]::Abs($width - $expected.Width) -gt 2 -or $height -lt $expected.MinHeight -or $height -gt $expected.MaxHeight) {
        throw "Surface '$Surface' expected real window width $($expected.Width) and height in [$($expected.MinHeight), $($expected.MaxHeight)], got ${width}x$height."
    }

    $screenBounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $screenshotPath = Join-Path $outputRoot "fullscreen-$Surface.png"
    Save-FullscreenPng -Bounds $screenBounds -Path $screenshotPath
    if (-not (Test-CapturedWindowRegionVisible -Path $screenshotPath -WindowRect $rect -ScreenBounds $screenBounds)) {
        throw "Full-screen capture did not include a visible overlay region. This capture path is not valid evidence for layered WPF composition."
    }

    $metadataPath = Join-Path $outputRoot "fullscreen-$Surface.json"
    [pscustomobject]@{
        Surface = $Surface
        ScreenshotPath = $screenshotPath
        Screen = @{
            Left = $screenBounds.Left
            Top = $screenBounds.Top
            Width = $screenBounds.Width
            Height = $screenBounds.Height
        }
        Window = @{
            Left = $rect.Left
            Top = $rect.Top
            Width = $width
            Height = $height
        }
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $metadataPath -Encoding UTF8

    [pscustomobject]@{
        Surface = $Surface
        Screenshot = $screenshotPath
        Metadata = $metadataPath
        WindowWidth = $width
        WindowHeight = $height
        ScreenWidth = $screenBounds.Width
        ScreenHeight = $screenBounds.Height
    } | Format-List
}
finally {
    $env:COPILOTISLAND_SURFACE = $oldSurface
    $env:SettingsStore__FilePath = $oldSettingsStorePath
    if ($null -ne $smokeSettingsPath) {
        Remove-Item -LiteralPath $smokeSettingsPath -ErrorAction SilentlyContinue
    }

    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit(5000) | Out-Null
    }
}
