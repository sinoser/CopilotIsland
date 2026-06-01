namespace CopilotIsland.Core;

public sealed record RemoteHostSnapshot
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string Name { get; init; } = "";

    public string Host { get; init; } = "";

    public string User { get; init; } = "";

    public int Port { get; init; } = 22;

    public string? IdentityFile { get; init; }

    public bool AutoConnect { get; init; } = true;

    public string? SshAuthSock { get; init; }

    public string DisplayName => string.IsNullOrWhiteSpace(Name)
        ? $"{User}@{Host}:{Port}"
        : Name;
}

public sealed record RemoteForwardPlan(
    string Executable,
    IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, string> Environment)
{
    public string ToCommandLine()
    {
        return string.Join(" ", [Executable, .. Arguments.Select(QuoteArgument)]);
    }

    private static string QuoteArgument(string value)
    {
        return value.Contains(' ', StringComparison.Ordinal) || value.Contains('\t', StringComparison.Ordinal)
            ? $"\"{value.Replace("\"", "\\\"", StringComparison.Ordinal)}\""
            : value;
    }
}

public static class RemoteForwardPlanner
{
    public static RemoteForwardPlan CreateOpenSshForwardPlan(
        RemoteHostSnapshot host,
        int localPort,
        int remotePort)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host.Host);
        ArgumentException.ThrowIfNullOrWhiteSpace(host.User);

        var arguments = new List<string>
        {
            "-N",
            "-o",
            "ExitOnForwardFailure=yes",
            "-o",
            "ServerAliveInterval=30",
            "-o",
            "ServerAliveCountMax=2",
            "-p",
            host.Port.ToString(),
        };

        if (!string.IsNullOrWhiteSpace(host.IdentityFile))
        {
            arguments.Add("-i");
            arguments.Add(host.IdentityFile);
        }

        arguments.Add("-L");
        arguments.Add($"127.0.0.1:{localPort}:127.0.0.1:{remotePort}");
        arguments.Add($"{host.User}@{host.Host}");

        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(host.SshAuthSock))
        {
            environment["SSH_AUTH_SOCK"] = host.SshAuthSock;
        }

        return new RemoteForwardPlan("ssh", arguments, environment);
    }

    public static RemoteForwardPlan CreateOpenSshReverseForwardPlan(
        RemoteHostSnapshot host,
        int localPort,
        int remotePort)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host.Host);
        ArgumentException.ThrowIfNullOrWhiteSpace(host.User);

        var arguments = new List<string>
        {
            "-N",
            "-T",
            "-o",
            "BatchMode=yes",
            "-o",
            "ExitOnForwardFailure=yes",
            "-o",
            "ServerAliveInterval=30",
            "-o",
            "ServerAliveCountMax=2",
            "-p",
            host.Port.ToString(),
        };

        if (!string.IsNullOrWhiteSpace(host.IdentityFile))
        {
            arguments.Add("-i");
            arguments.Add(host.IdentityFile);
        }

        arguments.Add("-R");
        arguments.Add($"127.0.0.1:{remotePort}:127.0.0.1:{localPort}");
        arguments.Add($"{host.User}@{host.Host}");

        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(host.SshAuthSock))
        {
            environment["SSH_AUTH_SOCK"] = host.SshAuthSock;
        }

        return new RemoteForwardPlan("ssh", arguments, environment);
    }
}

public sealed record RemoteHookInstallPlan(
    string HookScript,
    string OpenCodePluginScript,
    string ConfigureScript);

public static class RemoteHookInstallerPlanner
{
    public const int DefaultRemoteHookPort = 41092;
    public const string RemoteDirectory = "~/.copilotisland";
    public const string HookScriptName = "copilotisland-remote-hook.py";
    public const string OpenCodePluginName = "copilotisland-opencode-remote.js";

    public static RemoteHookInstallPlan CreateInstallPlan(RemoteHostSnapshot host, int remotePort = DefaultRemoteHookPort)
    {
        return new RemoteHookInstallPlan(
            CreateHookScript(host, remotePort),
            CreateOpenCodePluginScript(host),
            CreateConfigureScript(host));
    }

    private static string CreateHookScript(RemoteHostSnapshot host, int remotePort)
    {
        var hostId = JsonString(host.Id);
        var hostName = JsonString(host.DisplayName);
        return $$"""
            #!/usr/bin/env python3
            import argparse
            import json
            import os
            import socket
            import sys

            HOST_ID = {{hostId}}
            HOST_NAME = {{hostName}}
            REMOTE_PORT = {{remotePort}}

            BLOCKING_EVENTS = {
                "permissionrequest",
                "permission_request",
                "pretooluse",
                "pre_tool_use",
                "questionrequest",
                "askuserquestion",
            }

            def _parse_json_or_text(raw):
                raw = raw.strip()
                if not raw:
                    return {}
                try:
                    value = json.loads(raw)
                    return value if isinstance(value, dict) else {"value": value}
                except Exception:
                    return {"message": raw}

            def _is_blocking(event_name):
                normalized = (event_name or "").replace("-", "_").lower()
                return normalized.replace("_", "") in BLOCKING_EVENTS or normalized in BLOCKING_EVENTS

            parser = argparse.ArgumentParser()
            parser.add_argument("--source", default=os.environ.get("COPILOTISLAND_SOURCE", "remote"))
            parser.add_argument("--event", default=os.environ.get("COPILOTISLAND_EVENT", "SessionUpdate"))
            parser.add_argument("--session", default=os.environ.get("COPILOTISLAND_SESSION"))
            args, _ = parser.parse_known_args()

            payload = _parse_json_or_text(sys.stdin.read())
            payload.setdefault("source", args.source)
            payload.setdefault("eventName", args.event)
            if args.session:
                payload.setdefault("sessionId", args.session)
            payload["remoteHostId"] = HOST_ID
            payload["remoteHostName"] = HOST_NAME
            payload.setdefault("cwd", os.getcwd())

            line = json.dumps(payload, separators=(",", ":")) + "\n"
            wait_for_response = _is_blocking(str(payload.get("eventName") or args.event))

            with socket.create_connection(("127.0.0.1", REMOTE_PORT), timeout=5) as sock:
                sock.sendall(line.encode("utf-8"))
                sock.shutdown(socket.SHUT_WR)
                sock.settimeout(None if wait_for_response else 5)
                chunks = []
                while True:
                    chunk = sock.recv(65536)
                    if not chunk:
                        break
                    chunks.append(chunk)

            response = b"".join(chunks).decode("utf-8", errors="replace").strip()
            if response and wait_for_response:
                print(response)
            """;
    }

    private static string CreateOpenCodePluginScript(RemoteHostSnapshot host)
    {
        var hostId = JsonString(host.Id);
        var hostName = JsonString(host.DisplayName);
        return $$"""
            // copilotisland-opencode-remote-plugin - auto-generated by CopilotIsland
            import { spawn } from "node:child_process";

            const HOOK = process.env.COPILOTISLAND_REMOTE_HOOK || `${process.env.HOME}/.copilotisland/copilotisland-remote-hook.py`;
            const HOST_ID = {{hostId}};
            const HOST_NAME = {{hostName}};

            function eventName(type) {
              switch (type) {
                case "session.created": return "SessionStart";
                case "session.deleted": return "SessionEnd";
                case "permission.asked": return "PermissionRequest";
                case "question.asked": return "AskUserQuestion";
                case "session.status": return "Stop";
                default: return "SessionUpdate";
              }
            }

            function sessionId(event) {
              const props = event?.properties || {};
              return String(props.sessionID || props.info?.id || props.part?.sessionID || props.id || HOST_ID);
            }

            function send(event) {
              return new Promise((resolve) => {
                const name = eventName(event?.type);
                const child = spawn("python3", [HOOK, "--source", "opencode", "--event", name, "--session", sessionId(event)], {
                  stdio: ["pipe", "pipe", "ignore"],
                });
                let stdout = "";
                child.stdout.on("data", chunk => { stdout += chunk.toString(); });
                child.on("error", () => resolve(null));
                child.on("close", () => resolve(stdout.trim() ? JSON.parse(stdout) : null));
                child.stdin.end(JSON.stringify({ event, eventName: name, remoteHostId: HOST_ID, remoteHostName: HOST_NAME }));
              });
            }

            export default {
              id: "copilotisland-remote",
              server: async () => ({
                event: async ({ event }) => { await send(event); },
              }),
            };
            """;
    }

    private static string CreateConfigureScript(RemoteHostSnapshot host)
    {
        var hostId = JsonString(host.Id);
        var hostName = JsonString(host.DisplayName);
        return $$"""
            import json
            import os
            import pathlib
            import re
            import shutil

            home = pathlib.Path.home()
            hook = home / ".copilotisland" / "copilotisland-remote-hook.py"
            opencode_plugin = home / ".copilotisland" / "copilotisland-opencode-remote.js"
            host_id = {{hostId}}
            host_name = {{hostName}}

            def _codex_home():
                raw = (os.environ.get("CODEX_HOME") or "").strip()
                return pathlib.Path(os.path.expanduser(raw)) if raw else home / ".codex"

            def _read_json(path):
                if not path.exists():
                    return {}
                try:
                    data = json.loads(path.read_text(encoding="utf-8"))
                    return data if isinstance(data, dict) else {}
                except Exception:
                    return {}

            def _write_json(path, data):
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(json.dumps(data, indent=2, sort_keys=True) + "\n", encoding="utf-8")

            def _command(source, event=None):
                args = f"python3 {hook} --source {source}"
                if event:
                    args += f" --event {event}"
                return args

            def _remove_managed(hooks):
                for key in list(hooks.keys()):
                    entries = hooks.get(key)
                    if not isinstance(entries, list):
                        continue
                    kept = []
                    for entry in entries:
                        text = json.dumps(entry)
                        if "copilotisland-remote-hook.py" not in text and "codeisland-remote-hook.py" not in text:
                            kept.append(entry)
                    if kept:
                        hooks[key] = kept
                    else:
                        hooks.pop(key, None)

            def _install_claude_like(label, root_name, source):
                root = home / root_name
                exe = shutil.which(source) or shutil.which(label.lower())
                if not root.exists() and exe is None:
                    return f"{label} skipped"
                path = root / "settings.json"
                data = _read_json(path)
                hooks = data.get("hooks") if isinstance(data.get("hooks"), dict) else {}
                _remove_managed(hooks)
                normal = [{"hooks": [{"type": "command", "command": _command(source), "timeout": 60}]}]
                matcher = [{"matcher": "*", "hooks": [{"type": "command", "command": _command(source), "timeout": 60}]}]
                long_wait = [{"matcher": "*", "hooks": [{"type": "command", "command": _command(source), "timeout": 86400}]}]
                hooks["UserPromptSubmit"] = normal
                hooks["SessionStart"] = normal
                hooks["SessionEnd"] = normal
                hooks["Stop"] = normal
                hooks["PreToolUse"] = matcher
                hooks["PostToolUse"] = matcher
                hooks["PermissionRequest"] = long_wait
                hooks["Notification"] = matcher
                data["hooks"] = hooks
                _write_json(path, data)
                return f"{label} ok"

            def _ensure_codex_config(path):
                text = path.read_text(encoding="utf-8") if path.exists() else ""
                text = re.sub(r"(?m)^\s*codex_hooks\s*=\s*(true|false)\s*(#.*)?$", "", text)
                if re.search(r"(?m)^\s*hooks\s*=\s*true\s*(#.*)?$", text):
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.write_text(text.rstrip() + "\n", encoding="utf-8")
                    return
                if re.search(r"(?m)^\s*hooks\s*=\s*false\s*(#.*)?$", text):
                    text = re.sub(r"(?m)^\s*hooks\s*=\s*false\s*(#.*)?$", "hooks = true", text)
                elif "[features]" in text:
                    text = text.replace("[features]", "[features]\nhooks = true", 1)
                else:
                    if text and not text.endswith("\n"):
                        text += "\n"
                    text += "\n[features]\nhooks = true\n"
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(text.rstrip() + "\n", encoding="utf-8")

            def _install_codex():
                root = _codex_home()
                if not root.exists() and shutil.which("codex") is None:
                    return "Codex skipped"
                path = root / "hooks.json"
                data = _read_json(path)
                hooks = data.get("hooks") if isinstance(data.get("hooks"), dict) else {}
                _remove_managed(hooks)
                entry = [{"hooks": [{"type": "command", "command": _command("codex"), "timeout": 60}]}]
                for name in ["SessionStart", "UserPromptSubmit", "PreToolUse", "PostToolUse", "Stop", "SessionEnd"]:
                    hooks[name] = entry
                data["hooks"] = hooks
                _write_json(path, data)
                _ensure_codex_config(root / "config.toml")
                return "Codex ok"

            def _strip_json_comments(text):
                return re.sub(r"/\*.*?\*/|//[^\n\r]*", "", text, flags=re.S)

            def _install_opencode():
                root = home / ".config" / "opencode"
                if not root.exists() and shutil.which("opencode") is None:
                    return "OpenCode skipped"
                path = root / "opencode.jsonc"
                if not path.exists():
                    path = root / "opencode.json"
                try:
                    data = json.loads(_strip_json_comments(path.read_text(encoding="utf-8"))) if path.exists() else {}
                    if not isinstance(data, dict):
                        return "OpenCode config unreadable"
                except Exception:
                    return "OpenCode config unreadable"
                plugins = data.get("plugin")
                if not isinstance(plugins, list):
                    plugins = []
                plugins = [p for p in plugins if not (isinstance(p, str) and ("codeisland" in p or "copilotisland" in p or "vibe-island" in p))]
                plugins.append("file://" + str(opencode_plugin))
                data["plugin"] = plugins
                data.setdefault("$schema", "https://opencode.ai/config.json")
                _write_json(path, data)
                return "OpenCode ok"

            def _install_traecli():
                root = home / ".trae"
                if not root.exists() and shutil.which("traecli") is None:
                    return "TraeCli skipped"
                path = root / "traecli.yaml"
                old = path.read_text(encoding="utf-8") if path.exists() else ""
                lines = []
                skip = False
                for line in old.splitlines():
                    if "copilotisland-remote-hook.py" in line or "codeisland-remote-hook.py" in line:
                        skip = True
                        continue
                    if skip and line.startswith("    "):
                        continue
                    skip = False
                    lines.append(line)
                while lines and not lines[-1].strip():
                    lines.pop()
                if lines:
                    lines.append("")
                lines.append("hooks:")
                lines.append("  - type: command")
                lines.append("    command: '" + _command("traecli").replace("'", "''") + "'")
                lines.append("    timeout: '86400s'")
                lines.append("    matchers:")
                for event in ["session_start", "session_end", "user_prompt_submit", "pre_tool_use", "post_tool_use", "permission_request", "notification", "stop"]:
                    lines.append(f"      - event: {event}")
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("\n".join(lines) + "\n", encoding="utf-8")
                return "TraeCli ok"

            results = [
                _install_claude_like("Claude", ".claude", "claude"),
                _install_claude_like("Hermes", ".hermes", "hermes"),
                _install_claude_like("CodeBuddy", ".codebuddy", "codebuddy"),
                _install_codex(),
                _install_traecli(),
                _install_opencode(),
            ]
            print(" | ".join(results))
            """;
    }

    private static string JsonString(string value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value);
    }
}

public sealed class RemoteReconnectBackoff
{
    private readonly TimeSpan initialDelay;
    private readonly TimeSpan maxDelay;
    private int failures;

    public RemoteReconnectBackoff()
        : this(TimeSpan.FromSeconds(2), TimeSpan.FromMinutes(1))
    {
    }

    public RemoteReconnectBackoff(TimeSpan initialDelay, TimeSpan maxDelay)
    {
        this.initialDelay = initialDelay;
        this.maxDelay = maxDelay;
    }

    public TimeSpan NextDelay()
    {
        var multiplier = Math.Pow(2, failures++);
        var delay = TimeSpan.FromMilliseconds(initialDelay.TotalMilliseconds * multiplier);
        return delay <= maxDelay ? delay : maxDelay;
    }

    public void Reset()
    {
        failures = 0;
    }
}

public static class RemoteSessionCleanup
{
    public static IReadOnlyList<IslandEvent> CreateDisconnectEvents(IslandViewState state, string remoteHostId)
    {
        return state.Sessions
            .Where(pair => pair.Value.IsRemote && string.Equals(pair.Value.ProviderSessionId, remoteHostId, StringComparison.Ordinal))
            .Select(pair => (IslandEvent)new SessionRemovedEvent(pair.Key))
            .ToArray();
    }
}
