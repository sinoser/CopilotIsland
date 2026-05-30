using System.Windows;
using CopilotIsland.App.Settings;

namespace CopilotIsland.App.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(CopilotIslandSettings settings)
    {
        InitializeComponent();
        DataContext = settings;
    }
}
