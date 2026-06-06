namespace CopilotIsland.App.Services.Interfaces;

public enum AppTheme
{
    Light,
    Dark,
}

/// <summary>
/// Runtime light/dark theme switching for the CopilotIsland UI.
/// </summary>
public interface IThemeService
{
    AppTheme Current { get; }

    event EventHandler<AppTheme>? ThemeChanged;

    /// <summary>Reads the persisted theme and applies it. Call once at startup on the UI thread.</summary>
    void ApplyInitial();

    /// <summary>Applies a theme, persists the choice, and raises <see cref="ThemeChanged"/>.</summary>
    void Apply(AppTheme theme);

    /// <summary>Flips between light and dark.</summary>
    void Toggle();
}

/// <summary>
/// Swaps the active theme <see cref="System.Windows.ResourceDictionary"/> on the running application.
/// Abstracted so <see cref="IThemeService"/> stays unit-testable without a live WPF Application.
/// </summary>
public interface IThemeResourceApplier
{
    void Apply(AppTheme theme);
}
