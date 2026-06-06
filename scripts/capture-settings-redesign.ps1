param(
    [ValidateSet('light', 'dark')]
    [string]$Theme = 'light',
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    [Parameter(Mandatory = $true)][string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$appPath = Join-Path $repoRoot "src\CopilotIsland.App\bin\$Configuration\net10.0-windows\CopilotIsland.App.exe"
if (-not (Test-Path -LiteralPath $appPath)) {
    throw "Missing app executable: $appPath. Run 'dotnet build CopilotIsland.slnx' first."
}

Get-Process CopilotIsland.App, CopilotIsland.Bridge -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class SettingsCaptureNative
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc f, IntPtr p);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    public static IntPtr FindLargest(int processId)
    {
        IntPtr result = IntPtr.Zero; long best = -1;
        EnumWindows((h, l) => {
            if (!IsWindowVisible(h)) return true;
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid == (uint)processId) {
                Rect r; if (GetWindowRect(h, out r)) {
                    long a = Math.Max(0, r.Right - r.Left) * Math.Max(0, r.Bottom - r.Top);
                    if (a > best) { best = a; result = h; }
                }
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }
}
'@

$settingsPath = Join-Path $env:TEMP "ci-settings-capture-$PID-$([Guid]::NewGuid().ToString('N')).json"
@"
{
  "general": { "theme": "$Theme" },
  "sound": { "enabled": false },
  "tray": { "enabled": false },
  "hooks": { "autoRepairEnabled": false, "enabledSources": [], "customClis": [] },
  "remote": { "autoConnectEnabled": false, "hosts": [] },
  "buddy": { "enabled": false }
}
"@ | Set-Content -LiteralPath $settingsPath -Encoding UTF8

$old = @{ Surface = $env:COPILOTISLAND_SURFACE; Capture = $env:COPILOTISLAND_CAPTURE_TARGET; Store = $env:SettingsStore__FilePath }
$process = $null
try {
    $env:COPILOTISLAND_SURFACE = 'idle'
    $env:COPILOTISLAND_CAPTURE_TARGET = 'settings'
    $env:SettingsStore__FilePath = $settingsPath

    $process = Start-Process -FilePath $appPath -PassThru
    Start-Sleep -Milliseconds 2200
    $process.Refresh()
    if ($process.HasExited) { throw "App exited before capture. ExitCode=$($process.ExitCode)" }

    $handle = [SettingsCaptureNative]::FindLargest($process.Id)
    if ($handle -eq [IntPtr]::Zero) { throw "No visible window for PID $($process.Id)." }

    $rect = New-Object SettingsCaptureNative+Rect
    [void][SettingsCaptureNative]::GetWindowRect($handle, [ref]$rect)
    $w = $rect.Right - $rect.Left; $h = $rect.Bottom - $rect.Top
    $bmp = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $hdc = $g.GetHdc()
        try { [void][SettingsCaptureNative]::PrintWindow($handle, $hdc, 0x00000002) }
        finally { $g.ReleaseHdc($hdc) }
        New-Item -ItemType Directory -Path (Split-Path -Parent $OutputPath) -Force | Out-Null
        $bmp.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $bmp.Dispose() }

    Write-Host "Captured $Theme settings window ${w}x${h} -> $OutputPath"
}
finally {
    if ($null -ne $process -and -not $process.HasExited) { Stop-Process -Id $process.Id -Force; $process.WaitForExit(5000) | Out-Null }
    $env:COPILOTISLAND_SURFACE = $old.Surface
    $env:COPILOTISLAND_CAPTURE_TARGET = $old.Capture
    $env:SettingsStore__FilePath = $old.Store
    Remove-Item -LiteralPath $settingsPath -ErrorAction SilentlyContinue
}
