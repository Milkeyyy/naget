using Avalonia.Controls;
using naget.ViewModels.Settings;

namespace naget.Views.Settings;

public partial class SearchView : UserControl
{
	public SearchView()
	{
		InitializeComponent();

		SearchViewModel vm = new();
		DataContext = vm;
		Loaded += (_, _) => vm.OnLoaded();
	}
}