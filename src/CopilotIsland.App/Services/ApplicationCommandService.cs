using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace CopilotIsland.App.Services;

public sealed class ApplicationCommandService(
    IIslandStateService stateService,
    IPromptResponseService promptResponseService,
    ISettingsWindowService settingsWindowService,
    IHookManagementService hookManagementService,
    IDiagnosticsExportService diagnosticsExportService,
    IUpdateCheckService updateCheckService,
    ILogger<ApplicationCommandService> logger) : IApplicationCommandService
{
    public void Execute(ShortcutAction action)
    {
        switch (action)
        {
            case ShortcutAction.TogglePanel:
                TogglePanel();
                break;
            case ShortcutAction.Approve:
                ResolveCurrentApproval(ApprovalDecision.Allow);
                break;
            case ShortcutAction.ApproveAlways:
                ResolveCurrentApproval(ApprovalDecision.AlwaysAllow);
                break;
            case ShortcutAction.Deny:
                ResolveCurrentApproval(ApprovalDecision.Deny);
                break;
            case ShortcutAction.SkipQuestion:
                ResolveCurrentQuestion(skipped: true);
                break;
            case ShortcutAction.JumpToTerminal:
                logger.LogInformation("Jump-to-terminal shortcut invoked; terminal activation is not implemented yet.");
                break;
            default:
                logger.LogWarning("Ignored unknown shortcut action {ShortcutAction}.", action);
                break;
        }
    }

    public void ResolveApproval(string sessionId, ApprovalDecision decision)
    {
        promptResponseService.ResolveApproval(sessionId, decision);
    }

    public void ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped)
    {
        promptResponseService.ResolveQuestion(sessionId, selectedOptions, freeText, skipped);
    }

    public void TogglePanel()
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            TogglePanelOnDispatcher();
            return;
        }

        dispatcher.BeginInvoke(TogglePanelOnDispatcher);
    }

    public void ShowSettings()
    {
        settingsWindowService.Show();
    }

    public void ReinstallHooks()
    {
        var reportPath = hookManagementService.Reinstall();
        logger.LogInformation("Reinstall-hooks command completed with report {ReportPath}.", reportPath);
    }

    public void ExportDiagnostics()
    {
        var archivePath = diagnosticsExportService.Export();
        logger.LogInformation("Export-diagnostics command completed with archive {ArchivePath}.", archivePath);
    }

    public void CheckForUpdates()
    {
        var result = updateCheckService.Check();
        logger.LogInformation("Check-updates command completed: {Result}", result);
    }

    public void Quit()
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            WpfApplication.Current?.Shutdown();
            return;
        }

        dispatcher.BeginInvoke(() => WpfApplication.Current?.Shutdown());
    }

    private void ResolveCurrentApproval(ApprovalDecision decision)
    {
        var approval = stateService.GetCurrentState().PendingApproval;
        if (approval is null)
        {
            logger.LogInformation("Approval shortcut invoked without a pending approval request.");
            return;
        }

        ResolveApproval(approval.SessionId, decision);
    }

    private void ResolveCurrentQuestion(bool skipped)
    {
        var question = stateService.GetCurrentState().PendingQuestion;
        if (question is null)
        {
            logger.LogInformation("Question shortcut invoked without a pending question request.");
            return;
        }

        var selectedOptions = skipped || question.Options.Count == 0
            ? []
            : new[] { question.Options[0].Label };
        ResolveQuestion(question.SessionId, selectedOptions, freeText: null, skipped);
    }

    private static void TogglePanelOnDispatcher()
    {
        var window = WpfApplication.Current?.MainWindow;
        if (window is null)
        {
            return;
        }

        if (window.IsVisible)
        {
            window.Hide();
            return;
        }

        window.Show();
        window.Activate();
    }
}
