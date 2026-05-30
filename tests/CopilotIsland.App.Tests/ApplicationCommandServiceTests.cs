using CopilotIsland.App.Services;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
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
        var service = new ApplicationCommandService(
            new FixedIslandStateService(DesignTimeIslandState.Create()),
            new RecordingPromptResponseService(),
            settings,
            hooks,
            diagnostics,
            updates,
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
    }
}
