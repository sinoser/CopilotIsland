namespace CopilotIsland.Windows.ProviderHooks;

public sealed record WindowsHookInstallResult(
    string ProviderName,
    string Source,
    string ConfigPath,
    WindowsHookInstallStatus Status,
    string Message);

public sealed record WindowsHookInstallReport(
    IReadOnlyList<WindowsHookInstallResult> Results)
{
    public int InstalledCount => Results.Count(result =>
        result.Status is WindowsHookInstallStatus.Installed or WindowsHookInstallStatus.Repaired);

    public int FailedCount => Results.Count(result => result.Status == WindowsHookInstallStatus.Failed);
}
