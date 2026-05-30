using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class UpdateCheckService(ILogger<UpdateCheckService> logger) : IUpdateCheckService
{
    public string Check()
    {
        var version = typeof(UpdateCheckService).Assembly.GetName().Version?.ToString() ?? "unknown";
        var message = $"CopilotIsland Windows update check is not wired to a distribution feed yet. Current version: {version}.";
        logger.LogInformation("{UpdateMessage}", message);
        return message;
    }
}
