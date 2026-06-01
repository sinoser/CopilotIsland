using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CopilotIsland.Windows.ProviderHooks;

public sealed class WindowsProviderHookInstaller : IWindowsProviderHookInstaller
{
    private const string ManagedMarker = "copilotisland";
    private const string LegacyCodeIslandMarker = "codeisland";
    private const string LegacyVibeIslandMarker = "vibe-island";
    private const string OpenCodePluginFileName = "copilotisland-opencode.js";
    private const string OpenCodePluginVersion = "v1-windows";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public WindowsHookInstallReport Reinstall(WindowsHookInstallerOptions options)
    {
        return Install(options, repairOnly: false);
    }

    public WindowsHookInstallReport VerifyAndRepair(WindowsHookInstallerOptions options)
    {
        return Install(options, repairOnly: true);
    }

    private static WindowsHookInstallReport Install(WindowsHookInstallerOptions options, bool repairOnly)
    {
        var results = new List<WindowsHookInstallResult>();
        foreach (var provider in WindowsProviderHookRegistry.BuiltInProviders.Concat(options.CustomProviders ?? []))
        {
            var configPath = ResolveConfigPath(provider, options);
            if (options.EnabledSources is not null && !options.EnabledSources.Contains(provider.Source))
            {
                results.Add(new WindowsHookInstallResult(
                    provider.Name,
                    provider.Source,
                    configPath,
                    WindowsHookInstallStatus.Skipped,
                    "Provider is disabled in settings."));
                continue;
            }

            try
            {
                results.Add(InstallProvider(provider, configPath, options, repairOnly));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                results.Add(new WindowsHookInstallResult(
                    provider.Name,
                    provider.Source,
                    configPath,
                    WindowsHookInstallStatus.Failed,
                    ex.Message));
            }
        }

        EnableCodexHooksConfig(options);
        return new WindowsHookInstallReport(results);
    }

    private static WindowsHookInstallResult InstallProvider(
        WindowsProviderHookDefinition provider,
        string configPath,
        WindowsHookInstallerOptions options,
        bool repairOnly)
    {
        if (provider.Format == WindowsHookFormat.Unsupported)
        {
            return Result(provider, configPath, WindowsHookInstallStatus.Skipped, "Provider format is staged for a later installer slice.");
        }

        if (!ProviderExists(provider, configPath, options))
        {
            return Result(provider, configPath, WindowsHookInstallStatus.NotDetected, "Provider config directory was not found.");
        }

        if (repairOnly && IsInstalled(provider, configPath, options.BridgeCommand))
        {
            return Result(provider, configPath, WindowsHookInstallStatus.AlreadyInstalled, "Managed hooks are present.");
        }

        if (repairOnly && ShouldPreservePartialHooks(provider, configPath))
        {
            return Result(provider, configPath, WindowsHookInstallStatus.Skipped, "Partial managed hooks were preserved.");
        }

        var existed = File.Exists(configPath);
        switch (provider.Format)
        {
            case WindowsHookFormat.Claude:
            case WindowsHookFormat.Nested:
            case WindowsHookFormat.Flat:
            case WindowsHookFormat.Copilot:
            case WindowsHookFormat.KiroAgent:
                InstallJsonHooks(provider, configPath, options.BridgeCommand);
                break;
            case WindowsHookFormat.KimiToml:
                InstallKimiTomlHooks(provider, configPath, options.BridgeCommand);
                break;
            case WindowsHookFormat.ClineFiles:
                InstallClineFiles(provider, configPath, options.BridgeCommand);
                break;
            case WindowsHookFormat.TraeCliYaml:
                InstallTraeCliYamlHooks(provider, configPath, options.BridgeCommand);
                break;
            case WindowsHookFormat.OpenCodePlugin:
                InstallOpenCodePlugin(provider, configPath, options.BridgeCommand);
                break;
            default:
                return Result(provider, configPath, WindowsHookInstallStatus.Skipped, "Provider format is not implemented.");
        }

        return Result(
            provider,
            configPath,
            repairOnly && existed ? WindowsHookInstallStatus.Repaired : WindowsHookInstallStatus.Installed,
            existed ? "Managed hooks were updated." : "Managed hooks were created.");
    }

    private static void InstallJsonHooks(
        WindowsProviderHookDefinition provider,
        string configPath,
        string bridgeCommand)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var root = ReadJsonObject(configPath);
        var hooks = GetOrCreateObject(root, provider.ConfigKey);
        RemoveManagedJsonHooks(hooks);

        foreach (var hookEvent in provider.Events)
        {
            var eventHooks = hooks[hookEvent.Name] as JsonArray ?? [];
            eventHooks.Add(provider.Format switch
            {
                WindowsHookFormat.Claude => new JsonObject
                {
                    ["matcher"] = "",
                    ["hooks"] = new JsonArray { CreateCommandHook(provider, hookEvent, bridgeCommand) },
                },
                WindowsHookFormat.Nested => new JsonObject
                {
                    ["hooks"] = new JsonArray { CreateCommandHook(provider, hookEvent, bridgeCommand) },
                },
                WindowsHookFormat.Flat => new JsonObject
                {
                    ["command"] = BuildBridgeCommand(bridgeCommand, provider.Source),
                },
                WindowsHookFormat.Copilot => new JsonObject
                {
                    ["type"] = "bash",
                    ["bash"] = BuildBridgeCommand(bridgeCommand, provider.Source),
                    ["timeoutSec"] = hookEvent.Timeout,
                },
                WindowsHookFormat.KiroAgent => CreateKiroAgentHook(provider, hookEvent, bridgeCommand),
                _ => throw new InvalidOperationException($"Unsupported JSON hook format {provider.Format}."),
            });
            hooks[hookEvent.Name] = eventHooks;
        }

        if (provider.Format == WindowsHookFormat.Copilot)
        {
            root["version"] ??= 1;
        }

        WriteJsonObject(configPath, root);
    }

    private static JsonObject CreateCommandHook(
        WindowsProviderHookDefinition provider,
        WindowsProviderHookEvent hookEvent,
        string bridgeCommand)
    {
        return new JsonObject
        {
            ["type"] = "command",
            ["command"] = BuildBridgeCommand(bridgeCommand, provider.Source),
            ["timeout"] = hookEvent.Timeout,
        };
    }

    private static JsonObject CreateKiroAgentHook(
        WindowsProviderHookDefinition provider,
        WindowsProviderHookEvent hookEvent,
        string bridgeCommand)
    {
        return new JsonObject
        {
            ["command"] = BuildBridgeCommand(bridgeCommand, provider.Source),
            ["timeout_ms"] = hookEvent.Timeout * 1000,
        };
    }

    private static void InstallKimiTomlHooks(
        WindowsProviderHookDefinition provider,
        string configPath,
        string bridgeCommand)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var contents = File.Exists(configPath) ? File.ReadAllText(configPath) : string.Empty;
        contents = RemoveManagedKimiTomlHooks(contents);
        contents = CommentLegacyScalarHooks(contents);
        if (!string.IsNullOrWhiteSpace(contents) && !contents.EndsWith(Environment.NewLine, StringComparison.Ordinal))
        {
            contents += Environment.NewLine;
        }

        if (!string.IsNullOrWhiteSpace(contents))
        {
            contents += Environment.NewLine;
        }

        contents += string.Join(
            Environment.NewLine + Environment.NewLine,
            provider.Events.Select(hookEvent => RenderKimiHookBlock(provider, hookEvent, bridgeCommand)));
        contents += Environment.NewLine;
        File.WriteAllText(configPath, contents, Encoding.UTF8);
    }

    private static void InstallClineFiles(
        WindowsProviderHookDefinition provider,
        string hooksDirectory,
        string bridgeCommand)
    {
        Directory.CreateDirectory(hooksDirectory);
        foreach (var hookEvent in provider.Events)
        {
            var filePath = Path.Combine(hooksDirectory, hookEvent.Name);
            File.WriteAllText(filePath, RenderClineHookScript(bridgeCommand, provider.Source), Encoding.UTF8);
        }
    }

    private static void InstallTraeCliYamlHooks(
        WindowsProviderHookDefinition provider,
        string configPath,
        string bridgeCommand)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
        var contents = File.Exists(configPath) ? File.ReadAllText(configPath) : string.Empty;
        var merged = MergeTraeCliYamlHooks(contents, provider, bridgeCommand);
        File.WriteAllText(configPath, merged, Encoding.UTF8);
    }

    private static string MergeTraeCliYamlHooks(
        string contents,
        WindowsProviderHookDefinition provider,
        string bridgeCommand)
    {
        var cleaned = RemoveManagedTraeCliYamlHooks(contents, provider.Source);
        var lines = NormalizeLines(cleaned);
        var hooksIndex = lines.FindIndex(IsTopLevelTraeCliHooksLine);
        var itemIndent = hooksIndex >= 0 ? DetectTraeCliHookItemIndent(lines, hooksIndex) : 2;
        var managedLines = RenderManagedTraeCliYamlHook(provider, bridgeCommand, itemIndent)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n');

        if (hooksIndex >= 0)
        {
            if (IsTopLevelTraeCliHooksScalar(lines[hooksIndex]))
            {
                lines[hooksIndex] = "hooks:";
            }

            lines.InsertRange(hooksIndex + 1, managedLines);
        }
        else
        {
            while (lines.Count > 0 && string.IsNullOrEmpty(lines[^1]))
            {
                lines.RemoveAt(lines.Count - 1);
            }

            if (lines.Count > 0)
            {
                lines.Add(string.Empty);
            }

            lines.Add("hooks:");
            lines.AddRange(managedLines);
        }

        return string.Join(Environment.NewLine, TrimTrailingBlankLines(lines)) + Environment.NewLine;
    }

    private static string RemoveManagedTraeCliYamlHooks(string contents, string source)
    {
        if (string.IsNullOrWhiteSpace(contents))
        {
            return contents;
        }

        var lines = NormalizeLines(contents);
        var result = new List<string>(lines.Count);
        var index = 0;
        while (index < lines.Count)
        {
            var line = lines[index];
            var trimmed = line.Trim();
            if (!IsTraeCliCommandHookStart(trimmed))
            {
                result.Add(line);
                index++;
                continue;
            }

            var indent = CountLeadingSpaces(line);
            var blockEnd = index + 1;
            while (blockEnd < lines.Count)
            {
                var next = lines[blockEnd];
                var nextTrimmed = next.Trim();
                var nextIndent = CountLeadingSpaces(next);
                if (nextIndent == indent && nextTrimmed.StartsWith("- ", StringComparison.Ordinal))
                {
                    break;
                }

                if (nextIndent < indent && !string.IsNullOrWhiteSpace(next))
                {
                    break;
                }

                blockEnd++;
            }

            var command = ExtractTraeCliYamlCommand(lines.GetRange(index, blockEnd - index));
            if (!string.IsNullOrWhiteSpace(command) && IsManagedTraeCliCommand(command, source))
            {
                var commentStart = index;
                while (commentStart > 0)
                {
                    var previous = lines[commentStart - 1];
                    if (CountLeadingSpaces(previous) == indent && previous.TrimStart().StartsWith("#", StringComparison.Ordinal))
                    {
                        commentStart--;
                        continue;
                    }

                    break;
                }

                var alreadyAppendedCommentCount = index - commentStart;
                if (alreadyAppendedCommentCount > 0 && result.Count >= alreadyAppendedCommentCount)
                {
                    result.RemoveRange(result.Count - alreadyAppendedCommentCount, alreadyAppendedCommentCount);
                }

                while (blockEnd < lines.Count)
                {
                    var next = lines[blockEnd];
                    if (CountLeadingSpaces(next) == indent && next.TrimStart().StartsWith("#", StringComparison.Ordinal))
                    {
                        blockEnd++;
                        continue;
                    }

                    break;
                }

                index = blockEnd;
                continue;
            }

            result.AddRange(lines.GetRange(index, blockEnd - index));
            index = blockEnd;
        }

        return string.Join(Environment.NewLine, TrimTrailingBlankLines(result));
    }

    private static string RenderManagedTraeCliYamlHook(
        WindowsProviderHookDefinition provider,
        string bridgeCommand,
        int itemIndent)
    {
        var command = BuildBridgeCommand(bridgeCommand, provider.Source).Replace("'", "''", StringComparison.Ordinal);
        var timeout = provider.Events.Count > 0 ? provider.Events.Max(hookEvent => hookEvent.Timeout) : 5;
        var itemPrefix = new string(' ', itemIndent);
        var propertyPrefix = new string(' ', itemIndent + 2);
        var matcherPrefix = new string(' ', itemIndent + 4);
        var builder = new StringBuilder();
        builder.AppendLine($"{itemPrefix}- type: command");
        builder.AppendLine($"{propertyPrefix}command: '{command}'");
        builder.AppendLine($"{propertyPrefix}timeout: '{timeout}s'");
        builder.AppendLine($"{propertyPrefix}matchers:");
        foreach (var hookEvent in provider.Events)
        {
            builder.AppendLine($"{matcherPrefix}- event: {hookEvent.Name}");
        }

        return builder.ToString().TrimEnd();
    }

    private static int DetectTraeCliHookItemIndent(IReadOnlyList<string> lines, int hooksIndex)
    {
        for (var index = hooksIndex + 1; index < lines.Count; index++)
        {
            var line = lines[index];
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(line) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (line == trimmed && trimmed.Contains(':', StringComparison.Ordinal))
            {
                break;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal))
            {
                return Math.Max(CountLeadingSpaces(line), 2);
            }
        }

        return 2;
    }

    private static bool TraeCliYamlContainsManagedHook(string contents, string source)
    {
        var normalized = NormalizeYamlNewlines(contents).TrimEnd('\n');
        var cleaned = NormalizeYamlNewlines(RemoveManagedTraeCliYamlHooks(contents, source)).TrimEnd('\n');
        return cleaned != normalized;
    }

    private static bool IsTopLevelTraeCliHooksLine(string line)
    {
        var trimmed = line.Trim();
        return line == trimmed &&
               Regex.IsMatch(trimmed, @"^hooks:\s*(\[\s*\]|\{\s*\}|null|~)?\s*(#.*)?$");
    }

    private static bool IsTopLevelTraeCliHooksScalar(string line)
    {
        return Regex.IsMatch(line.Trim(), @"^hooks:\s*(\[\s*\]|\{\s*\}|null|~)\s*(#.*)?$");
    }

    private static bool IsTraeCliCommandHookStart(string trimmed)
    {
        if (!trimmed.StartsWith("- type: command", StringComparison.Ordinal))
        {
            return false;
        }

        return trimmed.Length == "- type: command".Length ||
               char.IsWhiteSpace(trimmed["- type: command".Length]) ||
               trimmed["- type: command".Length] == '#';
    }

    private static string? ExtractTraeCliYamlCommand(IReadOnlyList<string> blockLines)
    {
        foreach (var line in blockLines)
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("command:", StringComparison.Ordinal))
            {
                continue;
            }

            return ParseYamlScalar(trimmed["command:".Length..]);
        }

        return null;
    }

    private static string ParseYamlScalar(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '\'' && trimmed[^1] == '\'')
        {
            return trimmed[1..^1].Replace("''", "'", StringComparison.Ordinal);
        }

        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
        {
            return trimmed[1..^1]
                .Replace("\\\"", "\"", StringComparison.Ordinal)
                .Replace("\\\\", "\\", StringComparison.Ordinal);
        }

        var commentIndex = trimmed.IndexOf(" #", StringComparison.Ordinal);
        return commentIndex >= 0 ? trimmed[..commentIndex].TrimEnd() : trimmed;
    }

    private static bool IsManagedTraeCliCommand(string command, string source)
    {
        var normalized = Regex.Replace(command.Trim(), @"\s+", " ");
        return ContainsManagedMarker(normalized) &&
               normalized.Contains($"--source {source}", StringComparison.OrdinalIgnoreCase);
    }

    private static void InstallOpenCodePlugin(
        WindowsProviderHookDefinition provider,
        string configPath,
        string bridgeCommand)
    {
        var configDirectory = Path.GetDirectoryName(configPath)!;
        var pluginDirectory = Path.Combine(configDirectory, "plugins");
        var pluginPath = Path.Combine(pluginDirectory, OpenCodePluginFileName);
        Directory.CreateDirectory(pluginDirectory);

        var legacyPluginPath = Path.Combine(pluginDirectory, "vibe-island.js");
        if (File.Exists(legacyPluginPath))
        {
            File.Delete(legacyPluginPath);
        }

        File.WriteAllText(pluginPath, RenderOpenCodePluginSource(bridgeCommand), Encoding.UTF8);

        var targetPath = SelectOpenCodeConfigPath(configDirectory);
        var originalContents = File.Exists(targetPath) ? File.ReadAllText(targetPath) : null;
        var pluginRef = new Uri(pluginPath).AbsoluteUri;
        var merged = MergeOpenCodePluginRef(originalContents, pluginRef)
            ?? throw new JsonException($"Expected a JSON object in {targetPath}.");

        File.WriteAllText(targetPath, merged, Encoding.UTF8);
        RemoveLegacyOpenCodeRegistration(configDirectory);
    }

    private static string SelectOpenCodeConfigPath(string configDirectory)
    {
        var jsoncPath = Path.Combine(configDirectory, "opencode.jsonc");
        return File.Exists(jsoncPath)
            ? jsoncPath
            : Path.Combine(configDirectory, "opencode.json");
    }

    private static void RemoveLegacyOpenCodeRegistration(string configDirectory)
    {
        var legacyConfigPath = Path.Combine(configDirectory, "config.json");
        if (!File.Exists(legacyConfigPath))
        {
            return;
        }

        var contents = File.ReadAllText(legacyConfigPath);
        var cleaned = RemoveOpenCodePluginRef(contents);
        if (cleaned is not null && cleaned != contents)
        {
            File.WriteAllText(legacyConfigPath, cleaned, Encoding.UTF8);
        }
    }

    private static string? MergeOpenCodePluginRef(string? originalContents, string pluginRef)
    {
        if (string.IsNullOrEmpty(originalContents))
        {
            var root = new JsonObject
            {
                ["$schema"] = "https://opencode.ai/config.json",
                ["plugin"] = new JsonArray { pluginRef },
            };
            return root.ToJsonString(JsonOptions) + Environment.NewLine;
        }

        if (!TryReadOpenCodeConfig(originalContents, out var pluginRefs, out var hasSchema))
        {
            return null;
        }

        pluginRefs.RemoveAll(IsManagedOpenCodePluginRef);
        pluginRefs.Add(pluginRef);

        var merged = SetTopLevelJsonValue(originalContents, "plugin", pluginRefs);
        if (merged is null)
        {
            return null;
        }

        if (!hasSchema)
        {
            merged = SetTopLevelJsonValue(merged, "$schema", "https://opencode.ai/config.json") ?? merged;
        }

        return merged.EndsWith(Environment.NewLine, StringComparison.Ordinal) ? merged : merged + Environment.NewLine;
    }

    private static string? RemoveOpenCodePluginRef(string contents)
    {
        if (!TryReadOpenCodeConfig(contents, out var pluginRefs, out _))
        {
            return null;
        }

        var originalCount = pluginRefs.Count;
        pluginRefs.RemoveAll(IsManagedOpenCodePluginRef);
        return pluginRefs.Count == originalCount
            ? null
            : SetTopLevelJsonValue(contents, "plugin", pluginRefs);
    }

    private static bool TryReadOpenCodeConfig(
        string contents,
        out List<string> pluginRefs,
        out bool hasSchema)
    {
        pluginRefs = [];
        hasSchema = false;
        try
        {
            using var document = JsonDocument.Parse(
                StripJsonComments(contents),
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip,
                });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            hasSchema = document.RootElement.TryGetProperty("$schema", out _);
            if (!document.RootElement.TryGetProperty("plugin", out var pluginElement) ||
                pluginElement.ValueKind != JsonValueKind.Array)
            {
                return true;
            }

            foreach (var item in pluginElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    pluginRefs.Add(item.GetString() ?? string.Empty);
                }
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsManagedOpenCodePluginRef(string pluginRef)
    {
        return pluginRef.Contains(ManagedMarker, StringComparison.OrdinalIgnoreCase) ||
               pluginRef.Contains(LegacyCodeIslandMarker, StringComparison.OrdinalIgnoreCase) ||
               pluginRef.Contains(LegacyVibeIslandMarker, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsOpenCodePluginInstalled(string configPath)
    {
        var configDirectory = Path.GetDirectoryName(configPath)!;
        var pluginPath = Path.Combine(configDirectory, "plugins", OpenCodePluginFileName);
        if (!File.Exists(pluginPath) ||
            !File.ReadAllText(pluginPath).Contains($"version: {OpenCodePluginVersion}", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var path in GetOpenCodeConfigPaths(configDirectory))
        {
            if (!File.Exists(path))
            {
                continue;
            }

            if (!TryReadOpenCodeConfig(File.ReadAllText(path), out var pluginRefs, out _))
            {
                return true;
            }

            if (pluginRefs.Any(IsManagedOpenCodePluginRef))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> GetOpenCodeConfigPaths(string configDirectory)
    {
        yield return Path.Combine(configDirectory, "opencode.jsonc");
        yield return Path.Combine(configDirectory, "opencode.json");
        yield return Path.Combine(configDirectory, "config.json");
    }

    private static string RenderOpenCodePluginSource(string bridgeCommand)
    {
        var bridgeLiteral = JsonSerializer.Serialize(bridgeCommand);
        return $$"""
            // copilotisland-opencode-plugin - auto-generated by CopilotIsland
            // version: {{OpenCodePluginVersion}}
            // Windows bridge forwarding scaffold for OpenCode events and blocking prompts.
            import { spawn } from "node:child_process";

            const BRIDGE_COMMAND = process.env.COPILOTISLAND_BRIDGE || {{bridgeLiteral}};

            function hookEventName(type) {
              switch (type) {
                case "session.created": return "SessionStart";
                case "session.deleted": return "SessionEnd";
                case "message.part.updated": return "PreToolUse";
                case "permission.asked": return "PermissionRequest";
                case "question.asked": return "PermissionRequest";
                case "session.status": return "Stop";
                default: return "SessionUpdate";
              }
            }

            function sessionId(event) {
              const props = event?.properties || {};
              const raw = props.sessionID || props.info?.id || props.part?.sessionID || props.id || "opencode";
              return String(raw).startsWith("opencode-") ? String(raw) : `opencode-${raw}`;
            }

            function sendToBridge(event, waitForResponse) {
              return new Promise((resolve) => {
                const name = hookEventName(event?.type);
                const args = ["--source", "opencode", "--event", name, "--session", sessionId(event)];
                const child = spawn(BRIDGE_COMMAND, args, {
                  stdio: ["pipe", "pipe", "ignore"],
                  windowsHide: true,
                });
                let stdout = "";
                child.stdout.on("data", chunk => { stdout += chunk.toString(); });
                child.on("error", () => resolve(null));
                child.on("close", () => {
                  if (!waitForResponse || !stdout.trim()) { resolve(null); return; }
                  try { resolve(JSON.parse(stdout)); } catch { resolve(null); }
                });
                child.stdin.end(JSON.stringify({
                  eventName: name,
                  event,
                  type: event?.type,
                  sessionId: sessionId(event),
                  source: "opencode",
                }));
              });
            }

            export default {
              id: "copilotisland",
              server: async () => ({
                event: async ({ event }) => {
                  const name = hookEventName(event?.type);
                  const waitForResponse = name === "PermissionRequest";
                  await sendToBridge(event, waitForResponse);
                },
              }),
            };
            """;
    }

    private sealed record JsonTopLevelEntry(
        string Key,
        int KeyStart,
        int ValueStart,
        int ValueEnd);

    private sealed record JsonTopLevelDocument(
        int ObjectContentStart,
        int ObjectContentEnd,
        IReadOnlyList<JsonTopLevelEntry> Entries);

    private static string? SetTopLevelJsonValue<T>(string source, string key, T value)
    {
        if (!TryParseTopLevelJsonObject(source, out var document))
        {
            return null;
        }

        var keyIndent = DetectJsonKeyIndent(source, document);
        var serialized = SerializeJsonValue(value, keyIndent);
        if (serialized is null)
        {
            return null;
        }

        var existing = document.Entries.FirstOrDefault(entry => entry.Key == key);
        if (existing is not null)
        {
            return source[..existing.ValueStart] + serialized + source[existing.ValueEnd..];
        }

        var encodedKey = JsonSerializer.Serialize(key);
        var entryText = $"{encodedKey}: {serialized}";
        var closingIndent = DetectJsonClosingIndent(source, document);
        if (document.Entries.Count == 0)
        {
            return source[..document.ObjectContentStart] +
                   Environment.NewLine +
                   keyIndent +
                   entryText +
                   Environment.NewLine +
                   closingIndent +
                   source[document.ObjectContentEnd..];
        }

        var last = document.Entries[^1];
        var suffix = source[last.ValueEnd..];
        var insertion = "," + Environment.NewLine + keyIndent + entryText;
        if (suffix.StartsWith("}", StringComparison.Ordinal))
        {
            insertion += Environment.NewLine + closingIndent;
        }

        return source[..last.ValueEnd] + insertion + suffix;
    }

    private static string? SerializeJsonValue<T>(T value, string keyIndent)
    {
        var raw = JsonSerializer.Serialize(value, JsonOptions);
        var lines = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 1)
        {
            return raw;
        }

        for (var index = 1; index < lines.Length; index++)
        {
            if (lines[index].Length > 0)
            {
                lines[index] = keyIndent + lines[index];
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static bool TryParseTopLevelJsonObject(
        string source,
        out JsonTopLevelDocument document)
    {
        document = new JsonTopLevelDocument(0, 0, []);
        var index = 0;
        SkipJsonWhitespaceAndComments(source, ref index);
        if (index >= source.Length || source[index] != '{')
        {
            return false;
        }

        var objectContentStart = index + 1;
        index++;
        var entries = new List<JsonTopLevelEntry>();

        while (true)
        {
            SkipJsonWhitespaceAndComments(source, ref index);
            if (index >= source.Length)
            {
                return false;
            }

            if (source[index] == '}')
            {
                document = new JsonTopLevelDocument(objectContentStart, index, entries);
                return true;
            }

            if (source[index] != '"')
            {
                return false;
            }

            var keyStart = index;
            if (!ReadJsonString(source, ref index, out var parsedKey))
            {
                return false;
            }

            SkipJsonWhitespaceAndComments(source, ref index);
            if (index >= source.Length || source[index] != ':')
            {
                return false;
            }

            index++;
            SkipJsonWhitespaceAndComments(source, ref index);
            var valueStart = index;
            if (!SkipJsonValue(source, ref index))
            {
                return false;
            }

            var valueEnd = index;
            entries.Add(new JsonTopLevelEntry(parsedKey, keyStart, valueStart, valueEnd));

            SkipJsonWhitespaceAndComments(source, ref index);
            if (index < source.Length && source[index] == ',')
            {
                index++;
                continue;
            }
        }
    }

    private static bool ReadJsonString(string source, ref int index, out string value)
    {
        value = string.Empty;
        if (index >= source.Length || source[index] != '"')
        {
            return false;
        }

        var start = index;
        index++;
        while (index < source.Length)
        {
            if (source[index] == '\\')
            {
                index += 2;
                continue;
            }

            if (source[index] == '"')
            {
                index++;
                try
                {
                    value = JsonSerializer.Deserialize<string>(source[start..index]) ?? string.Empty;
                    return true;
                }
                catch (JsonException)
                {
                    return false;
                }
            }

            index++;
        }

        return false;
    }

    private static bool SkipJsonValue(string source, ref int index)
    {
        SkipJsonWhitespaceAndComments(source, ref index);
        if (index >= source.Length)
        {
            return false;
        }

        if (source[index] == '"')
        {
            return ReadJsonString(source, ref index, out _);
        }

        if (source[index] is '{' or '[')
        {
            return SkipJsonContainer(source, ref index);
        }

        if (source[index] is 't' or 'f' or 'n')
        {
            while (index < source.Length && char.IsLetter(source[index]))
            {
                index++;
            }

            return true;
        }

        if (source[index] is '-' or '+' || char.IsDigit(source[index]))
        {
            while (index < source.Length &&
                   (char.IsDigit(source[index]) ||
                    source[index] is '.' or 'e' or 'E' or '-' or '+'))
            {
                index++;
            }

            return true;
        }

        return false;
    }

    private static bool SkipJsonContainer(string source, ref int index)
    {
        var stack = new Stack<char>();
        while (index < source.Length)
        {
            SkipJsonWhitespaceAndComments(source, ref index);
            if (index >= source.Length)
            {
                break;
            }

            var current = source[index];
            if (current == '"')
            {
                if (!ReadJsonString(source, ref index, out _))
                {
                    return false;
                }

                continue;
            }

            if (current == '{')
            {
                stack.Push('}');
                index++;
                continue;
            }

            if (current == '[')
            {
                stack.Push(']');
                index++;
                continue;
            }

            if ((current == '}' || current == ']') && stack.Count > 0 && stack.Peek() == current)
            {
                stack.Pop();
                index++;
                if (stack.Count == 0)
                {
                    return true;
                }

                continue;
            }

            index++;
        }

        return stack.Count == 0;
    }

    private static void SkipJsonWhitespaceAndComments(string source, ref int index)
    {
        while (index < source.Length)
        {
            if (char.IsWhiteSpace(source[index]))
            {
                index++;
                continue;
            }

            if (source[index] == '/' && index + 1 < source.Length && source[index + 1] == '/')
            {
                index += 2;
                while (index < source.Length && source[index] != '\n')
                {
                    index++;
                }

                continue;
            }

            if (source[index] == '/' && index + 1 < source.Length && source[index + 1] == '*')
            {
                index += 2;
                while (index + 1 < source.Length)
                {
                    if (source[index] == '*' && source[index + 1] == '/')
                    {
                        index += 2;
                        break;
                    }

                    index++;
                }

                continue;
            }

            break;
        }
    }

    private static string DetectJsonKeyIndent(string source, JsonTopLevelDocument document)
    {
        var keyStart = document.Entries.Count > 0 ? document.Entries[0].KeyStart : document.ObjectContentEnd;
        var lineStart = keyStart;
        while (lineStart > 0 && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        var indent = source[lineStart..keyStart];
        return indent.All(character => character is ' ' or '\t') ? indent : "  ";
    }

    private static string DetectJsonClosingIndent(string source, JsonTopLevelDocument document)
    {
        var lineStart = document.ObjectContentEnd;
        while (lineStart > 0 && source[lineStart - 1] != '\n')
        {
            lineStart--;
        }

        var indent = source[lineStart..document.ObjectContentEnd];
        return indent.All(character => character is ' ' or '\t') ? indent : string.Empty;
    }

    private static string StripJsonComments(string contents)
    {
        var builder = new StringBuilder(contents.Length);
        var inString = false;
        var escaped = false;
        for (var index = 0; index < contents.Length; index++)
        {
            var current = contents[index];
            if (inString)
            {
                builder.Append(current);
                if (escaped)
                {
                    escaped = false;
                }
                else if (current == '\\')
                {
                    escaped = true;
                }
                else if (current == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (current == '"')
            {
                inString = true;
                builder.Append(current);
                continue;
            }

            if (current == '/' && index + 1 < contents.Length && contents[index + 1] == '/')
            {
                index += 2;
                while (index < contents.Length && contents[index] != '\n')
                {
                    index++;
                }

                if (index < contents.Length)
                {
                    builder.Append(contents[index]);
                }

                continue;
            }

            if (current == '/' && index + 1 < contents.Length && contents[index + 1] == '*')
            {
                index += 2;
                while (index + 1 < contents.Length)
                {
                    if (contents[index] == '*' && contents[index + 1] == '/')
                    {
                        index++;
                        break;
                    }

                    if (contents[index] is '\r' or '\n')
                    {
                        builder.Append(contents[index]);
                    }

                    index++;
                }

                continue;
            }

            builder.Append(current);
        }

        return builder.ToString();
    }

    private static bool IsInstalled(
        WindowsProviderHookDefinition provider,
        string configPath,
        string bridgeCommand)
    {
        if (provider.Format == WindowsHookFormat.ClineFiles)
        {
            return provider.Events.All(hookEvent =>
            {
                var filePath = Path.Combine(configPath, hookEvent.Name);
                return File.Exists(filePath) && ContainsManagedMarker(File.ReadAllText(filePath));
            });
        }

        if (provider.Format == WindowsHookFormat.OpenCodePlugin)
        {
            return IsOpenCodePluginInstalled(configPath);
        }

        if (!File.Exists(configPath))
        {
            return false;
        }

        if (provider.Format == WindowsHookFormat.KimiToml)
        {
            var contents = File.ReadAllText(configPath);
            return provider.Events.All(hookEvent => KimiTomlContainsHook(contents, hookEvent.Name));
        }

        if (provider.Format == WindowsHookFormat.TraeCliYaml)
        {
            return TraeCliYamlContainsManagedHook(File.ReadAllText(configPath), provider.Source);
        }

        var root = ReadJsonObject(configPath);
        if (root[provider.ConfigKey] is not JsonObject hooks)
        {
            return false;
        }

        return provider.Events.All(hookEvent =>
            hooks[hookEvent.Name] is not null && JsonContainsManagedHook(hooks[hookEvent.Name]));
    }

    private static bool ShouldPreservePartialHooks(WindowsProviderHookDefinition provider, string configPath)
    {
        if (!File.Exists(configPath) ||
            provider.Format is WindowsHookFormat.KimiToml
                or WindowsHookFormat.ClineFiles
                or WindowsHookFormat.TraeCliYaml
                or WindowsHookFormat.OpenCodePlugin)
        {
            return false;
        }

        var root = ReadJsonObject(configPath);
        if (root[provider.ConfigKey] is not JsonObject hooks)
        {
            return false;
        }

        return provider.Events.Any(hookEvent =>
            hooks[hookEvent.Name] is not null && JsonContainsManagedHook(hooks[hookEvent.Name]));
    }

    private static void RemoveManagedJsonHooks(JsonObject hooks)
    {
        foreach (var key in hooks.Select(pair => pair.Key).ToArray())
        {
            if (hooks[key] is JsonArray array)
            {
                RemoveManagedArrayItems(array);
                if (array.Count == 0)
                {
                    hooks.Remove(key);
                }
            }
            else if (hooks[key] is JsonObject obj && JsonContainsManagedHook(obj))
            {
                hooks.Remove(key);
            }
        }
    }

    private static void RemoveManagedArrayItems(JsonArray array)
    {
        for (var index = array.Count - 1; index >= 0; index--)
        {
            if (JsonContainsManagedHook(array[index]))
            {
                array.RemoveAt(index);
            }
        }
    }

    private static bool JsonContainsManagedHook(JsonNode? node)
    {
        return node switch
        {
            JsonObject obj => obj.Any(pair =>
                (pair.Value is JsonValue value && ContainsManagedMarker(value.ToJsonString()))
                || JsonContainsManagedHook(pair.Value)),
            JsonArray array => array.Any(JsonContainsManagedHook),
            JsonValue value => ContainsManagedMarker(value.ToJsonString()),
            _ => false,
        };
    }

    private static JsonObject ReadJsonObject(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var contents = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(contents))
        {
            return [];
        }

        return JsonNode.Parse(contents) as JsonObject
            ?? throw new JsonException($"Expected a JSON object in {path}.");
    }

    private static void WriteJsonObject(string path, JsonObject root)
    {
        File.WriteAllText(path, root.ToJsonString(JsonOptions) + Environment.NewLine, Encoding.UTF8);
    }

    private static JsonObject GetOrCreateObject(JsonObject root, string key)
    {
        if (root[key] is JsonObject obj)
        {
            return obj;
        }

        obj = [];
        root[key] = obj;
        return obj;
    }

    private static string BuildBridgeCommand(string bridgeCommand, string source)
    {
        return $"{QuoteCommand(bridgeCommand)} --source {source}";
    }

    private static string QuoteCommand(string command)
    {
        return command.Contains(' ', StringComparison.Ordinal) || command.Contains('\t', StringComparison.Ordinal)
            ? $"\"{command.Replace("\"", "\\\"", StringComparison.Ordinal)}\""
            : command;
    }

    private static string RenderKimiHookBlock(
        WindowsProviderHookDefinition provider,
        WindowsProviderHookEvent hookEvent,
        string bridgeCommand)
    {
        var builder = new StringBuilder();
        builder.AppendLine("[[hooks]]");
        builder.AppendLine($"event = \"{hookEvent.Name}\"");
        builder.AppendLine($"command = \"{BuildBridgeCommand(bridgeCommand, provider.Source).Replace("\"", "\\\"", StringComparison.Ordinal)}\"");
        builder.AppendLine($"timeout = {hookEvent.Timeout}");
        if (hookEvent.Name is "PreToolUse" or "PostToolUse" or "PostToolUseFailure")
        {
            builder.AppendLine("matcher = \".*\"");
        }

        return builder.ToString().TrimEnd();
    }

    private static string RemoveManagedKimiTomlHooks(string contents)
    {
        var lines = NormalizeLines(contents);
        var result = new List<string>();
        var index = 0;
        while (index < lines.Count)
        {
            if (lines[index].Trim() == "[[hooks]]")
            {
                var block = new List<string>();
                var scan = index;
                while (scan < lines.Count)
                {
                    var trimmed = lines[scan].Trim();
                    if (scan > index && trimmed.StartsWith('['))
                    {
                        break;
                    }

                    block.Add(lines[scan]);
                    scan++;
                }

                if (!ContainsManagedMarker(string.Join("\n", block)))
                {
                    result.AddRange(block);
                }

                index = scan;
                continue;
            }

            result.Add(lines[index]);
            index++;
        }

        return string.Join(Environment.NewLine, TrimTrailingBlankLines(result));
    }

    private static string CommentLegacyScalarHooks(string contents)
    {
        var lines = NormalizeLines(contents);
        return string.Join(
            Environment.NewLine,
            lines.Select(line =>
            {
                var trimmed = line.TrimStart();
                return trimmed.StartsWith("hooks =", StringComparison.Ordinal)
                    ? $"# [CopilotIsland] commented out legacy scalar hooks to avoid TOML conflict{Environment.NewLine}# {line}"
                    : line;
            }));
    }

    private static bool KimiTomlContainsHook(string contents, string eventName)
    {
        var lines = NormalizeLines(contents);
        var inBlock = false;
        string? currentEvent = null;
        var hasManagedCommand = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed == "[[hooks]]")
            {
                if (currentEvent == eventName && hasManagedCommand)
                {
                    return true;
                }

                inBlock = true;
                currentEvent = null;
                hasManagedCommand = false;
                continue;
            }

            if (inBlock && trimmed.StartsWith('['))
            {
                if (currentEvent == eventName && hasManagedCommand)
                {
                    return true;
                }

                inBlock = false;
                currentEvent = null;
                hasManagedCommand = false;
            }

            if (!inBlock)
            {
                continue;
            }

            if (trimmed.StartsWith("event =", StringComparison.Ordinal))
            {
                currentEvent = trimmed["event =".Length..].Trim().Trim('"');
            }

            if (trimmed.StartsWith("command =", StringComparison.Ordinal) && ContainsManagedMarker(trimmed))
            {
                hasManagedCommand = true;
            }
        }

        return currentEvent == eventName && hasManagedCommand;
    }

    private static string RenderClineHookScript(string bridgeCommand, string source)
    {
        return $$"""
            @echo off
            setlocal
            "{{bridgeCommand}}" --source {{source}} >nul 2>nul
            echo {"cancel":false}
            """;
    }

    private static void EnableCodexHooksConfig(WindowsHookInstallerOptions options)
    {
        if (!Directory.Exists(options.CodexHomeDirectory))
        {
            return;
        }

        var path = Path.Combine(options.CodexHomeDirectory, "config.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var contents = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        var lines = NormalizeLines(contents);
        for (var index = 0; index < lines.Count; index++)
        {
            if (lines[index].TrimStart().StartsWith("codex_hooks =", StringComparison.Ordinal))
            {
                lines.RemoveAt(index);
                index--;
                continue;
            }

            if (lines[index].TrimStart().StartsWith("hooks =", StringComparison.Ordinal))
            {
                lines[index] = "hooks = true";
                File.WriteAllText(path, string.Join(Environment.NewLine, lines), Encoding.UTF8);
                return;
            }
        }

        var featuresIndex = lines.FindIndex(line => line.Trim() == "[features]");
        if (featuresIndex >= 0)
        {
            lines.Insert(featuresIndex + 1, "hooks = true");
        }
        else
        {
            if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[^1]))
            {
                lines.Add(string.Empty);
            }

            lines.Add("[features]");
            lines.Add("hooks = true");
        }

        File.WriteAllText(path, string.Join(Environment.NewLine, lines), Encoding.UTF8);
    }

    private static bool ProviderExists(
        WindowsProviderHookDefinition provider,
        string configPath,
        WindowsHookInstallerOptions options)
    {
        if (options.CreateMissingProviderConfigs)
        {
            return true;
        }

        if (provider.Format == WindowsHookFormat.ClineFiles)
        {
            return Directory.Exists(configPath) || Directory.Exists(Path.GetDirectoryName(configPath));
        }

        return File.Exists(configPath) || Directory.Exists(Path.GetDirectoryName(configPath));
    }

    private static string ResolveConfigPath(
        WindowsProviderHookDefinition provider,
        WindowsHookInstallerOptions options)
    {
        var root = provider.UsesCodexHome ? options.CodexHomeDirectory : options.HomeDirectory;
        return Path.GetFullPath(Path.Combine(root, provider.RelativeConfigPath));
    }

    private static bool ContainsManagedMarker(string value)
    {
        return value.Contains(ManagedMarker, StringComparison.OrdinalIgnoreCase)
            || value.Contains(LegacyCodeIslandMarker, StringComparison.OrdinalIgnoreCase);
    }

    private static WindowsHookInstallResult Result(
        WindowsProviderHookDefinition provider,
        string configPath,
        WindowsHookInstallStatus status,
        string message)
    {
        return new WindowsHookInstallResult(provider.Name, provider.Source, configPath, status, message);
    }

    private static List<string> NormalizeLines(string contents)
    {
        return contents.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .ToList();
    }

    private static string NormalizeYamlNewlines(string contents)
    {
        return contents.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
    }

    private static int CountLeadingSpaces(string line)
    {
        var count = 0;
        while (count < line.Length && line[count] == ' ')
        {
            count++;
        }

        return count;
    }

    private static IReadOnlyList<string> TrimTrailingBlankLines(List<string> lines)
    {
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }
}
