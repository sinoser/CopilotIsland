using CopilotIsland.App.Services.Interfaces;

namespace CopilotIsland.App.Services;

public sealed class ThemeService : IThemeService
{
    private readonly ISettingsService settingsService;
    private readonly IThemeResourceApplier applier;
    private AppTheme current;

    public ThemeService(ISettingsService settingsService, IThemeResourceApplier applier)
    {
        this.settingsService = settingsService;
        this.applier = applier;
        current = ParseTheme(settingsService.Current.General.Theme);
    }

    public AppTheme Current => current;

    public event EventHandler<AppTheme>? ThemeChanged;

    public void ApplyInitial()
    {
        current = ParseTheme(settingsService.Current.General.Theme);
        applier.Apply(current);
        ThemeChanged?.Invoke(this, current);
    }

    public void Apply(AppTheme theme)
    {
        current = theme;
        applier.Apply(theme);
        settingsService.Update(settings => settings with
        {
            General = settings.General with { Theme = ToToken(theme) },
        });
        ThemeChanged?.Invoke(this, theme);
    }

    public void Toggle() => Apply(current == AppTheme.Light ? AppTheme.Dark : AppTheme.Light);

    private static string ToToken(AppTheme theme) => theme == AppTheme.Dark ? "dark" : "light";

    private static AppTheme ParseTheme(string? value) =>
        string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase) ? AppTheme.Dark : AppTheme.Light;
}
