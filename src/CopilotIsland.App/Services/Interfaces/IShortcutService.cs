using CopilotIsland.App.Settings;

namespace CopilotIsland.App.Services.Interfaces;

public interface IShortcutService
{
    IReadOnlyList<ShortcutBinding> GetBindings();
}

