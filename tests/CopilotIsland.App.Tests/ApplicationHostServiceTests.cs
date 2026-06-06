using CopilotIsland.App.Hosting;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class ApplicationHostServiceTests
{
    [Fact]
    public async Task StartAsync_WhenProductionStateIsEmptyAndHideWhenNoSessionEnabled_DoesNotShowOverlay()
    {
        var overlay = new RecordingOverlayWindowService();
        var sound = new RecordingIslandSoundService();
        var service = CreateService(
            overlay,
            new FixedIslandStateService(IslandViewState.Empty),
            new FixedSettingsService(new CopilotIslandSettings()),
            soundService: sound);

        await service.StartAsync(CancellationToken.None);

        Assert.False(overlay.ShowCalled);
        Assert.True(overlay.IsVisible is false);
        Assert.True(sound.BootWasPlayed);
    }

    [Fact]
    public async Task StartAsync_WhenHideWhenNoSessionDisabled_ShowsIdleOverlay()
    {
        var overlay = new RecordingOverlayWindowService();
        var service = CreateService(
            overlay,
            new FixedIslandStateService(IslandViewState.Empty),
            new FixedSettingsService(new CopilotIslandSettings
            {
                Behavior = new BehaviorSettings { HideWhenNoSession = false },
            }));

        await service.StartAsync(CancellationToken.None);

        Assert.True(overlay.ShowCalled);
        Assert.True(overlay.IsVisible);
    }

    [Fact]
    public async Task StartAsync_WhenExplicitSurfaceFixtureIsConfigured_ShowsOverlay()
    {
        var overlay = new RecordingOverlayWindowService();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "session-list",
            })
            .Build();
        var service = CreateService(
            overlay,
            new FixedIslandStateService(IslandViewState.Empty),
            new FixedSettingsService(new CopilotIslandSettings()),
            configuration);

        await service.StartAsync(CancellationToken.None);

        Assert.True(overlay.ShowCalled);
        Assert.True(overlay.IsVisible);
    }

    [Fact]
    public async Task StartAsync_WhenSettingsCaptureIsConfigured_ShowsOverlayAndSettings()
    {
        var overlay = new RecordingOverlayWindowService();
        var settingsWindow = new RecordingSettingsWindowService();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_CAPTURE_TARGET"] = "settings",
            })
            .Build();
        var service = CreateService(
            overlay,
            new FixedIslandStateService(IslandViewState.Empty),
            new FixedSettingsService(new CopilotIslandSettings()),
            configuration,
            settingsWindow: settingsWindow);

        await service.StartAsync(CancellationToken.None);

        Assert.True(overlay.ShowCalled);
        Assert.True(settingsWindow.ShowCalled);
    }

    [Fact]
    public async Task StartAsync_WhenStateHasSessionActivity_ShowsOverlay()
    {
        var overlay = new RecordingOverlayWindowService();
        var service = CreateService(
            overlay,
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.SessionList)),
            new FixedSettingsService(new CopilotIslandSettings()));

        await service.StartAsync(CancellationToken.None);

        Assert.True(overlay.ShowCalled);
        Assert.True(overlay.IsVisible);
    }

    private static ApplicationHostService CreateService(
        IOverlayWindowService overlayWindowService,
        IIslandStateService stateService,
        ISettingsService settingsService,
        IConfiguration? configuration = null,
        IIslandSoundService? soundService = null,
        ISettingsWindowService? settingsWindow = null)
    {
        return new ApplicationHostService(
            overlayWindowService,
            stateService,
            settingsService,
            soundService ?? new RecordingIslandSoundService(),
            settingsWindow ?? new RecordingSettingsWindowService(),
            new StubThemeService(),
            configuration ?? new ConfigurationBuilder().Build(),
            NullLogger<ApplicationHostService>.Instance);
    }

    private sealed class StubThemeService : IThemeService
    {
        public AppTheme Current => AppTheme.Light;

        public event EventHandler<AppTheme>? ThemeChanged;

        public void ApplyInitial() => ThemeChanged?.Invoke(this, Current);

        public void Apply(AppTheme theme)
        {
        }

        public void Toggle()
        {
        }
    }

    private sealed class FixedIslandStateService(IslandViewState state) : IIslandStateService
    {
        public event EventHandler<IslandViewState>? StateChanged;

        public IslandViewState GetCurrentState() => state;

        public IslandViewState Apply(IslandEvent islandEvent)
        {
            StateChanged?.Invoke(this, state);
            return state;
        }
    }

    private sealed class FixedSettingsService(CopilotIslandSettings settings) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings;

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }

    private sealed class RecordingOverlayWindowService : IOverlayWindowService
    {
        public bool IsVisible { get; private set; }

        public bool ShowCalled { get; private set; }

        public void Show()
        {
            ShowCalled = true;
            IsVisible = true;
        }

        public void Hide()
        {
            IsVisible = false;
        }

        public void Toggle()
        {
            IsVisible = !IsVisible;
        }
    }

    private sealed class RecordingIslandSoundService : IIslandSoundService
    {
        public bool BootWasPlayed { get; private set; }

        public void HandleEvent(string eventName)
        {
        }

        public void HandleIslandEvent(IslandEvent islandEvent)
        {
        }

        public void PlayBoot()
        {
            BootWasPlayed = true;
        }

        public void Preview(string soundName)
        {
        }

        public void PlayFailure()
        {
        }
    }

    private sealed class RecordingSettingsWindowService : ISettingsWindowService
    {
        public bool ShowCalled { get; private set; }

        public void Show()
        {
            ShowCalled = true;
        }
    }
}
