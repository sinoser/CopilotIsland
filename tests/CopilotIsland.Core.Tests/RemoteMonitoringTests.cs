using CopilotIsland.Core;

namespace CopilotIsland.Core.Tests;

public sealed class RemoteMonitoringTests
{
    [Fact]
    public void CreateOpenSshForwardPlan_IncludesForwardingIdentityAndEnvironment()
    {
        var host = new RemoteHostSnapshot
        {
            Name = "build-box",
            Host = "remote.example.test",
            User = "dev",
            Port = 2222,
            IdentityFile = @"C:\Users\zhouh\.ssh\id_ed25519",
            SshAuthSock = @"\\.\pipe\openssh-ssh-agent",
        };

        var plan = RemoteForwardPlanner.CreateOpenSshForwardPlan(host, localPort: 41091, remotePort: 41092);

        Assert.Equal("ssh", plan.Executable);
        Assert.Contains("-N", plan.Arguments);
        Assert.Contains("ExitOnForwardFailure=yes", plan.Arguments);
        Assert.Contains("2222", plan.Arguments);
        Assert.Contains(@"C:\Users\zhouh\.ssh\id_ed25519", plan.Arguments);
        Assert.Contains("127.0.0.1:41091:127.0.0.1:41092", plan.Arguments);
        Assert.Contains("dev@remote.example.test", plan.Arguments);
        Assert.Equal(@"\\.\pipe\openssh-ssh-agent", plan.Environment["SSH_AUTH_SOCK"]);
    }

    [Fact]
    public void CreateOpenSshReverseForwardPlan_UsesRemoteForwardForRemoteHooks()
    {
        var host = new RemoteHostSnapshot
        {
            Host = "remote.example.test",
            User = "dev",
        };

        var plan = RemoteForwardPlanner.CreateOpenSshReverseForwardPlan(host, localPort: 41092, remotePort: 41092);

        Assert.Contains("-R", plan.Arguments);
        Assert.Contains("127.0.0.1:41092:127.0.0.1:41092", plan.Arguments);
        Assert.Contains("-T", plan.Arguments);
    }

    [Fact]
    public void RemoteHookInstallerPlanner_ProducesHostScopedHookScripts()
    {
        var host = new RemoteHostSnapshot
        {
            Id = "host-1",
            Name = "build-box",
            Host = "remote.example.test",
            User = "dev",
        };

        var plan = RemoteHookInstallerPlanner.CreateInstallPlan(host);

        Assert.Contains("copilotisland-remote-hook.py", plan.ConfigureScript);
        Assert.Contains("HOST_ID = \"host-1\"", plan.HookScript);
        Assert.Contains("REMOTE_PORT = 41092", plan.HookScript);
        Assert.Contains("copilotisland-opencode-remote", plan.OpenCodePluginScript);
    }

    [Fact]
    public void RemoteReconnectBackoff_DoublesUntilMaximumAndCanReset()
    {
        var backoff = new RemoteReconnectBackoff(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5));

        Assert.Equal(TimeSpan.FromSeconds(1), backoff.NextDelay());
        Assert.Equal(TimeSpan.FromSeconds(2), backoff.NextDelay());
        Assert.Equal(TimeSpan.FromSeconds(4), backoff.NextDelay());
        Assert.Equal(TimeSpan.FromSeconds(5), backoff.NextDelay());

        backoff.Reset();

        Assert.Equal(TimeSpan.FromSeconds(1), backoff.NextDelay());
    }

    [Fact]
    public void CreateDisconnectEvents_RemovesOnlySessionsForRemoteHost()
    {
        var state = DesignTimeIslandState.Create() with
        {
            Sessions = new Dictionary<string, SessionSnapshot>
            {
                ["remote-a"] = new()
                {
                    Source = "codex",
                    ProviderSessionId = "host-1",
                    IsRemote = true,
                },
                ["remote-b"] = new()
                {
                    Source = "claude",
                    ProviderSessionId = "host-2",
                    IsRemote = true,
                },
                ["local"] = new()
                {
                    Source = "gemini",
                    ProviderSessionId = "host-1",
                    IsRemote = false,
                },
            },
        };

        var events = RemoteSessionCleanup.CreateDisconnectEvents(state, "host-1");

        var removed = Assert.Single(events);
        Assert.Equal("remote-a", Assert.IsType<SessionRemovedEvent>(removed).SessionId);
    }
}
