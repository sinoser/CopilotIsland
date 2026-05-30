using Forms = System.Windows.Forms;

namespace CopilotIsland.Windows;

public interface IWindowsTrayIcon : IDisposable
{
    bool IsVisible { get; }

    void Show(string text, IReadOnlyList<WindowsTrayMenuItem> menuItems, Action onDoubleClick);

    void Hide();
}

public sealed record WindowsTrayMenuItem(string Text, Action? Execute)
{
    public bool IsSeparator => Execute is null;

    public static WindowsTrayMenuItem Separator()
    {
        return new WindowsTrayMenuItem(string.Empty, null);
    }
}

public sealed class WindowsTrayIcon : IWindowsTrayIcon
{
    private Forms.NotifyIcon? notifyIcon;
    private bool disposed;

    public bool IsVisible => notifyIcon?.Visible == true;

    public void Show(string text, IReadOnlyList<WindowsTrayMenuItem> menuItems, Action onDoubleClick)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        notifyIcon ??= new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
        };

        notifyIcon.Text = text;
        notifyIcon.ContextMenuStrip?.Dispose();
        notifyIcon.ContextMenuStrip = CreateMenu(menuItems);
        notifyIcon.DoubleClick -= OnDoubleClick;
        notifyIcon.DoubleClick += OnDoubleClick;
        notifyIcon.Visible = true;

        void OnDoubleClick(object? sender, EventArgs args)
        {
            onDoubleClick();
        }
    }

    public void Hide()
    {
        if (notifyIcon is null)
        {
            return;
        }

        notifyIcon.Visible = false;
        notifyIcon.ContextMenuStrip?.Dispose();
        notifyIcon.Dispose();
        notifyIcon = null;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        Hide();
        disposed = true;
    }

    private static Forms.ContextMenuStrip CreateMenu(IReadOnlyList<WindowsTrayMenuItem> items)
    {
        var menu = new Forms.ContextMenuStrip();
        foreach (var item in items)
        {
            if (item.IsSeparator)
            {
                menu.Items.Add(new Forms.ToolStripSeparator());
                continue;
            }

            var menuItem = new Forms.ToolStripMenuItem(item.Text);
            menuItem.Click += (_, _) => item.Execute?.Invoke();
            menu.Items.Add(menuItem);
        }

        return menu;
    }
}

