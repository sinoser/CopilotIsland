using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.Core;

namespace CopilotIsland.App.ViewModels;

public sealed partial class OverlayViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Surface))]
    [NotifyPropertyChangedFor(nameof(TotalSessionCount))]
    [NotifyPropertyChangedFor(nameof(ActiveSessionCount))]
    [NotifyPropertyChangedFor(nameof(ActiveSession))]
    [NotifyPropertyChangedFor(nameof(SurfaceSession))]
    [NotifyPropertyChangedFor(nameof(CompletedSession))]
    [NotifyPropertyChangedFor(nameof(Sessions))]
    [NotifyPropertyChangedFor(nameof(PendingApproval))]
    [NotifyPropertyChangedFor(nameof(ApprovalActions))]
    [NotifyPropertyChangedFor(nameof(PendingQuestion))]
    [NotifyPropertyChangedFor(nameof(QuestionOptions))]
    [NotifyPropertyChangedFor(nameof(QuestionFreeText))]
    [NotifyPropertyChangedFor(nameof(IsQuestionFreeTextVisible))]
    [NotifyPropertyChangedFor(nameof(CompactSource))]
    [NotifyPropertyChangedFor(nameof(CompactTitle))]
    [NotifyPropertyChangedFor(nameof(CompactDetail))]
    [NotifyPropertyChangedFor(nameof(PanelWidth))]
    private IslandViewState state;

    private static readonly TimeSpan DefaultHoverExpandDelay = TimeSpan.FromMilliseconds(300);

    private readonly IApplicationCommandService commandService;
    private readonly ILocalizationService localizationService;
    private readonly TimeSpan hoverExpandDelay;
    private readonly SynchronizationContext? viewContext;
    private CancellationTokenSource? hoverExpandCancellation;
    private IslandSurface? presentationSurfaceOverride;
    private string? questionSessionId;
    private IReadOnlyList<QuestionOptionViewModel> questionOptions = [];

    [ObservableProperty]
    private string questionFreeText = string.Empty;

    public OverlayViewModel(
        IIslandStateService stateService,
        IApplicationCommandService commandService,
        ILocalizationService localizationService,
        TimeSpan? hoverExpandDelay = null)
    {
        this.commandService = commandService;
        this.localizationService = localizationService;
        this.hoverExpandDelay = hoverExpandDelay ?? DefaultHoverExpandDelay;
        viewContext = SynchronizationContext.Current;
        state = stateService.GetCurrentState();
        SyncQuestionState(state.PendingQuestion);
        stateService.StateChanged += OnStateChanged;
        localizationService.LanguageChanged += OnLanguageChanged;
    }

    public IslandSurface Surface => presentationSurfaceOverride ?? State.Surface;

    public int TotalSessionCount => State.Sessions.Count;

    public int ActiveSessionCount => State.Sessions.Values.Count(session => session.Status != AgentStatus.Idle);

    public SessionSnapshot? ActiveSession => State.ActiveSessionId is null
        ? null
        : State.Sessions.GetValueOrDefault(State.ActiveSessionId);

    public SessionSnapshot? SurfaceSession => Surface.SessionId is null
        ? ActiveSession
        : State.Sessions.GetValueOrDefault(Surface.SessionId);

    public SessionSnapshot? CompletedSession => State.CompletedSessionId is null
        ? null
        : State.Sessions.GetValueOrDefault(State.CompletedSessionId);

    public IReadOnlyList<SessionSnapshot> Sessions => [.. State.Sessions.Values];

    public ApprovalRequestSnapshot? PendingApproval => State.PendingApproval;

    public QuestionRequestSnapshot? PendingQuestion => State.PendingQuestion;

    public IReadOnlyList<QuestionOptionViewModel> QuestionOptions => questionOptions;

    public bool IsQuestionFreeTextVisible => PendingQuestion?.AllowsFreeText == true;

    public string CompactSource => ActiveSession?.Source
        ?? PendingApprovalSession?.Source
        ?? PendingQuestionSession?.Source
        ?? "claude";

    public string CompactTitle => Surface.Kind switch
    {
        IslandSurfaceKind.Collapsed => ActiveSession?.StatusLabel ?? Localized(AppText.OverlayIdle),
        IslandSurfaceKind.Idle => Localized(AppText.OverlayIdle),
        IslandSurfaceKind.ApprovalCard => PendingApproval?.Tool ?? Localized(AppText.OverlayApproval),
        IslandSurfaceKind.QuestionCard => Localized(AppText.OverlayQuestion),
        IslandSurfaceKind.CompletionCard => Localized(AppText.OverlayComplete),
        _ => ActiveSession?.CurrentTool ?? ActiveSession?.StatusLabel ?? Localized(AppText.OverlayThinking),
    };

    public string CompactDetail => Surface.Kind switch
    {
        IslandSurfaceKind.Collapsed => ActiveSession?.DisplayName ?? "CopilotIsland",
        IslandSurfaceKind.Idle => Localized(AppText.OverlayZeroSessions),
        IslandSurfaceKind.ApprovalCard => PendingApproval?.Summary ?? Localized(AppText.OverlayPermissionRequest),
        IslandSurfaceKind.QuestionCard => PendingQuestion?.Question ?? Localized(AppText.OverlayWaitingForAnswer),
        IslandSurfaceKind.CompletionCard => CompletedSession?.DisplayName ?? Localized(AppText.OverlayTaskComplete),
        _ => ActiveSession?.ActivityLabel ?? Localized(AppText.OverlayFixture),
    };

    public double PanelWidth => Surface.Kind switch
    {
        IslandSurfaceKind.Collapsed => 236,
        IslandSurfaceKind.Idle => 190,
        _ => 620,
    };

    public bool IsHoverExpanded => presentationSurfaceOverride is not null;

    public string SkipQuestionText => Localized(AppText.OverlaySkip);

    public string ConfirmQuestionText => Localized(AppText.OverlayConfirm);

    public string TaskCompleteTitle => Localized(AppText.OverlayTaskCompleteTitle);

    public string SoundTooltip => Localized(AppText.OverlaySoundTooltip);

    public string SettingsTooltip => Localized(AppText.OverlaySettingsTooltip);

    public string QuitTooltip => Localized(AppText.OverlayQuitTooltip);

    public IReadOnlyList<ApprovalActionViewModel> ApprovalActions =>
        PendingApproval is null
            ? []
            : [.. PendingApproval.Actions.Select(action => new ApprovalActionViewModel(action, LocalizeApprovalAction(action)))];

    private SessionSnapshot? PendingApprovalSession => PendingApproval is null
        ? null
        : State.Sessions.GetValueOrDefault(PendingApproval.SessionId);

    private SessionSnapshot? PendingQuestionSession => PendingQuestion is null
        ? null
        : State.Sessions.GetValueOrDefault(PendingQuestion.SessionId);

    private void OnStateChanged(object? sender, IslandViewState nextState)
    {
        presentationSurfaceOverride = null;
        CancelHoverExpand();
        RunOnViewContext(() => State = nextState);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        RunOnViewContext(NotifyLocalizedTextChanged);
    }

    partial void OnStateChanged(IslandViewState value)
    {
        SyncQuestionState(value.PendingQuestion);
    }

    public void BeginPointerHover()
    {
        if (!CanHoverExpand)
        {
            return;
        }

        CancelHoverExpand();
        hoverExpandCancellation = new CancellationTokenSource();
        _ = ExpandAfterHoverDelayAsync(hoverExpandCancellation.Token);
    }

    public void EndPointerHover()
    {
        CancelHoverExpand();
        if (presentationSurfaceOverride is null)
        {
            return;
        }

        presentationSurfaceOverride = null;
        NotifyPresentationSurfaceChanged();
    }

    private bool CanHoverExpand => State.Surface.Kind is IslandSurfaceKind.Collapsed && Sessions.Count > 0;

    private async Task ExpandAfterHoverDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(hoverExpandDelay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        RunOnViewContext(ApplyHoverExpansion);
    }

    private void RunOnViewContext(Action action)
    {
        if (viewContext is null || ReferenceEquals(SynchronizationContext.Current, viewContext))
        {
            action();
            return;
        }

        viewContext.Send(_ => action(), null);
    }

    private void ApplyHoverExpansion()
    {
        if (!CanHoverExpand)
        {
            return;
        }

        presentationSurfaceOverride = IslandSurface.SessionList;
        NotifyPresentationSurfaceChanged();
    }

    private void CancelHoverExpand()
    {
        hoverExpandCancellation?.Cancel();
        hoverExpandCancellation?.Dispose();
        hoverExpandCancellation = null;
    }

    private void NotifyPresentationSurfaceChanged()
    {
        OnPropertyChanged(nameof(Surface));
        OnPropertyChanged(nameof(SurfaceSession));
        OnPropertyChanged(nameof(CompactSource));
        OnPropertyChanged(nameof(CompactTitle));
        OnPropertyChanged(nameof(CompactDetail));
        OnPropertyChanged(nameof(PanelWidth));
        OnPropertyChanged(nameof(IsHoverExpanded));
    }

    private void NotifyLocalizedTextChanged()
    {
        OnPropertyChanged(nameof(CompactTitle));
        OnPropertyChanged(nameof(CompactDetail));
        OnPropertyChanged(nameof(SkipQuestionText));
        OnPropertyChanged(nameof(ConfirmQuestionText));
        OnPropertyChanged(nameof(TaskCompleteTitle));
        OnPropertyChanged(nameof(SoundTooltip));
        OnPropertyChanged(nameof(SettingsTooltip));
        OnPropertyChanged(nameof(QuitTooltip));
        OnPropertyChanged(nameof(ApprovalActions));
    }

    private void SyncQuestionState(QuestionRequestSnapshot? pendingQuestion)
    {
        if (pendingQuestion?.SessionId == questionSessionId)
        {
            return;
        }

        questionSessionId = pendingQuestion?.SessionId;
        questionOptions = pendingQuestion is null
            ? []
            : [.. pendingQuestion.Options.Select(option => new QuestionOptionViewModel(option))];
        QuestionFreeText = string.Empty;
        OnPropertyChanged(nameof(QuestionOptions));
        OnPropertyChanged(nameof(IsQuestionFreeTextVisible));
    }

    [RelayCommand]
    private void ToggleSound()
    {
        commandService.ToggleSound();
    }

    [RelayCommand]
    private void TogglePanel()
    {
        commandService.TogglePanel();
    }

    [RelayCommand]
    private void ShowSettings()
    {
        commandService.ShowSettings();
    }

    [RelayCommand]
    private void Quit()
    {
        commandService.Quit();
    }

    [RelayCommand]
    private void ResolveApproval(string action)
    {
        if (PendingApproval is null)
        {
            return;
        }

        var decision = action.Trim().ToLowerInvariant() switch
        {
            "allow" => ApprovalDecision.Allow,
            "always" or "alwaysallow" or "always allow" => ApprovalDecision.AlwaysAllow,
            "deny" => ApprovalDecision.Deny,
            _ => ApprovalDecision.Deny,
        };

        commandService.ResolveApproval(PendingApproval.SessionId, decision);
    }

    private string Localized(AppText text)
    {
        return localizationService.Text(text);
    }

    private string LocalizeApprovalAction(string action)
    {
        return action.Trim().ToLowerInvariant() switch
        {
            "allow" => Localized(AppText.ApprovalAllow),
            "always" or "alwaysallow" or "always allow" => Localized(AppText.ApprovalAlways),
            "deny" => Localized(AppText.ApprovalDeny),
            _ => action,
        };
    }

    [RelayCommand]
    private void ConfirmQuestion()
    {
        if (PendingQuestion is null)
        {
            return;
        }

        var selectedOptions = questionOptions
            .Where(option => option.IsSelected)
            .Select(option => option.Label)
            .ToArray();
        commandService.ResolveQuestion(
            PendingQuestion.SessionId,
            selectedOptions,
            string.IsNullOrWhiteSpace(QuestionFreeText) ? null : QuestionFreeText.Trim(),
            skipped: false);
    }

    [RelayCommand]
    private void SkipQuestion()
    {
        if (PendingQuestion is null)
        {
            return;
        }

        commandService.ResolveQuestion(PendingQuestion.SessionId, [], freeText: null, skipped: true);
    }

    [RelayCommand]
    private void ToggleQuestionOption(QuestionOptionViewModel? option)
    {
        if (PendingQuestion is null || option is null)
        {
            return;
        }

        if (!PendingQuestion.AllowsMultiple)
        {
            foreach (var existing in questionOptions)
            {
                if (!ReferenceEquals(existing, option))
                {
                    existing.IsSelected = false;
                }
            }
        }

        option.IsSelected = !option.IsSelected;
    }
}

public sealed record ApprovalActionViewModel(string Action, string Label);
