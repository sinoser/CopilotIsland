using System.IO;
using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class HookManagementService(ILogger<HookManagementService> logger) : IHookManagementService
{
    public string Reinstall()
    {
        var outputDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CopilotIsland");
        Directory.CreateDirectory(outputDirectory);

        var reportPath = Path.Combine(outputDirectory, "last-hook-reinstall.txt");
        var message = "Provider hook installer is not fully ported yet; no provider files were modified.";
        File.WriteAllText(reportPath, message);
        logger.LogInformation("Hook reinstall report written to {ReportPath}.", reportPath);
        return reportPath;
    }
}
