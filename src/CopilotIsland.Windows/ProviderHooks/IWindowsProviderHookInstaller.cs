namespace CopilotIsland.Windows.ProviderHooks;

public interface IWindowsProviderHookInstaller
{
    WindowsHookInstallReport Reinstall(WindowsHookInstallerOptions options);

    WindowsHookInstallReport VerifyAndRepair(WindowsHookInstallerOptions options);
}
