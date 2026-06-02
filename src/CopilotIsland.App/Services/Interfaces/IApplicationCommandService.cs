using CopilotIsland.App.Settings;
using CopilotIsland.Core;

namespace CopilotIsland.App.Services.Interfaces;

public interface IApplicationCommandService
{
    void Execute(ShortcutAction action);

    void ResolveApproval(string sessionId, ApprovalDecision decision);

    void ResolveQuestion(string sessionId, IReadOnlyList<string> selectedOptions, string? freeText, bool skipped);

    void TogglePanel();

    void ToggleSound();

    void ShowSettings();

    void ReinstallHooks();

    void ExportDiagnostics();

    void CheckForUpdates();

    void Quit();
}
