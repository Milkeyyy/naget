using CommunityToolkit.Mvvm.ComponentModel;

namespace naget.ViewModels.Settings;

public partial class SearchEngineDialogContentViewModel : ObservableObject
{
	[ObservableProperty]
	private string name = string.Empty;

	[ObservableProperty]
	private string url = string.Empty;
}
