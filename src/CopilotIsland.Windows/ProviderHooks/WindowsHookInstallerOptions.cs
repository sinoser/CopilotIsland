using System.IO;

namespace CopilotIsland.Windows.ProviderHooks;

public sealed record WindowsHookInstallerOptions(
    string HomeDirectory,
    string CodexHomeDirectory,
    string BridgeCommand,
    bool CreateMissingProviderConfigs = false,
    IReadOnlySet<string>? EnabledSources = null,
    IReadOnlyList<WindowsProviderHookDefinition>? CustomProviders = null)
{
    public static WindowsHookInstallerOptions CreateDefault(string bridgeCommand)
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var codexHome = Environment.GetEnvironmentVariable("CODEX_HOME");
        if (string.IsNullOrWhiteSpace(codexHome))
        {
            codexHome = Path.Combine(profile, ".codex");
        }
        else if (codexHome == "~")
        {
            codexHome = profile;
        }
        else if (codexHome.StartsWith("~/", StringComparison.Ordinal) ||
                 codexHome.StartsWith(@"~\", StringComparison.Ordinal))
        {
            codexHome = Path.Combine(profile, codexHome[2..]);
        }

        return new WindowsHookInstallerOptions(profile, codexHome, bridgeCommand);
    }
}
