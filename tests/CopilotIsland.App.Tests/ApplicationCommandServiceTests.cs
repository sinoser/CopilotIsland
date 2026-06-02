using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using CopilotIsland.Windows.ProviderHooks;
using CopilotIsland.Windows.TerminalActivation;
using Microsoft.Extensions.Logging.Abstractions;

namespace CopilotIsland.App.Tests;

public sealed class ApplicationCommandServiceTests
{
    [Fact]
    public void TrayCommands_InvokeConcreteServices()
    {
        var settings = new RecordingSettingsWindowService();
        var hooks = new RecordingHookManagementService();
        var diagnostics = new RecordingDiagnosticsExportService();
        var updates = new RecordingUpdateCheckService();
        var sound = new RecordingIslandSoundService();
        var terminal = new RecordingTerminalActivationService();
        var settingsService = new FixedSettingsService();
        var service = new ApplicationCommandService(
            new FixedIslandStateService(DesignTimeIslandState.Create()),
            new RecordingPromptResponseService(),
            settingsService,
            new RecordingOverlayWindowService(),
            settings,
            hooks,
            diagnostics,
            updates,
            sound,
            terminal,
            NullLogger<ApplicationCommandService>.Instance);

        service.ShowSettings();
        service.ReinstallHooks();
        service.ExportDiagnostics();
        service.CheckForUpdates();

        Assert.True(settings.WasShown);
        Assert.True(hooks.WasReinstalled);
        Assert.True(diagnostics.WasExported);
        Assert.True(updates.WasChecked);
    }

    [Fact]
    public void TogglePanel_RoutesToOverlayWindowService()
    {
        var overlay = new RecordingOverlayWindowService();
        var service = CreateService(
            DesignTimeIslandState.Create(),
            overlayWindowService: overlay);

        service.Execute(ShortcutAction.TogglePanel);

        Assert.True(overlay.WasToggled);
    }

    [Fact]
    public void ToggleSound_TogglesPersistedSoundSetting()
    {
        var settings = new FixedSettingsService(new CopilotIslandSettings
        {
            Sound = new SoundSettings { Enabled = false },
        });
        var service = CreateService(
            DesignTimeIslandState.Create(),
            settingsService: settings);

        service.ToggleSound();

        Assert.True(settings.Current.Sound.Enabled);
    }

    [Fact]
    public void JumpToTerminal_ActivatesCurrentSessionTarget()
    {
        var terminal = new RecordingTerminalActivationService
        {
            Result = new TerminalActivationResult(TerminalActivationStatus.Activated, "activated"),
        };
        var service = CreateService(
            DesignTimeIslandState.Create(),
            terminalActivationService: terminal);

        service.Execute(ShortcutAction.JumpToTerminal);

        Assert.NotNull(terminal.Target);
        Assert.Equal("claude", terminal.Target.Source);
        Assert.Equal("claude-main", terminal.Target.ProviderSessionId);
    }

    [Fact]
    public void JumpToTerminal_OnFailure_PlaysFailureFeedback()
    {
        var sound = new RecordingIslandSoundService();
        var terminal = new RecordingTerminalActivationService
        {
            Result = new TerminalActivationResult(TerminalActivationStatus.NotFound, "not found"),
        };
        var service = CreateService(
            DesignTimeIslandState.Create(),
            soundService: sound,
            terminalActivationService: terminal);

        service.Execute(ShortcutAction.JumpToTerminal);

        Assert.True(sound.FailureWasPlayed);
    }

    private static ApplicationCommandService CreateService(
        IslandViewState state,
        FixedSettingsService? settingsService = null,
        RecordingOverlayWindowService? overlayWindowService = null,
        RecordingIslandSoundService? soundService = null,
        RecordingTerminalActivationService? terminalActivationService = null)
    {
        return new ApplicationCommandService(
            new FixedIslandStateService(state),
            new RecordingPromptResponseService(),
            settingsService ?? new FixedSettingsService(),
            overlayWindowService ?? new RecordingOverlayWindowService(),
            new RecordingSettingsWindowService(),
            new RecordingHookManagementService(),
            new RecordingDiagnosticsExportService(),
            new RecordingUpdateCheckService(),
            soundService ?? new RecordingIslandSoundService(),
            terminalActivationService ?? new RecordingTerminalActivationService(),
            NullLogger<ApplicationCommandService>.Instance);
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

    private sealed class FixedSettingsService(CopilotIslandSettings? settings = null) : ISettingsService
    {
        public event EventHandler<CopilotIslandSettings>? SettingsChanged;

        public CopilotIslandSettings Current { get; private set; } = settings ?? new CopilotIslandSettings();

        public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
        {
            Current = update(Current);
            SettingsChanged?.Invoke(this, Current);
            return Current;
        }
    }

    private sealed class RecordingPromptResponseService : IPromptResponseService
    {
        public Task<ApprovalResponseSnapshot> RequestApprovalAsync(
            ApprovalRequestedEvent islandEvent,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(PromptResponseFactory.CreateApproval(islandEvent.Approval.SessionId, ApprovalDecision.Allow));
        }

        public Task<QuestionResponseSnapshot> RequestQuestionAsync(
            QuestionRequestedEvent islandEvent,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(PromptResponseFactory.CreateQuestion(islandEvent.Question.SessionId, [], null, skipped: true));
        }

        public bool ResolveApproval(string sessionId, ApprovalDecision decision) => true;

        public bool ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped) => true;
    }

    private sealed class RecordingOverlayWindowService : IOverlayWindowService
    {
        public bool IsVisible { get; private set; }

        public bool WasToggled { get; private set; }

        public void Show()
        {
            IsVisible = true;
        }

        public void Hide()
        {
            IsVisible = false;
        }

        public void Toggle()
        {
            WasToggled = true;
            IsVisible = !IsVisible;
        }
    }

    private sealed class RecordingSettingsWindowService : ISettingsWindowService
    {
        public bool WasShown { get; private set; }

        public void Show()
        {
            WasShown = true;
        }
    }

    private sealed class RecordingHookManagementService : IHookManagementService
    {
        public bool WasReinstalled { get; private set; }

        public string Reinstall()
        {
            WasReinstalled = true;
            return "hooks.txt";
        }
    }

    private sealed class RecordingDiagnosticsExportService : IDiagnosticsExportService
    {
        public bool WasExported { get; private set; }

        public string Export()
        {
            WasExported = true;
            return "diagnostics.zip";
        }
    }

    private sealed class RecordingUpdateCheckService : IUpdateCheckService
    {
        public bool WasChecked { get; private set; }

        public string Check()
        {
            WasChecked = true;
            return "checked";
        }

        public UpdateCheckSnapshot GetSnapshot()
        {
            return new UpdateCheckSnapshot(
                "checked",
                "checked",
                "1.0.0",
                "1.0.0",
                null,
                false,
                DateTimeOffset.UtcNow,
                "https://api.github.com/repos/sinoser/CopilotIsland/releases",
                "sinoser/CopilotIsland",
                false);
        }
    }

    private sealed class RecordingIslandSoundService : IIslandSoundService
    {
        public bool FailureWasPlayed { get; private set; }

        public void HandleEvent(string eventName)
        {
        }

        public void HandleIslandEvent(IslandEvent islandEvent)
        {
        }

        public void PlayBoot()
        {
        }

        public void Preview(string soundName)
        {
        }

        public void PlayFailure()
        {
            FailureWasPlayed = true;
        }
    }

    private sealed class RecordingTerminalActivationService : ITerminalActivationService
    {
        public TerminalActivationTarget? Target { get; private set; }

        public TerminalActivationResult Result { get; init; } =
            new(TerminalActivationStatus.NotFound, "not found");

        public TerminalActivationResult Activate(TerminalActivationTarget? target)
        {
            Target = target;
            return Result;
        }
    }
}
