using System.IO;
using System.Text.Json;
using CopilotIsland.App.Options;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CopilotIsland.App.Services;

public sealed class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private readonly object gate = new();
    private readonly string filePath;
    private readonly ILogger<SettingsService> logger;
    private CopilotIslandSettings current;

    public SettingsService(
        IOptions<SettingsStoreOptions> options,
        ILogger<SettingsService> logger)
    {
        this.logger = logger;
        filePath = ResolveFilePath(options.Value.FilePath);
        current = Load();
    }

    public event EventHandler<CopilotIslandSettings>? SettingsChanged;

    public CopilotIslandSettings Current
    {
        get
        {
            lock (gate)
            {
                return current;
            }
        }
    }

    public CopilotIslandSettings Update(Func<CopilotIslandSettings, CopilotIslandSettings> update)
    {
        ArgumentNullException.ThrowIfNull(update);

        CopilotIslandSettings next;
        lock (gate)
        {
            next = update(current);
            current = next;
            Save(next);
        }

        SettingsChanged?.Invoke(this, next);
        return next;
    }

    private CopilotIslandSettings Load()
    {
        if (!File.Exists(filePath))
        {
            return new CopilotIslandSettings();
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            return JsonSerializer.Deserialize<CopilotIslandSettings>(stream, SerializerOptions)
                ?? new CopilotIslandSettings();
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Settings file {SettingsFilePath} is invalid; using defaults.", filePath);
            return new CopilotIslandSettings();
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Settings file {SettingsFilePath} could not be read; using defaults.", filePath);
            return new CopilotIslandSettings();
        }
    }

    private void Save(CopilotIslandSettings settings)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{filePath}.tmp";
        using (var stream = File.Create(tempPath))
        {
            JsonSerializer.Serialize(stream, settings, SerializerOptions);
        }

        File.Move(tempPath, filePath, overwrite: true);
    }

    private static string ResolveFilePath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.GetFullPath(configuredPath);
        }

        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(root, "CopilotIsland", "settings.json");
    }
}
