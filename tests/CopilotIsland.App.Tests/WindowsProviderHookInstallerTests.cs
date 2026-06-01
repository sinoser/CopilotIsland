using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using CopilotIsland.Windows.ProviderHooks;

namespace CopilotIsland.App.Tests;

public sealed class WindowsProviderHookInstallerTests : IDisposable
{
    private readonly string tempRoot = Path.Combine(Path.GetTempPath(), $"copilotisland-hooks-{Guid.NewGuid():N}");
    private readonly WindowsProviderHookInstaller installer = new();

    [Fact]
    public void Reinstall_WritesClaudeStyleHooksAndPreservesUserEntries()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".claude", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(
            configPath,
            """
            {
              "theme": "dark",
              "hooks": {
                "PreToolUse": [
                  {
                    "matcher": "Bash",
                    "hooks": [
                      {
                        "type": "command",
                        "command": "user-hook",
                        "timeout": 3
                      }
                    ]
                  }
                ]
              }
            }
            """);

        var report = installer.Reinstall(CreateOptions(home));

        Assert.Contains(report.Results, result => result.Source == "claude" && result.Status == WindowsHookInstallStatus.Installed);
        var root = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        Assert.Equal("dark", root["theme"]!.GetValue<string>());
        var preToolUse = root["hooks"]!["PreToolUse"]!.AsArray();
        Assert.Contains(preToolUse, item => item!.ToJsonString().Contains("user-hook", StringComparison.Ordinal));
        Assert.Contains(preToolUse, item => item!.ToJsonString().Contains("CopilotIsland.Bridge.exe", StringComparison.Ordinal));
    }

    [Fact]
    public void Reinstall_WritesCodexHooksAndEnablesFeatureFlag()
    {
        var home = CreateHome();
        var codexHome = Path.Combine(home, ".codex");
        Directory.CreateDirectory(codexHome);
        File.WriteAllText(Path.Combine(codexHome, "config.toml"), "[features]\nhooks = false\n");

        installer.Reinstall(CreateOptions(home));

        var hooksPath = Path.Combine(codexHome, "hooks.json");
        var hooks = JsonNode.Parse(File.ReadAllText(hooksPath))!.AsObject()["hooks"]!.AsObject();
        Assert.NotNull(hooks["PermissionRequest"]);
        Assert.Contains("CopilotIsland.Bridge.exe", hooks["PermissionRequest"]!.ToJsonString(), StringComparison.Ordinal);
        Assert.Contains("hooks = true", File.ReadAllText(Path.Combine(codexHome, "config.toml")), StringComparison.Ordinal);
    }

    [Fact]
    public void Reinstall_SkipsSourcesDisabledBySettings()
    {
        var home = CreateHome();
        Directory.CreateDirectory(Path.Combine(home, ".codex"));

        var report = installer.Reinstall(CreateOptions(home) with
        {
            EnabledSources = new HashSet<string>(["claude"], StringComparer.OrdinalIgnoreCase),
        });

        Assert.False(File.Exists(Path.Combine(home, ".codex", "hooks.json")));
        Assert.Contains(report.Results, result =>
            result.Source == "codex" &&
            result.Status == WindowsHookInstallStatus.Skipped &&
            result.Message.Contains("disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Reinstall_WritesCopilotFormatWithVersionAndBashCommand()
    {
        var home = CreateHome();
        Directory.CreateDirectory(Path.Combine(home, ".copilot", "hooks"));

        installer.Reinstall(CreateOptions(home));

        var configPath = Path.Combine(home, ".copilot", "hooks", "codeisland.json");
        var root = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        Assert.Equal(1, root["version"]!.GetValue<int>());
        var sessionStart = root["hooks"]!["sessionStart"]!.AsArray();
        Assert.Contains("bash", sessionStart[0]!.ToJsonString(), StringComparison.Ordinal);
        Assert.Contains("--source copilot", sessionStart[0]!.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Reinstall_WritesKimiTomlAndRemovesStaleManagedBlock()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".kimi", "config.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(
            configPath,
            """
            model = "kimi"

            [[hooks]]
            event = "UserPromptSubmit"
            command = "old-codeisland-bridge --source kimi"
            timeout = 5
            """);

        installer.Reinstall(CreateOptions(home));

        var contents = File.ReadAllText(configPath);
        Assert.DoesNotContain("old-codeisland-bridge", contents, StringComparison.Ordinal);
        Assert.Contains("[[hooks]]", contents, StringComparison.Ordinal);
        Assert.Contains("event = \"UserPromptSubmit\"", contents, StringComparison.Ordinal);
        Assert.Contains("CopilotIsland.Bridge.exe", contents, StringComparison.Ordinal);
    }

    [Fact]
    public void VerifyAndRepair_PreservesPartialUserDeletedHooks()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".claude", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(
            configPath,
            """
            {
              "hooks": {
                "PreToolUse": [
                  {
                    "matcher": "",
                    "hooks": [
                      {
                        "type": "command",
                        "command": "CopilotIsland.Bridge.exe --source claude",
                        "timeout": 5
                      }
                    ]
                  }
                ]
              }
            }
            """);

        var report = installer.VerifyAndRepair(CreateOptions(home));

        Assert.Contains(report.Results, result => result.Source == "claude" && result.Status == WindowsHookInstallStatus.Skipped);
        var root = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        Assert.Null(root["hooks"]!["PostToolUse"]);
    }

    [Fact]
    public void Reinstall_WritesClineHookFiles()
    {
        var home = CreateHome();
        var hooksDirectory = Path.Combine(home, "Documents", "Cline", "Hooks");
        Directory.CreateDirectory(hooksDirectory);

        installer.Reinstall(CreateOptions(home));

        var hookPath = Path.Combine(hooksDirectory, "UserPromptSubmit");
        Assert.True(File.Exists(hookPath));
        var contents = File.ReadAllText(hookPath);
        Assert.Contains("CopilotIsland.Bridge.exe", contents, StringComparison.Ordinal);
        Assert.Contains("\"cancel\":false", contents, StringComparison.Ordinal);
    }

    [Fact]
    public void Reinstall_WritesTraeCliYamlHookAndPreservesUserHook()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".trae", "traecli.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(
            configPath,
            """
            # user comment
            model: GPT-5.4
            hooks:
              - type: command
                command: 'echo user-hook'
                matchers:
                  - event: stop
            """);

        var report = installer.Reinstall(CreateOptions(home));

        Assert.Contains(report.Results, result => result.Source == "traecli" && result.Status == WindowsHookInstallStatus.Installed);
        var contents = File.ReadAllText(configPath);
        Assert.Contains("# user comment", contents, StringComparison.Ordinal);
        Assert.Contains("echo user-hook", contents, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(contents, "--source traecli"));
        Assert.Contains("timeout: '86400s'", contents, StringComparison.Ordinal);
        Assert.Contains("- event: permission_request", contents, StringComparison.Ordinal);
        Assert.Contains("- event: pre_tool_use", contents, StringComparison.Ordinal);
        Assert.Contains("- event: post_tool_use", contents, StringComparison.Ordinal);
        Assert.Contains("- event: stop", contents, StringComparison.Ordinal);
    }

    [Fact]
    public void Reinstall_TraeCliYamlIsIdempotent()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".trae", "traecli.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(configPath, "model: GPT-5.4\n");

        installer.Reinstall(CreateOptions(home));
        var once = File.ReadAllText(configPath);
        installer.Reinstall(CreateOptions(home));
        var twice = File.ReadAllText(configPath);

        Assert.Equal(once, twice);
        Assert.Equal(1, CountOccurrences(twice, "--source traecli"));
    }

    [Fact]
    public void Reinstall_TraeCliYamlHandlesHooksFlowSequence()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".trae", "traecli.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(configPath, "model: GPT-5.4\nhooks: []\n");

        installer.Reinstall(CreateOptions(home));

        var contents = File.ReadAllText(configPath);
        Assert.Contains("model: GPT-5.4", contents, StringComparison.Ordinal);
        Assert.Contains("hooks:", contents, StringComparison.Ordinal);
        Assert.DoesNotContain("hooks: []", contents, StringComparison.Ordinal);
        Assert.Contains("  - type: command", contents, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(contents, "--source traecli"));
    }

    [Fact]
    public void Reinstall_TraeCliYamlPreservesExistingListIndentation()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".trae", "traecli.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        File.WriteAllText(
            configPath,
            """
            model:
                name: GPT-5.4
            hooks:
                - type: command
                  command: echo user-hook
                  matchers:
                    - event: stop
            """);

        installer.Reinstall(CreateOptions(home));

        var contents = File.ReadAllText(configPath);
        Assert.Contains("    - type: command", contents, StringComparison.Ordinal);
        Assert.Contains("      command: echo user-hook", contents, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(contents, "--source traecli"));
    }

    [Fact]
    public void Reinstall_WritesOpenCodePluginAndMergesJsoncConfig()
    {
        var home = CreateHome();
        var configDirectory = Path.Combine(home, ".config", "opencode");
        Directory.CreateDirectory(configDirectory);
        var configPath = Path.Combine(configDirectory, "opencode.jsonc");
        File.WriteAllText(
            configPath,
            """
            {
              // keep this comment
              "model": "anthropic/claude-sonnet-4",
              "plugin": ["file:///user/other-plugin.js"],
              "env": {
                "OPENAI_API_KEY": "from-env"
              }
            }
            """);

        var report = installer.Reinstall(CreateOptions(home));

        Assert.Contains(report.Results, result => result.Source == "opencode" && result.Status == WindowsHookInstallStatus.Installed);
        var pluginPath = Path.Combine(configDirectory, "plugins", "copilotisland-opencode.js");
        Assert.True(File.Exists(pluginPath));
        Assert.Contains("version: v1-windows", File.ReadAllText(pluginPath), StringComparison.Ordinal);
        var contents = File.ReadAllText(configPath);
        Assert.Contains("// keep this comment", contents, StringComparison.Ordinal);
        Assert.Contains("file:///user/other-plugin.js", contents, StringComparison.Ordinal);
        Assert.Contains("OPENAI_API_KEY", contents, StringComparison.Ordinal);
        Assert.Contains("copilotisland-opencode.js", contents, StringComparison.Ordinal);
        Assert.Contains("\"$schema\": \"https://opencode.ai/config.json\"", contents, StringComparison.Ordinal);
    }

    [Fact]
    public void Reinstall_OpenCodeRefusesMalformedConfig()
    {
        var home = CreateHome();
        var configDirectory = Path.Combine(home, ".config", "opencode");
        Directory.CreateDirectory(configDirectory);
        var configPath = Path.Combine(configDirectory, "opencode.jsonc");
        var original = "{\n  \"model\": \"sonnet\",\n  \"plugin\": [\n";
        File.WriteAllText(configPath, original);

        var report = installer.Reinstall(CreateOptions(home));

        Assert.Contains(report.Results, result =>
            result.Source == "opencode" &&
            result.Status == WindowsHookInstallStatus.Failed);
        Assert.Equal(original, File.ReadAllText(configPath));
    }

    [Fact]
    public void Reinstall_OpenCodeDeduplicatesManagedPluginRefs()
    {
        var home = CreateHome();
        var configDirectory = Path.Combine(home, ".config", "opencode");
        Directory.CreateDirectory(configDirectory);
        var configPath = Path.Combine(configDirectory, "opencode.json");
        File.WriteAllText(
            configPath,
            """
            {
              "plugin": [
                "file:///old/codeisland.js",
                "file:///old/vibe-island.js",
                "file:///user/other.js"
              ]
            }
            """);

        installer.Reinstall(CreateOptions(home));

        var contents = File.ReadAllText(configPath);
        Assert.DoesNotContain("file:///old/codeisland.js", contents, StringComparison.Ordinal);
        Assert.DoesNotContain("file:///old/vibe-island.js", contents, StringComparison.Ordinal);
        Assert.Contains("file:///user/other.js", contents, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(contents, "copilotisland-opencode.js"));
    }

    [Fact]
    public void Reinstall_WritesCustomCliProvider()
    {
        var home = CreateHome();
        var configPath = Path.Combine(home, ".mycli", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var customProvider = WindowsProviderHookRegistry.CreateCustomProvider(
            "My CLI",
            "mycli",
            @".mycli\settings.json",
            "nested",
            "hooks");
        Assert.NotNull(customProvider);

        var report = installer.Reinstall(CreateOptions(home) with
        {
            CustomProviders = [customProvider!],
        });

        Assert.Contains(report.Results, result =>
            result.ProviderName == "My CLI" &&
            result.Source == "mycli" &&
            result.Status == WindowsHookInstallStatus.Installed);
        var hooks = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject()["hooks"]!.AsObject();
        Assert.Contains("CopilotIsland.Bridge.exe", hooks["PreToolUse"]!.ToJsonString(), StringComparison.Ordinal);
        Assert.Contains("--source mycli", hooks["PreToolUse"]!.ToJsonString(), StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempRoot))
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private string CreateHome()
    {
        Directory.CreateDirectory(tempRoot);
        return tempRoot;
    }

    private static WindowsHookInstallerOptions CreateOptions(string home)
    {
        return new WindowsHookInstallerOptions(
            home,
            Path.Combine(home, ".codex"),
            Path.Combine(home, "bin", "CopilotIsland.Bridge.exe"),
            CreateMissingProviderConfigs: false);
    }

    private static int CountOccurrences(string value, string search)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(search, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += search.Length;
        }

        return count;
    }
}
