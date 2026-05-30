using CommunityToolkit.Mvvm.ComponentModel;
using CopilotIsland.Core;

namespace CopilotIsland.App.ViewModels;

public sealed partial class QuestionOptionViewModel(QuestionOptionSnapshot option) : ObservableObject
{
    [ObservableProperty]
    private bool isSelected;

    public string Label => option.Label;

    public string Description => option.Description;

    public QuestionOptionSnapshot Option => option;
}
