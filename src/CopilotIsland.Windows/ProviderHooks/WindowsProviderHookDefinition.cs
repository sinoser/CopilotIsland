namespace CopilotIsland.Windows.ProviderHooks;

public sealed record WindowsProviderHookDefinition(
    string Name,
    string Source,
    string RelativeConfigPath,
    string ConfigKey,
    WindowsHookFormat Format,
    IReadOnlyList<WindowsProviderHookEvent> Events,
    bool UsesCodexHome = false);
