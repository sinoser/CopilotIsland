using System.IO;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Windows.ProviderHooks;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class HookManagementService(
    ISettingsService settingsService,
    IWindowsProviderHookInstaller hookInstaller,
    ILogger<HookManagementService> logger) : IHookManagementService
{
    public string Reinstall()
    {
        var settings = settingsService.Current;
        var customProviders = CreateCustomProviders(settings.Hooks.CustomClis);
        var enabledSources = new HashSet<string>(
            settings.Hooks.EnabledSources,
            StringComparer.OrdinalIgnoreCase);
        foreach (var customProvider in customProviders)
        {
            enabledSources.Add(customProvider.Source);
        }

        var outputDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CopilotIsland");
        Directory.CreateDirectory(outputDirectory);

        var reportPath = Path.Combine(outputDirectory, "last-hook-reinstall.txt");
        var bridgeCommand = Path.Combine(AppContext.BaseDirectory, "CopilotIsland.Bridge.exe");
        var options = WindowsHookInstallerOptions.CreateDefault(bridgeCommand) with
        {
            EnabledSources = enabledSources,
            CustomProviders = customProviders,
        };
        var report = hookInstaller.VerifyAndRepair(options);
        var message = FormatReport(report);
        File.WriteAllText(reportPath, message);
        logger.LogInformation(
            "Hook reinstall report written to {ReportPath}; installed/repaired {InstalledCount}, failed {FailedCount}.",
            reportPath,
            report.InstalledCount,
            report.FailedCount);
        return reportPath;
    }

    private static IReadOnlyList<WindowsProviderHookDefinition> CreateCustomProviders(
        IEnumerable<CustomCliDefinition> customClis)
    {
        return customClis
            .Where(cli => cli.Enabled)
            .Select(cli => WindowsProviderHookRegistry.CreateCustomProvider(
                cli.Name,
                cli.Source,
                cli.ConfigPath,
                cli.Format,
                cli.ConfigKey))
            .OfType<WindowsProviderHookDefinition>()
            .ToArray();
    }

    private static string FormatReport(WindowsHookInstallReport report)
    {
        using var writer = new StringWriter();
        writer.WriteLine($"CopilotIsland hook verify/repair report - {DateTimeOffset.UtcNow:O}");
        writer.WriteLine($"InstalledOrRepaired={report.InstalledCount}");
        writer.WriteLine($"Failed={report.FailedCount}");
        writer.WriteLine();
        foreach (var result in report.Results)
        {
            writer.WriteLine($"[{result.Status}] {result.ProviderName} ({result.Source})");
            writer.WriteLine($"  Config: {result.ConfigPath}");
            writer.WriteLine($"  {result.Message}");
        }

        return writer.ToString();
    }
}
