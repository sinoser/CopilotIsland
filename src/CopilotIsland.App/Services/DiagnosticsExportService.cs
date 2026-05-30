using System.IO;
using System.IO.Compression;
using System.Text.Json;
using CopilotIsland.App.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class DiagnosticsExportService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    ILogger<DiagnosticsExportService> logger) : IDiagnosticsExportService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public string Export()
    {
        var outputDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CopilotIsland",
            "diagnostics");
        Directory.CreateDirectory(outputDirectory);

        var path = Path.Combine(outputDirectory, $"diagnostics-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.zip");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        WriteJson(archive, "metadata.json", new
        {
            exportedAt = DateTimeOffset.UtcNow,
            machine = Environment.MachineName,
            osVersion = Environment.OSVersion.VersionString,
            processArchitecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
        });
        WriteJson(archive, "settings.json", settingsService.Current);
        WriteJson(archive, "state.json", stateService.GetCurrentState());

        logger.LogInformation("Diagnostics exported to {DiagnosticsPath}.", path);
        return path;
    }

    private static void WriteJson(ZipArchive archive, string entryName, object value)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, value, SerializerOptions);
    }
}
