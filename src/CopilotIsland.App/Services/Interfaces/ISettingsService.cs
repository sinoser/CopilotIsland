using CopilotIsland.App.Settings;

namespace CopilotIsland.App.Services.Interfaces;

public interface ISettingsService
{
    event EventHandler<CopilotIslandSettings>? SettingsChanged;

    CopilotIslandSettings Current { get; }

    CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update);
}

