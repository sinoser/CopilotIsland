namespace CopilotIsland.App.Options;

public sealed class SettingsStoreOptions
{
    public const string SectionName = "SettingsStore";

    public string? FilePath { get; init; }
}

