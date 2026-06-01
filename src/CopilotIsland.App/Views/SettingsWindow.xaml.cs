using System.Windows;
using CopilotIsland.App.ViewModels;

namespace CopilotIsland.App.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
