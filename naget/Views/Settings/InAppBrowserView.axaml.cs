using Avalonia.Controls;

namespace naget.Views.Settings;

public partial class InAppBrowserView : UserControl
{
	public InAppBrowserView()
	{
		InitializeComponent();

		ViewModels.Settings.InAppBrowserViewModel vm = new();
		DataContext = vm;
		Loaded += (_, _) => vm.OnLoaded();
	}
}