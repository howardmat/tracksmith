using CommunityToolkit.Mvvm.ComponentModel;

namespace Tracksmith.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title = "Tracksmith";
}
