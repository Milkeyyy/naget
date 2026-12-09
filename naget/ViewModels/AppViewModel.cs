using CommunityToolkit.Mvvm.Input;
using naget.Services;
using System.Windows.Input;

namespace naget.ViewModels;

public class AppViewModel
{
	public ICommand OpenAboutCommand { get; }
	public ICommand OpenInAppBrowserWindowCommand { get; }
	public ICommand OpenSettingsWindowCommand { get; }
	public ICommand CheckUpdateCommand { get; }
	public ICommand ExitAppCommand { get; }

	public AppViewModel()
	{
		#region コンテキストメニューの各コマンド
		// About
		OpenAboutCommand = new RelayCommand(() =>
		{
			App.AboutWindow!.Show();
		});
		// アプリ内ブラウザー
		OpenInAppBrowserWindowCommand = new RelayCommand(() =>
		{
			// 既にブラウザーが開いている場合はフォーカス(アクティブに)する
			if (App.BrowserWindow.IsVisible)
			{
				// 一時的に最前面に設定して無理やり手前に持ってくる
				App.BrowserWindow.Topmost = true;
				App.BrowserWindow.Focus(); // フォーカスできないけど一応実行する
				App.BrowserWindow.Topmost = false;
				return;
			}
			// スタートページを開いてウィンドウを表示する
			if (App.BrowserWindow.DataContext is BrowserWindowViewModel bvm && bvm.Tabs.Count == 0)
			{
				bvm.OpenNewTab();
			}
			App.BrowserWindow.Show();
		});
		// 設定画面
		OpenSettingsWindowCommand = new RelayCommand(() =>
		{
			WindowService.ShowSettingsWindow();
		});
		// アップデートチェック
		CheckUpdateCommand = new AsyncRelayCommand(() => App.Updater.ManualCheck());
		// アプリケーション終了
		ExitAppCommand = new RelayCommand(() =>
		{
			App.Exit();
		});
		#endregion
	}
}
