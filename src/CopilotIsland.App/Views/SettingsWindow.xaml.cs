using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using CopilotIsland.App.Services.Interfaces;
using CopilotIsland.App.ViewModels;
using CopilotIsland.Windows;

namespace CopilotIsland.App.Views;

public partial class SettingsWindow : Window
{
    private const double SidebarMinWidth = 60d;
    private const double SidebarMaxWidth = 200d;
    private const double SidebarCollapseThreshold = 80d;

    private readonly IThemeService themeService;

    public SettingsWindow(SettingsWindowViewModel viewModel, IThemeService themeService)
    {
        InitializeComponent();
        this.themeService = themeService;
        DataContext = viewModel;

        AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler(OnSidebarResize));
        themeService.ThemeChanged += OnThemeChanged;
        Loaded += OnWindowLoaded;
        SizeChanged += OnWindowSizeChanged;
    }

    public static readonly DependencyProperty SidebarWidthProperty = DependencyProperty.Register(
        nameof(SidebarWidth),
        typeof(double),
        typeof(SettingsWindow),
        new PropertyMetadata(SidebarMaxWidth));

    public double SidebarWidth
    {
        get => (double)GetValue(SidebarWidthProperty);
        set => SetValue(SidebarWidthProperty, value);
    }

    public static readonly DependencyProperty IsNavCollapsedProperty = DependencyProperty.Register(
        nameof(IsNavCollapsed),
        typeof(bool),
        typeof(SettingsWindow),
        new PropertyMetadata(false));

    public bool IsNavCollapsed
    {
        get => (bool)GetValue(IsNavCollapsedProperty);
        set => SetValue(IsNavCollapsedProperty, value);
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        ApplyTitleBarTheme(themeService.Current);
        CapTabsHeight();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e) => CapTabsHeight();

    private void CapTabsHeight()
    {
        // The settings window measures its content with unbounded height, which would let each
        // page grow past the window instead of scrolling. Cap the tab host to the arranged height
        // so the per-page ScrollViewers engage.
        if (RootGrid.ActualHeight > 0)
        {
            SettingsTabs.MaxHeight = RootGrid.ActualHeight;
        }
    }

    private void OnThemeChanged(object? sender, AppTheme theme) => ApplyTitleBarTheme(theme);

    private void ApplyTitleBarTheme(AppTheme theme)
    {
        var handle = new WindowInteropHelper(this).Handle;
        WindowThemeInterop.SetImmersiveDarkMode(handle, theme == AppTheme.Dark);
    }

    private void OnSidebarResize(object sender, DragDeltaEventArgs e)
    {
        if (e.OriginalSource is not Thumb { Name: "SidebarResizeThumb" })
        {
            return;
        }

        var width = Math.Clamp(SidebarWidth + e.HorizontalChange, SidebarMinWidth, SidebarMaxWidth);
        SidebarWidth = width;
        IsNavCollapsed = width <= SidebarCollapseThreshold;
        e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        themeService.ThemeChanged -= OnThemeChanged;

        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }

        base.OnClosed(e);
    }
}
