using Avalonia.Controls;
using naget.ViewModels;

namespace naget.Views;

public partial class AboutWindow : Window
{
	public AboutWindow()
	{
		InitializeComponent();

		AboutWindowViewModel vm = new();
		DataContext = vm;
		Loaded += (_, _) => vm.OnLoaded();

		// ウィンドウが閉じられる時のイベントをキャンセルしてウィンドウを隠す
		Closing += (_, e) =>
		{
			Hide();
			e.Cancel = true;
		};
	}
}
