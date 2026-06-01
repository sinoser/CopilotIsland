using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CopilotIsland.Windows.TerminalActivation;

public sealed class WindowsTerminalVisibilityService : ITerminalVisibilityService
{
    public bool IsSessionVisible(TerminalActivationTarget target)
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero || !IsWindowVisible(foreground))
        {
            return false;
        }

        var title = GetWindowTitle(foreground);
        if (string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(target.ProviderSessionId)
            && title.Contains(target.ProviderSessionId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(target.SessionId)
            && title.Contains(target.SessionId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(target.Cwd))
        {
            var leaf = Path.GetFileName(target.Cwd.TrimEnd('\\', '/'));
            if (!string.IsNullOrWhiteSpace(leaf)
                && title.Contains(leaf, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return !string.IsNullOrWhiteSpace(target.Source)
            && title.Contains(target.Source, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetWindowTitle(IntPtr handle)
    {
        var length = GetWindowTextLength(handle);
        var builder = new StringBuilder(length + 1);
        _ = GetWindowText(handle, builder, builder.Capacity);
        return builder.ToString();
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);
}
