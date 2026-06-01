using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using CopilotIsland.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CopilotIsland.App.Services;

public sealed class RemoteMonitoringService(
    ISettingsService settingsService,
    IIslandStateService stateService,
    ILogger<RemoteMonitoringService> logger) : IRemoteMonitoringService, IHostedService, IDisposable
{
    private const int RemoteHookPort = RemoteHookInstallerPlanner.DefaultRemoteHookPort;

    private readonly object gate = new();
    private readonly Dictionary<string, RemoteConnectionHandle> connections = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RemoteHookInstallSnapshot> installReports = new(StringComparer.Ordinal);
    private bool running;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        running = true;
        settingsService.SettingsChanged += OnSettingsChanged;
        Reconcile(settingsService.Current.Remote);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        running = false;
        settingsService.SettingsChanged -= OnSettingsChanged;
        List<RemoteConnectionHandle> handles;
        lock (gate)
        {
            handles = [.. connections.Values];
            connections.Clear();
        }

        foreach (var handle in handles)
        {
            StopHandle(handle, clearSessions: false);
        }

        return Task.CompletedTask;
    }

    public IReadOnlyList<RemoteConnectionSnapshot> GetConnections()
    {
        lock (gate)
        {
            return connections.Values
                .OrderBy(handle => handle.Settings.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(handle => handle.Settings.Host, StringComparer.OrdinalIgnoreCase)
                .Select(handle => handle.ToSnapshot())
                .ToArray();
        }
    }

    public IReadOnlyList<RemoteHookInstallSnapshot> GetInstallReports()
    {
        lock (gate)
        {
            return installReports.Values
                .OrderBy(report => report.HostId, StringComparer.Ordinal)
                .ToArray();
        }
    }

    public void ReconnectAll()
    {
        Reconcile(settingsService.Current.Remote, forceRestart: true);
    }

    public void Disconnect(string hostId)
    {
        RemoteConnectionHandle? handle;
        lock (gate)
        {
            if (!connections.TryGetValue(hostId, out handle))
            {
                return;
            }

            connections.Remove(hostId);
        }

        StopHandle(handle, clearSessions: true);
    }

    public void InstallHooks(string hostId)
    {
        var host = settingsService.Current.Remote.Hosts.FirstOrDefault(candidate => candidate.Id == hostId);
        if (host is null)
        {
            UpdateInstallStatus(hostId, "missing", "Remote host is not configured.");
            return;
        }

        _ = InstallHooksAsync(host);
    }

    public void Dispose()
    {
        foreach (var handle in GetHandlesSnapshot())
        {
            StopHandle(handle, clearSessions: false);
        }
    }

    private void OnSettingsChanged(object? sender, CopilotIslandSettings settings)
    {
        Reconcile(settings.Remote);
    }

    private void Reconcile(RemoteSettings settings, bool forceRestart = false)
    {
        var desired = settings.AutoConnectEnabled
            ? settings.Hosts
                .Where(host => host.AutoConnect)
                .Where(host => !string.IsNullOrWhiteSpace(host.Id))
                .ToDictionary(host => host.Id, StringComparer.Ordinal)
            : new Dictionary<string, RemoteHostSettings>(StringComparer.Ordinal);

        foreach (var handle in GetHandlesSnapshot())
        {
            if (forceRestart || !desired.TryGetValue(handle.Settings.Id, out var updated))
            {
                Disconnect(handle.Settings.Id);
                continue;
            }

            handle.Settings = updated;
        }

        foreach (var host in desired.Values)
        {
            EnsureStarted(host, forceRestart);
        }
    }

    private void EnsureStarted(RemoteHostSettings settings, bool forceRestart)
    {
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.User))
        {
            UpsertInvalid(settings, "Remote host and user are required before starting an SSH forward.");
            return;
        }

        RemoteConnectionHandle? handle;
        RemoteConnectionHandle? handleToStop = null;
        lock (gate)
        {
            if (!connections.TryGetValue(settings.Id, out handle))
            {
                handle = new RemoteConnectionHandle(settings);
                connections[settings.Id] = handle;
            }
            else if (!forceRestart && handle.Process is { HasExited: false })
            {
                return;
            }
            else
            {
                handleToStop = handle;
                connections.Remove(settings.Id);
                handle = new RemoteConnectionHandle(settings);
                connections[settings.Id] = handle;
            }
        }

        if (handleToStop is not null)
        {
            StopHandle(handleToStop, clearSessions: true);
        }

        StartHandle(handle!);
    }

    private void UpsertInvalid(RemoteHostSettings settings, string message)
    {
        lock (gate)
        {
            if (!connections.TryGetValue(settings.Id, out var handle))
            {
                handle = new RemoteConnectionHandle(settings);
                connections[settings.Id] = handle;
            }

            handle.Status = RemoteConnectionStatus.Invalid;
            handle.LastMessage = message;
            handle.LastExitCode = null;
            handle.StartedAt = null;
        }

        logger.LogWarning("Remote host {RemoteHostId} is invalid: {Message}", settings.Id, message);
    }

    private void StartHandle(RemoteConnectionHandle handle)
    {
        var snapshot = ToSnapshot(handle.Settings);
        var localPort = RemoteHookRelayService.ListenPort;
        RemoteForwardPlan plan;
        try
        {
            plan = RemoteForwardPlanner.CreateOpenSshReverseForwardPlan(snapshot, localPort, RemoteHookPort);
        }
        catch (ArgumentException ex)
        {
            handle.Status = RemoteConnectionStatus.Invalid;
            handle.LastMessage = ex.Message;
            logger.LogWarning(ex, "Remote host {RemoteHostId} cannot be planned.", handle.Settings.Id);
            return;
        }

        var startInfo = new ProcessStartInfo(plan.Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in plan.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        foreach (var pair in plan.Environment)
        {
            startInfo.Environment[pair.Key] = pair.Value;
        }

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };
        process.OutputDataReceived += (_, args) => RecordProcessOutput(handle.Settings.Id, args.Data);
        process.ErrorDataReceived += (_, args) => RecordProcessOutput(handle.Settings.Id, args.Data);
        process.Exited += (_, _) => OnProcessExited(handle.Settings.Id, process);

        try
        {
            if (!process.Start())
            {
                handle.Status = RemoteConnectionStatus.Failed;
                handle.LastMessage = "Failed to start ssh process.";
                process.Dispose();
                ScheduleReconnect(handle.Settings.Id);
                return;
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            lock (gate)
            {
                handle.Plan = plan;
                handle.LocalPort = localPort;
                handle.RemotePort = RemoteHookPort;
                handle.Process = process;
                handle.Status = RemoteConnectionStatus.Running;
                handle.StartedAt = DateTimeOffset.UtcNow;
                handle.LastExitCode = null;
                handle.LastMessage = "SSH forward started.";
            }

            logger.LogInformation(
                "Started remote SSH reverse forward for {RemoteHostId}: {CommandLine}",
                handle.Settings.Id,
                plan.ToCommandLine());
            _ = InstallHooksAsync(handle.Settings);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or FileNotFoundException)
        {
            process.Dispose();
            lock (gate)
            {
                handle.Status = RemoteConnectionStatus.Failed;
                handle.LastMessage = ex.Message;
            }

            logger.LogWarning(ex, "Failed to start remote SSH forward for {RemoteHostId}.", handle.Settings.Id);
            ScheduleReconnect(handle.Settings.Id);
        }
    }

    private async Task InstallHooksAsync(RemoteHostSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.User))
        {
            UpdateInstallStatus(settings.Id, "invalid", "Remote host and user are required before hook installation.");
            return;
        }

        UpdateInstallStatus(settings.Id, "installing", "Uploading remote hook scripts.");
        var snapshot = ToSnapshot(settings);
        var plan = RemoteHookInstallerPlanner.CreateInstallPlan(snapshot, RemoteHookPort);

        var uploadHook = await RunRemoteCommandAsync(
            settings,
            CreateRemoteWriteCommand(
                "~/.copilotisland/copilotisland-remote-hook.py",
                plan.HookScript,
                executable: true),
            TimeSpan.FromSeconds(25));
        if (!uploadHook.Ok)
        {
            UpdateInstallStatus(settings.Id, "failed", $"Hook upload failed: {uploadHook.ErrorSummary}");
            return;
        }

        var uploadOpenCode = await RunRemoteCommandAsync(
            settings,
            CreateRemoteWriteCommand(
                "~/.copilotisland/copilotisland-opencode-remote.js",
                plan.OpenCodePluginScript,
                executable: false),
            TimeSpan.FromSeconds(25));
        if (!uploadOpenCode.Ok)
        {
            UpdateInstallStatus(settings.Id, "failed", $"OpenCode plugin upload failed: {uploadOpenCode.ErrorSummary}");
            return;
        }

        UpdateInstallStatus(settings.Id, "installing", "Configuring remote provider hooks.");
        var configure = await RunRemoteCommandAsync(
            settings,
            CreateRemotePythonCommand(plan.ConfigureScript),
            TimeSpan.FromSeconds(35));
        if (!configure.Ok)
        {
            UpdateInstallStatus(settings.Id, "failed", $"Remote hook install failed: {configure.ErrorSummary}");
            return;
        }

        var message = string.IsNullOrWhiteSpace(configure.Stdout)
            ? "Remote hooks installed."
            : configure.Stdout.Trim();
        UpdateInstallStatus(settings.Id, "installed", message);
    }

    private async Task<RemoteCommandResult> RunRemoteCommandAsync(
        RemoteHostSettings settings,
        string command,
        TimeSpan timeout)
    {
        using var timeoutSource = new CancellationTokenSource(timeout);
        using var process = new Process
        {
            StartInfo = CreateRemoteCommandStartInfo(settings, command),
            EnableRaisingEvents = true,
        };

        try
        {
            if (!process.Start())
            {
                return new RemoteCommandResult("", "Failed to start ssh process.", -1);
            }

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync(timeoutSource.Token);
            return new RemoteCommandResult(
                await stdout,
                await stderr,
                SafeExitCode(process) ?? -1);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            return new RemoteCommandResult("", "remote command timed out", -1);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or FileNotFoundException)
        {
            return new RemoteCommandResult("", ex.Message, -1);
        }
    }

    private static ProcessStartInfo CreateRemoteCommandStartInfo(RemoteHostSettings settings, string command)
    {
        var startInfo = new ProcessStartInfo("ssh")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in CreateRemoteCommandArguments(settings, command))
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrWhiteSpace(settings.SshAuthSock))
        {
            startInfo.Environment["SSH_AUTH_SOCK"] = settings.SshAuthSock;
        }

        return startInfo;
    }

    private static IEnumerable<string> CreateRemoteCommandArguments(RemoteHostSettings settings, string command)
    {
        yield return "-o";
        yield return "BatchMode=yes";
        yield return "-o";
        yield return "ConnectTimeout=8";
        yield return "-o";
        yield return "ServerAliveInterval=15";
        yield return "-o";
        yield return "ServerAliveCountMax=2";
        yield return "-p";
        yield return (settings.Port <= 0 ? 22 : settings.Port).ToString();
        if (!string.IsNullOrWhiteSpace(settings.IdentityFile))
        {
            yield return "-i";
            yield return settings.IdentityFile;
        }

        yield return $"{settings.User}@{settings.Host}";
        yield return command;
    }

    private static string CreateRemoteWriteCommand(string path, string contents, bool executable)
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(contents));
        var mode = executable ? "0o755" : "0o644";
        var script = $$"""
            import base64
            import os
            import pathlib

            path = pathlib.Path({{PythonString(path)}}).expanduser()
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(base64.b64decode({{PythonString(encoded)}}))
            os.chmod(path, {{mode}})
            print(path)
            """;
        return CreateRemotePythonCommand(script);
    }

    private static string CreateRemotePythonCommand(string script)
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(script));
        return $"python3 -c \"import base64; exec(base64.b64decode('{encoded}').decode('utf-8'))\"";
    }

    private void UpdateInstallStatus(string hostId, string status, string? message)
    {
        var updatedAt = DateTimeOffset.UtcNow;
        lock (gate)
        {
            var report = new RemoteHookInstallSnapshot(hostId, status, message, updatedAt);
            installReports[hostId] = report;
            if (connections.TryGetValue(hostId, out var handle))
            {
                handle.LastInstallStatus = status;
                handle.LastInstallMessage = message;
                handle.LastInstalledAt = status == "installed" ? updatedAt : handle.LastInstalledAt;
            }
        }

        logger.LogInformation(
            "Remote hook install status for {RemoteHostId}: {Status} {Message}",
            hostId,
            status,
            message ?? "");
    }

    private void RecordProcessOutput(string hostId, string? data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return;
        }

        lock (gate)
        {
            if (connections.TryGetValue(hostId, out var handle))
            {
                handle.LastMessage = data;
            }
        }
    }

    private void OnProcessExited(string hostId, Process process)
    {
        var exitCode = SafeExitCode(process);
        process.Dispose();
        RemoteConnectionHandle? handle;
        lock (gate)
        {
            if (!connections.TryGetValue(hostId, out handle)
                || !ReferenceEquals(handle.Process, process))
            {
                return;
            }

            handle.Process = null;
            handle.Status = RemoteConnectionStatus.Disconnected;
            handle.LastExitCode = exitCode;
            handle.LastMessage = $"SSH forward exited with code {exitCode}.";
        }

        ClearRemoteSessions(hostId);
        logger.LogWarning("Remote SSH forward for {RemoteHostId} exited with code {ExitCode}.", hostId, exitCode);
        ScheduleReconnect(hostId);
    }

    private void ScheduleReconnect(string hostId)
    {
        if (!running)
        {
            return;
        }

        RemoteConnectionHandle? handle;
        lock (gate)
        {
            if (!connections.TryGetValue(hostId, out handle))
            {
                return;
            }

            if (!settingsService.Current.Remote.AutoConnectEnabled || !handle.Settings.AutoConnect)
            {
                return;
            }

            handle.ReconnectCancellation?.Cancel();
            handle.ReconnectCancellation?.Dispose();
            handle.ReconnectCancellation = new CancellationTokenSource();
            var delay = handle.Backoff.NextDelay();
            handle.Status = RemoteConnectionStatus.Reconnecting;
            handle.LastMessage = $"Reconnecting in {delay.TotalSeconds:N0}s.";
            _ = ReconnectAfterDelay(hostId, delay, handle.ReconnectCancellation.Token);
        }
    }

    private async Task ReconnectAfterDelay(string hostId, TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!running)
        {
            return;
        }

        var host = settingsService.Current.Remote.Hosts.FirstOrDefault(candidate => candidate.Id == hostId);
        if (host is not null && settingsService.Current.Remote.AutoConnectEnabled && host.AutoConnect)
        {
            EnsureStarted(host, forceRestart: false);
        }
    }

    private void StopHandle(RemoteConnectionHandle handle, bool clearSessions)
    {
        handle.ReconnectCancellation?.Cancel();
        handle.ReconnectCancellation?.Dispose();
        handle.ReconnectCancellation = null;
        var process = handle.Process;
        handle.Process = null;
        if (process is not null)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Win32Exception ex)
            {
                logger.LogDebug(ex, "Failed to kill remote SSH forward for {RemoteHostId}.", handle.Settings.Id);
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                process.Dispose();
            }
        }

        handle.Status = RemoteConnectionStatus.Disconnected;
        handle.LastMessage = "SSH forward stopped.";
        if (clearSessions)
        {
            ClearRemoteSessions(handle.Settings.Id);
        }
    }

    private void ClearRemoteSessions(string hostId)
    {
        foreach (var islandEvent in RemoteSessionCleanup.CreateDisconnectEvents(stateService.GetCurrentState(), hostId))
        {
            stateService.Apply(islandEvent);
        }
    }

    private List<RemoteConnectionHandle> GetHandlesSnapshot()
    {
        lock (gate)
        {
            return [.. connections.Values];
        }
    }

    private static RemoteHostSnapshot ToSnapshot(RemoteHostSettings settings)
    {
        return new RemoteHostSnapshot
        {
            Id = settings.Id,
            Name = settings.Name,
            Host = settings.Host,
            User = settings.User,
            Port = settings.Port <= 0 ? 22 : settings.Port,
            IdentityFile = string.IsNullOrWhiteSpace(settings.IdentityFile) ? null : settings.IdentityFile,
            AutoConnect = settings.AutoConnect,
            SshAuthSock = string.IsNullOrWhiteSpace(settings.SshAuthSock) ? null : settings.SshAuthSock,
        };
    }

    private static int? SafeExitCode(Process process)
    {
        try
        {
            return process.ExitCode;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (ObjectDisposedException)
        {
        }
        catch (Win32Exception)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static string PythonString(string value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value);
    }

    private sealed record RemoteCommandResult(string Stdout, string Stderr, int ExitCode)
    {
        public bool Ok => ExitCode == 0;

        public string ErrorSummary => string.IsNullOrWhiteSpace(Stderr)
            ? $"exit code {ExitCode}"
            : Stderr.Trim();
    }

    private sealed class RemoteConnectionHandle(RemoteHostSettings settings)
    {
        public RemoteHostSettings Settings { get; set; } = settings;

        public RemoteForwardPlan? Plan { get; set; }

        public Process? Process { get; set; }

        public RemoteReconnectBackoff Backoff { get; } = new();

        public CancellationTokenSource? ReconnectCancellation { get; set; }

        public int LocalPort { get; set; }

        public int RemotePort { get; set; } = RemoteHookPort;

        public string Status { get; set; } = RemoteConnectionStatus.Disconnected;

        public string? LastMessage { get; set; }

        public int? LastExitCode { get; set; }

        public DateTimeOffset? StartedAt { get; set; }

        public string? LastInstallStatus { get; set; }

        public string? LastInstallMessage { get; set; }

        public DateTimeOffset? LastInstalledAt { get; set; }

        public RemoteConnectionSnapshot ToSnapshot()
        {
            return new RemoteConnectionSnapshot(
                Settings.Id,
                string.IsNullOrWhiteSpace(Settings.Name) ? $"{Settings.User}@{Settings.Host}" : Settings.Name,
                Settings.Host,
                LocalPort,
                RemotePort,
                Status,
                Plan?.ToCommandLine(),
                LastMessage,
                LastExitCode,
                StartedAt,
                LastInstallStatus,
                LastInstallMessage,
                LastInstalledAt);
        }
    }

    private static class RemoteConnectionStatus
    {
        public const string Invalid = "invalid";
        public const string Running = "running";
        public const string Reconnecting = "reconnecting";
        public const string Disconnected = "disconnected";
        public const string Failed = "failed";
    }
}
