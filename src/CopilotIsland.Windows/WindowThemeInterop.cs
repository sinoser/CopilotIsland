using System.Runtime.InteropServices;

namespace CopilotIsland.Windows;

/// <summary>
/// Win32/DWM helpers for syncing a window's non-client area (title bar) with the app theme.
/// </summary>
public static class WindowThemeInterop
{
    private const int DwmwaUseImmersiveDarkMode = 20;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>
    /// Switches the standard title bar between light and dark. No-op / silently ignored on OS
    /// builds that do not support the attribute.
    /// </summary>
    public static void SetImmersiveDarkMode(IntPtr hwnd, bool enabled)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var value = enabled ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref value, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // dwmapi unavailable — non-critical, leave the title bar as-is.
        }
        catch (EntryPointNotFoundException)
        {
            // Attribute unsupported on this OS build — non-critical.
        }
    }
}
