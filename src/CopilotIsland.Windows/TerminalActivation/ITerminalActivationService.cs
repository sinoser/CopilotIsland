namespace CopilotIsland.Windows.TerminalActivation;

public interface ITerminalActivationService
{
    TerminalActivationResult Activate(TerminalActivationTarget? target);
}
