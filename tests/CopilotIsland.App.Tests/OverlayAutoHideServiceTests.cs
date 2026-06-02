using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class OverlayAutoHideServiceTests
{
    [Fact]
    public async Task StartAsync_WhenHideWhenNoSessionEnabled_HidesEmptyOverlay()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Behavior = new BehaviorSettings { HideWhenNoSession = true },
        });
        var state = new MutableIslandStateService(IslandViewState.Empty);
        var overlay = new RecordingOverlayWindowService { IsVisible = true };
        var service = CreateService(settings, state, overlay);

        await service.StartAsync(CancellationToken.None);

        Assert.False(overlay.IsVisible);
        Assert.True(overlay.HideCalled);
    }

    [Fact]
    public async Task StateChanged_WhenAutoHiddenAndSessionAppears_RestoresOverlay()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Behavior = new BehaviorSettings { HideWhenNoSession = true },
        });
        var state = new MutableIslandStateService(IslandViewState.Empty);
        var overlay = new RecordingOverlayWindowService { IsVisible = true };
        var service = CreateService(settings, state, overlay);
        await service.StartAsync(CancellationToken.None);

        state.Set(DesignTimeIslandState.Create(IslandSurfaceKind.SessionList));

        Assert.True(overlay.IsVisible);
        Assert.True(overlay.ShowCalled);
    }

    [Fact]
    public async Task StateChanged_WhenStartupSkippedEmptyOverlayAndSessionAppears_ShowsOverlay()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Behavior = new BehaviorSettings { HideWhenNoSession = true },
        });
        var state = new MutableIslandStateService(IslandViewState.Empty);
        var overlay = new RecordingOverlayWindowService { IsVisible = false };
        var service = CreateService(settings, state, overlay);
        await service.StartAsync(CancellationToken.None);

        state.Set(DesignTimeIslandState.Create(IslandSurfaceKind.SessionList));

        Assert.True(overlay.IsVisible);
        Assert.True(overlay.ShowCalled);
    }

    [Fact]
    public async Task SettingsChanged_WhenHideWhenNoSessionDisabled_RestoresAutoHiddenOverlay()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Behavior = new BehaviorSettings { HideWhenNoSession = true },
        });
        var state = new MutableIslandStateService(IslandViewState.Empty);
        var overlay = new RecordingOverlayWindowService { IsVisible = true };
        var service = CreateService(settings, state, overlay);
        await service.StartAsync(CancellationToken.None);

        settings.Update(current => current with
        {
            Behavior = current.Behavior with { HideWhenNoSession = false },
        });

        Assert.True(overlay.IsVisible);
        Assert.True(overlay.ShowCalled);
    }

    [Fact]
    public async Task StartAsync_WhenExplicitSurfaceFixtureIsConfigured_DoesNotAutoHideIdleFixture()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Behavior = new BehaviorSettings { HideWhenNoSession = true },
        });
        var state = new MutableIslandStateService(IslandViewState.Empty);
        var overlay = new RecordingOverlayWindowService { IsVisible = true };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["COPILOTISLAND_SURFACE"] = "idle",
            })
            .Build();
        var service = CreateService(settings, state, overlay, configuration);

        await service.StartAsync(CancellationToken.None);

        Assert.True(overlay.IsVisible);
        Assert.False(overlay.HideCalled);
    }

    private static OverlayAutoHideService CreateService(
        ISettingsService settingsService,
        IIslandStateService stateService,
        IOverlayWindowService overlayWindowService,
        IConfiguration? configuration = null)
    {
        return new OverlayAutoHideService(
            settingsService,
            stateService,
            overlayWindowService,
            configuration ?? new ConfigurationBuilder().Build(),
            NullLogger<OverlayAutoHideService>.Instance);
    }

    private sealed class MutableIslandStateService(IslandViewState state) : IIslandStateService
    {
        public event EventHandler<IslandViewState>? StateChanged;

        private IslandViewState current = state;

        public IslandViewState GetCurrentState() => current;

        public IslandViewState Apply(IslandEvent islandEvent)
        {
            Set(IslandStateReducer.Apply(current, islandEvent));
            return current;
        }

        public void Set(IslandViewState state)
        {
            current = state;
            StateChanged?.Invoke(this, current);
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
        public bool IsVisible { get; set; }

        public bool ShowCalled { get; private set; }

        public bool HideCalled { get; private set; }

        public void Show()
        {
            ShowCalled = true;
            IsVisible = true;
        }

        public void Hide()
        {
            HideCalled = true;
            IsVisible = false;
        }

        public void Toggle()
        {
            IsVisible = !IsVisible;
        }
    }
}
