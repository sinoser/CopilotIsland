using System.IO;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace CopilotIsland.App.Tests;

public sealed class ThemeServiceTests
{
    [Fact]
    public void GeneralSettings_DefaultsToLightTheme()
    {
        var settings = CreateSettingsService(TempSettingsPath());

        Assert.Equal("light", settings.Current.General.Theme);
    }

    [Fact]
    public void Apply_AppliesPersistsAndRaisesEvent()
    {
        var filePath = TempSettingsPath();
        var settings = CreateSettingsService(filePath);
        var applier = new RecordingApplier();
        var service = new ThemeService(settings, applier);
        AppTheme? raised = null;
        service.ThemeChanged += (_, theme) => raised = theme;

        service.Apply(AppTheme.Dark);

        Assert.Equal(AppTheme.Dark, service.Current);
        Assert.Equal(AppTheme.Dark, Assert.Single(applier.Applied));
        Assert.Equal("dark", settings.Current.General.Theme);
        Assert.Equal(AppTheme.Dark, raised);
        Assert.Equal("dark", CreateSettingsService(filePath).Current.General.Theme);
    }

    [Fact]
    public void Toggle_FlipsBetweenLightAndDark()
    {
        var service = new ThemeService(CreateSettingsService(TempSettingsPath()), new RecordingApplier());

        Assert.Equal(AppTheme.Light, service.Current);
        service.Toggle();
        Assert.Equal(AppTheme.Dark, service.Current);
        service.Toggle();
        Assert.Equal(AppTheme.Light, service.Current);
    }

    [Fact]
    public void ApplyInitial_ReadsPersistedTheme()
    {
        var filePath = TempSettingsPath();
        CreateSettingsService(filePath).Update(settings => settings with
        {
            General = settings.General with { Theme = "dark" },
        });
        var applier = new RecordingApplier();
        var service = new ThemeService(CreateSettingsService(filePath), applier);

        service.ApplyInitial();

        Assert.Equal(AppTheme.Dark, service.Current);
        Assert.Equal(AppTheme.Dark, Assert.Single(applier.Applied));
    }

    private static string TempSettingsPath() =>
        Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");

    private static SettingsService CreateSettingsService(string filePath) =>
        new(
            OptionsFactory.Create(new SettingsStoreOptions { FilePath = filePath }),
            NullLogger<SettingsService>.Instance);

    private sealed class RecordingApplier : IThemeResourceApplier
    {
        public List<AppTheme> Applied { get; } = [];

        public void Apply(AppTheme theme) => Applied.Add(theme);
    }
}
