using Avalonia.Controls;
using Avalonia.Interactivity;
using naget.ViewModels.Settings;

namespace naget.Views.Settings;

public partial class ShortcutKeyView : UserControl
{
	public ShortcutKeyView()
	{
		InitializeComponent();

		ShortcutKeyViewModel vm = new();
		DataContext = vm;
		Loaded += (_, _) => vm.OnLoaded();
		Unloaded += (_, _) => ShortcutKeyViewModel.OnUnloaded();
	}

	private void OnKeyRegisterButtonClick(object? sender, RoutedEventArgs e)
	{
		Focus();
	}
}