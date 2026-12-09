using Avalonia.Controls;
using FluentAvalonia.Core;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Media.Animation;
using FluentAvalonia.UI.Windowing;
using naget.ViewModels;
using System;
using System.Diagnostics;

namespace naget.Views;

public partial class SettingsWindow : FAAppWindow
{
	private readonly FAFrame _contentFrame;

	public SettingsWindow()
	{
		InitializeComponent();

		DataContext = new SettingsWindowViewModel();

		TitleBar.ExtendsContentIntoTitleBar = true;

		// ウィンドウが閉じられる時のイベントをキャンセルしてウィンドウを隠す
		Closing += (_, e) =>
		{
			Hide();
			e.Cancel = true;
		};

		_contentFrame = this.FindControl<FAFrame>("contentFrame")!;
		FANavigationView nv = this.FindControl<FANavigationView>("navigationMenu")!;
		nv.SelectionChanged += OnNavigationMenuSelectionChanged;
		nv.SelectedItem = nv.MenuItems[0];
	}

	private void OnNavigationMenuSelectionChanged(object? sender, FANavigationViewSelectionChangedEventArgs e)
	{
		if (e.SelectedItem is FANavigationViewItem nvi)
		{
			if (nvi.Tag == null) return; // タグがnullの場合は何もしない

			App.Logger.Debug($"Navigation Selected: {nvi.Tag}");

			Type? pageType = nvi.Tag switch
			{
				"SearchView" => typeof(naget.Views.Settings.SearchView),
				"ShortcutKeyView" => typeof(naget.Views.Settings.ShortcutKeyView),
				"InAppBrowserView" => typeof(naget.Views.Settings.InAppBrowserView),
				"AppSettingsView" => typeof(naget.Views.Settings.AppSettingsView),
				_ => null
			};
			if (pageType == null) return;

			_contentFrame.Navigate(pageType, null, new FAEntranceNavigationTransitionInfo());
		}
	}
}
