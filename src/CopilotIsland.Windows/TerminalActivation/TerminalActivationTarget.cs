namespace CopilotIsland.Windows.TerminalActivation;

public sealed record TerminalActivationTarget(
    string? SessionId,
    string? ProviderSessionId,
    string Source,
    string? Cwd,
    string DisplayName);
