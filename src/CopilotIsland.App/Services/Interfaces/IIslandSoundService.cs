using CopilotIsland.Core;

namespace CopilotIsland.App.Services.Interfaces;

public interface IIslandSoundService
{
    void HandleEvent(string eventName);

    void HandleIslandEvent(IslandEvent islandEvent);

    void PlayBoot();

    void Preview(string soundName);

    void PlayFailure();
}
