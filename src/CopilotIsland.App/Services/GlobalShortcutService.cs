using System.Runtime.InteropServices;
using System.Windows.Interop;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.Settings;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WpfApplication = System.Windows.Application;

namespace CopilotIsland.App.Services;

public sealed class GlobalShortcutService(
    ISettingsService settingsService,
    IApplicationCommandService commandService,
    ILogger<GlobalShortcutService> logger) : IShortcutService, IHostedService
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyIdBase = 0x434900;

    private readonly Dictionary<int, ShortcutAction> actionById = [];
    private HwndSource? source;
    private nint windowHandle;

    public IReadOnlyList<ShortcutBinding> GetBindings()
    {
        return settingsService.Current.Shortcuts;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null)
        {
            logger.LogWarning("Global shortcut service skipped because no WPF dispatcher is available.");
            return Task.CompletedTask;
        }

        if (dispatcher.CheckAccess())
        {
            RegisterShortcuts();
        }
        else
        {
            dispatcher.Invoke(RegisterShortcuts);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return Task.CompletedTask;
        }

        if (dispatcher.CheckAccess())
        {
            UnregisterShortcuts();
        }
        else
        {
            dispatcher.Invoke(UnregisterShortcuts);
        }

        return Task.CompletedTask;
    }

    private void RegisterShortcuts()
    {
        var window = WpfApplication.Current?.MainWindow;
        if (window is null)
        {
            logger.LogWarning("Global shortcut service skipped because no main window is available.");
            return;
        }

        windowHandle = new WindowInteropHelper(window).EnsureHandle();
        source = HwndSource.FromHwnd(windowHandle);
        source?.AddHook(WndProc);

        foreach (var binding in GetBindings().Where(binding => binding.Enabled))
        {
            var id = HotkeyIdBase + (int)binding.Action;
            if (RegisterHotKey(windowHandle, id, (uint)binding.Modifiers, (uint)binding.VirtualKey))
            {
                actionById[id] = binding.Action;
                logger.LogInformation("Registered shortcut {ShortcutAction}.", binding.Action);
                continue;
            }

            logger.LogWarning(
                "Failed to register shortcut {ShortcutAction}; Win32 error {Win32Error}.",
                binding.Action,
                Marshal.GetLastWin32Error());
        }
    }

    private void UnregisterShortcuts()
    {
        if (windowHandle != 0)
        {
            foreach (var id in actionById.Keys)
            {
                UnregisterHotKey(windowHandle, id);
            }
        }

        actionById.Clear();
        source?.RemoveHook(WndProc);
        source = null;
        windowHandle = 0;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg != WmHotkey)
        {
            return 0;
        }

        var id = wParam.ToInt32();
        if (!actionById.TryGetValue(id, out var action))
        {
            return 0;
        }

        handled = true;
        commandService.Execute(action);
        return 0;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint hWnd, int id);
}
