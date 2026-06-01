namespace CopilotIsland.Windows.TerminalActivation;

public enum TerminalActivationStatus
{
    Activated,
    NoTarget,
    NotFound,
    Failed,
}

public sealed record TerminalActivationResult(
    TerminalActivationStatus Status,
    string Message,
    IntPtr WindowHandle = default);
