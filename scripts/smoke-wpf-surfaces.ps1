Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $repoRoot 'src\CopilotIsland.App\bin\Debug\net10.0-windows\CopilotIsland.App.exe'

if (-not (Test-Path -LiteralPath $appPath)) {
    throw "Missing app executable: $appPath. Run 'dotnet build CopilotIsland.slnx' first."
}

$existingProcesses = Get-Process CopilotIsland.App, CopilotIsland.Bridge -ErrorAction SilentlyContinue
if ($null -ne $existingProcesses) {
    $processSummary = ($existingProcesses | ForEach-Object { "$($_.ProcessName):$($_.Id)" }) -join ', '
    throw "WPF surface smoke requires exclusive access to CopilotIsland runtime processes. Stop existing processes first: $processSummary"
}

function New-IsolatedSettingsFile {
    $settingsPath = Join-Path $env:TEMP "copilotisland-wpf-smoke-settings-$PID-$([Guid]::NewGuid().ToString('N')).json"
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

Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class CopilotIslandWindowProbe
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

    public static IntPtr FindVisibleWindow(int processId)
    {
        IntPtr result = IntPtr.Zero;
        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                uint windowProcessId;
                GetWindowThreadProcessId(hWnd, out windowProcessId);
                if (windowProcessId == (uint)processId)
                {
                    result = hWnd;
                    return false;
                }
            }

            return true;
        }, IntPtr.Zero);

        return result;
    }
}
'@

function Move-CursorAwayFromOverlay {
    $screenHeight = [CopilotIslandWindowProbe]::GetSystemMetrics(1)
    if ($screenHeight -le 0) {
        $screenHeight = 1024
    }

    [CopilotIslandWindowProbe]::SetCursorPos(8, [Math]::Max(8, $screenHeight - 8)) | Out-Null
}

function Get-ExpectedBoundsRule {
    param([Parameter(Mandatory = $true)][string]$Surface)

    switch ($Surface) {
        'collapsed' { return @{ Width = 236; MinHeight = 37; MaxHeight = 37 } }
        'idle' { return @{ Width = 190; MinHeight = 37; MaxHeight = 37 } }
        default { return @{ Width = 620; MinHeight = 90; MaxHeight = 520 } }
    }
}

$surfaces = @(
    'collapsed',
    'idle',
    'session-list',
    'approval',
    'question',
    'completion'
)

$oldSurface = $env:COPILOTISLAND_SURFACE
$oldSettingsStorePath = $env:SettingsStore__FilePath
$smokeSettingsPath = $null
$results = New-Object System.Collections.Generic.List[object]

try {
    $smokeSettingsPath = New-IsolatedSettingsFile
    $env:SettingsStore__FilePath = $smokeSettingsPath

    foreach ($surface in $surfaces) {
        $process = $null
        try {
            Move-CursorAwayFromOverlay
            $env:COPILOTISLAND_SURFACE = $surface
            $process = Start-Process -FilePath $appPath -PassThru
            Start-Sleep -Milliseconds 1500

            $process.Refresh()
            $handle = if ($process.HasExited) { [IntPtr]::Zero } else { [CopilotIslandWindowProbe]::FindVisibleWindow($process.Id) }
            $visibleWindows = if ($handle -eq [IntPtr]::Zero) { 0 } else { 1 }
            $rect = New-Object CopilotIslandWindowProbe+Rect
            $width = 0
            $height = 0
            if ($handle -ne [IntPtr]::Zero -and [CopilotIslandWindowProbe]::GetWindowRect($handle, [ref]$rect)) {
                $width = $rect.Right - $rect.Left
                $height = $rect.Bottom - $rect.Top
            }

            $result = [pscustomobject]@{
                Surface = $surface
                Started = -not $process.HasExited
                VisibleWindows = $visibleWindows
                Width = $width
                Height = $height
                Responding = (-not $process.HasExited) -and $process.Responding
                ExitCode = if ($process.HasExited) { $process.ExitCode } else { $null }
            }
            $results.Add($result)

            if (-not $result.Started) {
                throw "Surface '$surface' process exited before verification. ExitCode=$($result.ExitCode)"
            }

            if ($result.VisibleWindows -ne 1) {
                throw "Surface '$surface' expected one visible top-level window, got $($result.VisibleWindows)."
            }

            $expected = Get-ExpectedBoundsRule -Surface $surface
            if ([Math]::Abs($result.Width - $expected.Width) -gt 2 -or $result.Height -lt $expected.MinHeight -or $result.Height -gt $expected.MaxHeight) {
                throw "Surface '$surface' expected width $($expected.Width) and height in [$($expected.MinHeight), $($expected.MaxHeight)], got $($result.Width)x$($result.Height)."
            }

            if (-not $result.Responding) {
                throw "Surface '$surface' process did not remain responsive."
            }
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
    $env:SettingsStore__FilePath = $oldSettingsStorePath
    if ($null -ne $smokeSettingsPath) {
        Remove-Item -LiteralPath $smokeSettingsPath -ErrorAction SilentlyContinue
    }
}

$results | Format-Table -AutoSize
Write-Host "WPF surface smoke passed for $($surfaces.Count) surfaces."
