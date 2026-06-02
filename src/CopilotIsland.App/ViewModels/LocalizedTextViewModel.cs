using System.ComponentModel;
using CopilotIsland.App.Services.Interfaces;

namespace CopilotIsland.App.ViewModels;

public sealed class LocalizedTextViewModel(ILocalizationService localizationService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => Enum.TryParse<AppText>(key, ignoreCase: false, out var text)
        ? localizationService.Text(text)
        : key;

    public void Refresh()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }
}
