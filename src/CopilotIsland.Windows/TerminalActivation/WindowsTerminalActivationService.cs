using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CopilotIsland.Windows.TerminalActivation;

public sealed class WindowsTerminalActivationService : ITerminalActivationService
{
    private static readonly string[] TerminalProcessNames =
    [
        "WindowsTerminal",
        "wt",
        "OpenConsole",
        "conhost",
        "pwsh",
        "powershell",
        "cmd",
        "wsl",
    ];

    private static readonly string[] ClientProcessNames =
    [
        "Code",
        "Cursor",
        "Trae",
        "Qoder",
        "CodeBuddy",
        "Kiro",
    ];

    public TerminalActivationResult Activate(TerminalActivationTarget? target)
    {
        if (target is null)
        {
            return new TerminalActivationResult(TerminalActivationStatus.NoTarget, "No active island session is available.");
        }

        var windows = EnumerateCandidateWindows().ToList();
        var matched = windows
            .OrderByDescending(window => Score(window, target))
            .FirstOrDefault(window => Score(window, target) > 0);

        if (matched is null)
        {
            return new TerminalActivationResult(
                TerminalActivationStatus.NotFound,
                $"No visible terminal/client window matched session '{target.DisplayName}'.");
        }

        if (TryActivateWindow(matched.Handle))
        {
            return new TerminalActivationResult(
                TerminalActivationStatus.Activated,
                $"Activated {matched.ProcessName} window '{matched.Title}'.",
                matched.Handle);
        }

        return new TerminalActivationResult(
            TerminalActivationStatus.Failed,
            $"Matched {matched.ProcessName} window '{matched.Title}', but Windows refused activation.",
            matched.Handle);
    }

    private static int Score(WindowCandidate window, TerminalActivationTarget target)
    {
        var score = 0;
        var title = window.Title;
        if (!string.IsNullOrWhiteSpace(target.ProviderSessionId)
            && title.Contains(target.ProviderSessionId, StringComparison.OrdinalIgnoreCase))
        {
            score += 100;
        }

        if (!string.IsNullOrWhiteSpace(target.SessionId)
            && title.Contains(target.SessionId, StringComparison.OrdinalIgnoreCase))
        {
            score += 80;
        }

        if (!string.IsNullOrWhiteSpace(target.Cwd))
        {
            var leaf = Path.GetFileName(target.Cwd.TrimEnd('\\', '/'));
            if (!string.IsNullOrWhiteSpace(leaf)
                && title.Contains(leaf, StringComparison.OrdinalIgnoreCase))
            {
                score += 60;
            }
        }

        if (!string.IsNullOrWhiteSpace(target.Source)
            && title.Contains(target.Source, StringComparison.OrdinalIgnoreCase))
        {
            score += 30;
        }

        if (IsKnownTerminalOrClient(window.ProcessName))
        {
            score += 10;
        }

        return score;
    }

    private static IEnumerable<WindowCandidate> EnumerateCandidateWindows()
    {
        var windows = new List<WindowCandidate>();
        EnumWindows((handle, _) =>
        {
            if (!IsWindowVisible(handle) || GetWindowTextLength(handle) == 0)
            {
                return true;
            }

            GetWindowThreadProcessId(handle, out var processId);
            var processName = TryGetProcessName(processId);
            if (processName is null || !IsKnownTerminalOrClient(processName))
            {
                return true;
            }

            var title = GetWindowTitle(handle);
            if (!string.IsNullOrWhiteSpace(title))
            {
                windows.Add(new WindowCandidate(handle, processName, title));
            }

            return true;
        }, IntPtr.Zero);
        return windows;
    }

    private static bool IsKnownTerminalOrClient(string processName)
    {
        return TerminalProcessNames.Concat(ClientProcessNames)
            .Any(name => string.Equals(name, processName, StringComparison.OrdinalIgnoreCase));
    }

    private static bool TryActivateWindow(IntPtr handle)
    {
        if (IsIconic(handle))
        {
            ShowWindow(handle, ShowWindowRestore);
        }

        return SetForegroundWindow(handle);
    }

    private static string? TryGetProcessName(uint processId)
    {
        try
        {
            return Process.GetProcessById((int)processId).ProcessName;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static string GetWindowTitle(IntPtr handle)
    {
        var length = GetWindowTextLength(handle);
        var builder = new StringBuilder(length + 1);
        _ = GetWindowText(handle, builder, builder.Capacity);
        return builder.ToString();
    }

    private sealed record WindowCandidate(IntPtr Handle, string ProcessName, string Title);

    private const int ShowWindowRestore = 9;

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
