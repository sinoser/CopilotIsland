namespace CopilotIsland.Windows.ProviderHooks;

public sealed record WindowsProviderHookEvent(
    string Name,
    int Timeout,
    bool IsAsync);
