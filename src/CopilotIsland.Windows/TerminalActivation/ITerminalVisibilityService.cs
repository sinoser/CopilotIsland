namespace CopilotIsland.Windows.TerminalActivation;

public interface ITerminalVisibilityService
{
    bool IsSessionVisible(TerminalActivationTarget target);
}
