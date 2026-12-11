using Avalonia.Controls;
using naget.ViewModels.Settings;

namespace naget.Views.Settings;

public partial class AppSettingsView : UserControl
{
	public AppSettingsView()
	{
		InitializeComponent();

		AppSettingsViewModel vm = new();
		DataContext = vm;
		Loaded += async (_, _) => await vm.OnLoadedAsync();
	}
}