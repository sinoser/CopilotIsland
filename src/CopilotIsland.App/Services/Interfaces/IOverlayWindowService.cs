namespace CopilotIsland.App.Services.Interfaces;

public interface IOverlayWindowService
{
    bool IsVisible { get; }

    void Show();

    void Hide();

    void Toggle();
}
