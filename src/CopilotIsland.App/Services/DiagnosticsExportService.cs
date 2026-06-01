using System.IO;
using System.IO.Compression;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using CopilotIsland.Windows.ProviderHooks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class DiagnosticsExportService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    ILogger<DiagnosticsExportService> logger,
    IServiceProvider? serviceProvider = null) : IDiagnosticsExportService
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
            osArchitecture = RuntimeInformation.OSArchitecture.ToString(),
            frameworkDescription = RuntimeInformation.FrameworkDescription,
        });
        WriteJson(archive, "settings.json", settingsService.Current);
        WriteJson(archive, "state.json", stateService.GetCurrentState());
        WriteJson(archive, "ipc-status.json", CreateIpcStatus());
        WriteJson(archive, "provider-configs.json", CreateProviderConfigSnapshot(settingsService.Current));
        WriteJson(archive, "hook-report.json", ReadLastHookReport());
        WriteJson(archive, "logs.json", CreateLogSnapshot());
        var remoteMonitoringService = GetOptionalService<IRemoteMonitoringService>();
        var buddyDeviceService = GetOptionalService<IBuddyDeviceService>();
        var sessionDiscoveryService = GetOptionalService<ISessionDiscoveryService>();
        var sessionPersistenceService = GetOptionalService<ISessionPersistenceService>();
        var updateCheckService = GetOptionalService<IUpdateCheckService>();

        var remoteConnections = remoteMonitoringService?.GetConnections() ?? Array.Empty<RemoteConnectionSnapshot>();
        var remoteHookInstalls = remoteMonitoringService?.GetInstallReports() ?? Array.Empty<RemoteHookInstallSnapshot>();
        var buddyRecentFrames = buddyDeviceService?.GetRecentFrames()
            .Select(frame => new
            {
                frame.Timestamp,
                frame.Kind,
                payloadHex = Convert.ToHexString(frame.Payload),
            })
            .Cast<object>()
            .ToArray() ?? Array.Empty<object>();
        WriteJson(archive, "remote-monitoring.json", remoteConnections);
        WriteJson(archive, "remote-hook-installs.json", remoteHookInstalls);
        WriteJson(archive, "session-discovery.json", sessionDiscoveryService?.GetSnapshots() ?? Array.Empty<SessionDiscoverySnapshot>());
        WriteJson(archive, "session-persistence.json", sessionPersistenceService?.GetSnapshot() ?? new SessionPersistenceSnapshot("", false, null, 0, null));
        WriteJson(archive, "update-check.json", updateCheckService?.GetSnapshot() ?? new UpdateCheckSnapshot(
            "unavailable",
            "Update check service is unavailable.",
            "unknown",
            null,
            null,
            false,
            null,
            "",
            "",
            false));
        WriteJson(archive, "buddy.json", new
        {
            snapshot = buddyDeviceService?.GetSnapshot(),
            recentFrames = buddyRecentFrames,
        });

        logger.LogInformation("Diagnostics exported to {DiagnosticsPath}.", path);
        return path;
    }

    private TService? GetOptionalService<TService>()
        where TService : class
    {
        return serviceProvider?.GetService<TService>();
    }

    private static void WriteJson(ZipArchive archive, string entryName, object value)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, value, SerializerOptions);
    }

    private static object CreateIpcStatus()
    {
        var canConnect = false;
        try
        {
            using var pipe = new NamedPipeClientStream(
                ".",
                IslandBridgeDefaults.PipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous);
            pipe.Connect(100);
            canConnect = true;
        }
        catch (TimeoutException)
        {
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return new
        {
            pipeName = IslandBridgeDefaults.PipeName,
            listenerReachable = canConnect,
        };
    }

    private static IReadOnlyList<object> CreateProviderConfigSnapshot(CopilotIslandSettings settings)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var codexHome = ResolveCodexHome(home);
        var options = new WindowsHookInstallerOptions(
            home,
            codexHome,
            Path.Combine(AppContext.BaseDirectory, "CopilotIsland.Bridge.exe"));

        var customProviders = settings.Hooks.CustomClis
            .Select(cli => WindowsProviderHookRegistry.CreateCustomProvider(
                cli.Name,
                cli.Source,
                cli.ConfigPath,
                cli.Format,
                cli.ConfigKey))
            .OfType<WindowsProviderHookDefinition>();

        return WindowsProviderHookRegistry.BuiltInProviders
            .Concat(customProviders)
            .Select(provider =>
            {
                var root = provider.UsesCodexHome ? options.CodexHomeDirectory : options.HomeDirectory;
                var path = Path.GetFullPath(Path.Combine(root, provider.RelativeConfigPath));
                if (provider.Format == WindowsHookFormat.OpenCodePlugin)
                {
                    var opencodeDirectory = Path.GetDirectoryName(path)!;
                    var jsoncPath = Path.Combine(opencodeDirectory, "opencode.jsonc");
                    path = File.Exists(jsoncPath)
                        ? jsoncPath
                        : Path.Combine(opencodeDirectory, "opencode.json");
                }

                var exists = provider.Format == WindowsHookFormat.ClineFiles
                    ? Directory.Exists(path)
                    : File.Exists(path);
                var info = exists && provider.Format != WindowsHookFormat.ClineFiles
                    ? new FileInfo(path)
                    : null;
                return new
                {
                    provider = provider.Name,
                    provider.Source,
                    provider.Format,
                    path,
                    exists,
                    sizeBytes = info?.Length,
                    lastWriteUtc = info?.LastWriteTimeUtc,
                };
            })
            .Cast<object>()
            .ToArray();
    }

    private static object ReadLastHookReport()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CopilotIsland",
            "last-hook-reinstall.txt");
        if (!File.Exists(path))
        {
            return new
            {
                path,
                exists = false,
            };
        }

        var info = new FileInfo(path);
        return new
        {
            path,
            exists = true,
            info.Length,
            info.LastWriteTimeUtc,
            preview = File.ReadLines(path).Take(20).ToArray(),
        };
    }

    private static object CreateLogSnapshot()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CopilotIsland");
        var files = Directory.Exists(root)
            ? Directory.EnumerateFiles(root, "*.log", SearchOption.AllDirectories)
                .Select(path => new FileInfo(path))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .Take(20)
                .Select(file => new
                {
                    path = file.FullName,
                    file.Length,
                    file.LastWriteTimeUtc,
                })
                .ToArray()
            : [];

        return new
        {
            root,
            files,
        };
    }

    private static string ResolveCodexHome(string home)
    {
        var raw = Environment.GetEnvironmentVariable("CODEX_HOME");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Path.Combine(home, ".codex");
        }

        if (raw == "~")
        {
            return home;
        }

        if (raw.StartsWith("~/", StringComparison.Ordinal) ||
            raw.StartsWith(@"~\", StringComparison.Ordinal))
        {
            return Path.Combine(home, raw[2..]);
        }

        return raw;
    }
}
