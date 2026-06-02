using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.App.ViewModels;
using CopilotIsland.Core;

namespace CopilotIsland.App.Tests;

public sealed class OverlayViewModelTests
{
    [Theory]
    [InlineData(IslandSurfaceKind.Collapsed, 236)]
    [InlineData(IslandSurfaceKind.Idle, 190)]
    [InlineData(IslandSurfaceKind.SessionList, 620)]
    [InlineData(IslandSurfaceKind.ApprovalCard, 620)]
    [InlineData(IslandSurfaceKind.QuestionCard, 620)]
    [InlineData(IslandSurfaceKind.CompletionCard, 620)]
    public void PanelWidth_MatchesSurfacePresentationContract(IslandSurfaceKind surfaceKind, double expectedWidth)
    {
        var viewModel = CreateViewModel(new FixedIslandStateService(DesignTimeIslandState.Create(surfaceKind)));

        Assert.Equal(expectedWidth, viewModel.PanelWidth);
    }

    [Fact]
    public void Sessions_ProjectsCoreSessionDictionaryForWpfBinding()
    {
        var viewModel = CreateViewModel(new FixedIslandStateService(DesignTimeIslandState.Create()));

        Assert.Equal(4, viewModel.Sessions.Count);
        Assert.Equal(4, viewModel.TotalSessionCount);
        Assert.Equal(4, viewModel.ActiveSessionCount);
        Assert.Equal("claude-main", viewModel.ActiveSession?.ProviderSessionId);
    }

    [Fact]
    public void ApprovalSurface_ProjectsPromptAndSessionForCardBinding()
    {
        var viewModel = CreateViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.ApprovalCard)));

        Assert.Equal(IslandSurfaceKind.ApprovalCard, viewModel.Surface.Kind);
        Assert.Equal("Bash", viewModel.PendingApproval?.Tool);
        Assert.Equal("gemini-docs", viewModel.SurfaceSession?.ProviderSessionId);
        Assert.Equal("gemini", viewModel.CompactSource);
    }

    [Fact]
    public void StateChange_RaisesNotificationsForDerivedBindingProperties()
    {
        var viewModel = CreateViewModel(new FixedIslandStateService(DesignTimeIslandState.Create()));
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        viewModel.State = DesignTimeIslandState.Create(IslandSurfaceKind.Idle);

        Assert.Contains(nameof(OverlayViewModel.State), changedProperties);
        Assert.Contains(nameof(OverlayViewModel.Surface), changedProperties);
        Assert.Contains(nameof(OverlayViewModel.Sessions), changedProperties);
        Assert.Contains(nameof(OverlayViewModel.PanelWidth), changedProperties);
        Assert.Equal(IslandSurfaceKind.Idle, viewModel.Surface.Kind);
        Assert.Empty(viewModel.Sessions);
    }

    [Fact]
    public void ServiceStateChanged_RefreshesViewModelState()
    {
        var service = new FixedIslandStateService(DesignTimeIslandState.Create());
        var viewModel = CreateViewModel(service);

        service.Apply(new SessionCompletedEvent("claude-main"));

        Assert.Equal(IslandSurfaceKind.CompletionCard, viewModel.Surface.Kind);
        Assert.Equal("claude-main", viewModel.CompletedSession?.ProviderSessionId);
    }

    [Fact]
    public void ResolveApprovalCommand_ForwardsDecisionToCommandService()
    {
        var commandService = new RecordingCommandService();
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.ApprovalCard)),
            commandService,
            CreateLocalization());

        viewModel.ResolveApprovalCommand.Execute("Allow");

        Assert.Equal("gemini-docs", commandService.ApprovalSessionId);
        Assert.Equal(ApprovalDecision.Allow, commandService.ApprovalDecision);
    }

    [Fact]
    public void SkipQuestionCommand_ForwardsSkippedQuestionResponse()
    {
        var commandService = new RecordingCommandService();
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard)),
            commandService,
            CreateLocalization());

        viewModel.SkipQuestionCommand.Execute(null);

        Assert.Equal("qoder-question", commandService.QuestionSessionId);
        Assert.True(commandService.QuestionSkipped);
    }

    [Fact]
    public void ConfirmQuestionCommand_ForwardsSelectedOptionsAndFreeText()
    {
        var commandService = new RecordingCommandService();
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard)),
            commandService,
            CreateLocalization());

        viewModel.ToggleQuestionOptionCommand.Execute(viewModel.QuestionOptions[1]);
        viewModel.QuestionFreeText = "Use the interactive path";
        viewModel.ConfirmQuestionCommand.Execute(null);

        Assert.Equal("qoder-question", commandService.QuestionSessionId);
        Assert.Equal(["IPC first"], commandService.QuestionSelectedOptions);
        Assert.Equal("Use the interactive path", commandService.QuestionFreeText);
        Assert.False(commandService.QuestionSkipped);
    }

    [Fact]
    public void ToggleQuestionOption_ForSingleChoice_ClearsOtherSelections()
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard)),
            new RecordingCommandService(),
            CreateLocalization());

        viewModel.ToggleQuestionOptionCommand.Execute(viewModel.QuestionOptions[0]);
        viewModel.ToggleQuestionOptionCommand.Execute(viewModel.QuestionOptions[2]);

        Assert.False(viewModel.QuestionOptions[0].IsSelected);
        Assert.False(viewModel.QuestionOptions[1].IsSelected);
        Assert.True(viewModel.QuestionOptions[2].IsSelected);
    }

    [Fact]
    public void ToggleQuestionOption_ForMultiChoice_PreservesOtherSelections()
    {
        var questionState = DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard) with
        {
            PendingQuestion = DesignTimeIslandState.Create(IslandSurfaceKind.QuestionCard).PendingQuestion! with
            {
                AllowsMultiple = true,
            },
        };
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(questionState),
            new RecordingCommandService(),
            CreateLocalization());

        viewModel.ToggleQuestionOptionCommand.Execute(viewModel.QuestionOptions[0]);
        viewModel.ToggleQuestionOptionCommand.Execute(viewModel.QuestionOptions[1]);

        Assert.True(viewModel.QuestionOptions[0].IsSelected);
        Assert.True(viewModel.QuestionOptions[1].IsSelected);
        Assert.False(viewModel.QuestionOptions[2].IsSelected);
    }

    [Fact]
    public async Task HoverCollapsedSurface_ExpandsAfterDelay()
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.Collapsed)),
            new RecordingCommandService(),
            CreateLocalization(),
            TimeSpan.FromMilliseconds(5));

        viewModel.BeginPointerHover();
        await Task.Delay(50);

        Assert.True(viewModel.IsHoverExpanded);
        Assert.Equal(IslandSurfaceKind.SessionList, viewModel.Surface.Kind);
        Assert.Equal(620, viewModel.PanelWidth);
        Assert.Equal(IslandSurfaceKind.Collapsed, viewModel.State.Surface.Kind);
    }

    [Fact]
    public async Task HoverLeaveBeforeDelay_KeepsCollapsedSurfaceCompact()
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.Collapsed)),
            new RecordingCommandService(),
            CreateLocalization(),
            TimeSpan.FromMilliseconds(200));

        viewModel.BeginPointerHover();
        viewModel.EndPointerHover();
        await Task.Delay(50);

        Assert.False(viewModel.IsHoverExpanded);
        Assert.Equal(IslandSurfaceKind.Collapsed, viewModel.Surface.Kind);
        Assert.Equal(236, viewModel.PanelWidth);
    }

    [Fact]
    public async Task HoverIdleSurface_DoesNotExpandWithoutSessions()
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.Idle)),
            new RecordingCommandService(),
            CreateLocalization(),
            TimeSpan.FromMilliseconds(5));

        viewModel.BeginPointerHover();
        await Task.Delay(50);
        viewModel.EndPointerHover();

        Assert.False(viewModel.IsHoverExpanded);
        Assert.Equal(IslandSurfaceKind.Idle, viewModel.Surface.Kind);
        Assert.Equal(190, viewModel.PanelWidth);
    }

    [Fact]
    public void OverlayCommands_RouteToApplicationCommandService()
    {
        var commandService = new RecordingCommandService();
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.SessionList)),
            commandService,
            CreateLocalization());

        viewModel.TogglePanelCommand.Execute(null);
        viewModel.ToggleSoundCommand.Execute(null);
        viewModel.ShowSettingsCommand.Execute(null);
        viewModel.QuitCommand.Execute(null);

        Assert.Equal(["toggle-panel", "toggle-sound", "settings", "quit"], commandService.Calls);
    }

    [Theory]
    [InlineData(IslandSurfaceKind.ApprovalCard)]
    [InlineData(IslandSurfaceKind.QuestionCard)]
    [InlineData(IslandSurfaceKind.CompletionCard)]
    public async Task HoverDoesNotCollapseBusinessExpandedSurfaces(IslandSurfaceKind surfaceKind)
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(surfaceKind)),
            new RecordingCommandService(),
            CreateLocalization(),
            TimeSpan.FromMilliseconds(5));

        viewModel.BeginPointerHover();
        await Task.Delay(50);
        viewModel.EndPointerHover();

        Assert.False(viewModel.IsHoverExpanded);
        Assert.Equal(surfaceKind, viewModel.Surface.Kind);
        Assert.Equal(620, viewModel.PanelWidth);
    }

    private static OverlayViewModel CreateViewModel(IIslandStateService stateService)
    {
        return new OverlayViewModel(stateService, new RecordingCommandService(), CreateLocalization());
    }

    [Fact]
    public void IdleFallbackLabels_DefaultToChinese()
    {
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.Idle)),
            new RecordingCommandService(),
            CreateLocalization());

        Assert.Equal("空闲", viewModel.CompactTitle);
        Assert.Equal("0 个会话", viewModel.CompactDetail);
        Assert.Equal("跳过", viewModel.SkipQuestionText);
        Assert.Equal("确认", viewModel.ConfirmQuestionText);
    }

    [Fact]
    public void LanguageChange_RefreshesOverlayFallbackLabels()
    {
        var settingsService = new FixedSettingsService(new CopilotIslandSettings());
        var viewModel = new OverlayViewModel(
            new FixedIslandStateService(DesignTimeIslandState.Create(IslandSurfaceKind.Idle)),
            new RecordingCommandService(),
            new LocalizationService(settingsService));

        settingsService.Update(current => current with
        {
            General = current.General with { AppLanguage = "en" },
        });

        Assert.Equal("idle", viewModel.CompactTitle);
        Assert.Equal("0 sessions", viewModel.CompactDetail);
        Assert.Equal("Skip", viewModel.SkipQuestionText);
        Assert.Equal("Confirm", viewModel.ConfirmQuestionText);
    }

    private sealed class FixedIslandStateService(IslandViewState initialState) : IIslandStateService
    {
        private IslandViewState state = initialState;

        public event EventHandler<IslandViewState>? StateChanged;

        public IslandViewState GetCurrentState()
        {
            return state;
        }

        public IslandViewState Apply(IslandEvent islandEvent)
        {
            state = IslandStateReducer.Apply(state, islandEvent);
            StateChanged?.Invoke(this, state);
            return state;
        }
    }

    private sealed class RecordingCommandService : IApplicationCommandService
    {
        public List<string> Calls { get; } = [];

        public string? ApprovalSessionId { get; private set; }

        public ApprovalDecision? ApprovalDecision { get; private set; }

        public string? QuestionSessionId { get; private set; }

        public IReadOnlyList<string> QuestionSelectedOptions { get; private set; } = [];

        public string? QuestionFreeText { get; private set; }

        public bool QuestionSkipped { get; private set; }

        public void Execute(CopilotIsland.App.Settings.ShortcutAction action)
        {
            Calls.Add($"execute:{action}");
        }

        public void ResolveApproval(string sessionId, ApprovalDecision decision)
        {
            ApprovalSessionId = sessionId;
            ApprovalDecision = decision;
        }

        public void ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped)
        {
            QuestionSessionId = sessionId;
            QuestionSelectedOptions = selectedOptions;
            QuestionFreeText = freeText;
            QuestionSkipped = skipped;
        }

        public void TogglePanel()
        {
            Calls.Add("toggle-panel");
        }

        public void ToggleSound()
        {
            Calls.Add("toggle-sound");
        }

        public void ShowSettings()
        {
            Calls.Add("settings");
        }

        public void ReinstallHooks()
        {
            Calls.Add("reinstall-hooks");
        }

        public void ExportDiagnostics()
        {
            Calls.Add("export-diagnostics");
        }

        public void CheckForUpdates()
        {
            Calls.Add("check-updates");
        }

        public void Quit()
        {
            Calls.Add("quit");
        }
    }

    private static ILocalizationService CreateLocalization(string language = "zh-CN")
    {
        var settingsService = new FixedSettingsService(new CopilotIslandSettings
        {
            General = new GeneralSettings { AppLanguage = language },
        });
        return new LocalizationService(settingsService);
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
}
