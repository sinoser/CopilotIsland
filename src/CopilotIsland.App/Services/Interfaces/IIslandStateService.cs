using CopilotIsland.Core;

namespace CopilotIsland.App.Services.Interfaces;

public interface IIslandStateService
{
    event EventHandler<IslandViewState>? StateChanged;

    IslandViewState GetCurrentState();

    IslandViewState Apply(IslandEvent islandEvent);
}
