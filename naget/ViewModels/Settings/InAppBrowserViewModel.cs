using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using naget.Assets.Locales;
using naget.Models.Config;
using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace naget.ViewModels.Settings;

public partial class InAppBrowserViewModel : ObservableObject
{
	[ObservableProperty]
	private string startPageUrl = string.Empty;

	[ObservableProperty]
	private bool closeTabAfterOpenInDefaultBrowser;

	// 閲覧データの保存先変更は WebView2 (Windows) のみ対応
	public bool IsDataFolderSettingVisible { get; } = OperatingSystem.IsWindows();

	[ObservableProperty]
	private string dataFolderPath = string.Empty;

	[ObservableProperty]
	private bool dataFolderNoteTextIsVisible;

	public ICommand BrowseDataFolderCommand { get; }

	public ICommand ResetDataFolderCommand { get; }

	public ICommand RestartAppCommand { get; }

	private bool ViewIsLoaded;

	// ビューのロード時にコンフィグから読み込んだ値 (再起動が必要かの判定に使用)
	private string loadedDataFolderPath = string.Empty;

	public InAppBrowserViewModel()
	{
		// 閲覧データの保存先フォルダーを選択するコマンド
		BrowseDataFolderCommand = new AsyncRelayCommand(async () =>
		{
			App.Logger.Debug("Execute Browse Data Folder Command");
			IReadOnlyList<IStorageFolder> folders = await App.SettingsWindow!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
			{
				Title = Resources.Settings_InAppBrowser_BrowseDataFolder,
				AllowMultiple = false
			});
			IStorageFolder? folder = folders.Count > 0 ? folders[0] : null;
			if (folder != null)
			{
				DataFolderPath = folder.Path.LocalPath;
			}
		});

		// 閲覧データの保存先を既定に戻すコマンド
		ResetDataFolderCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute Reset Data Folder Command");
			DataFolderPath = string.Empty;
		});

		// アプリケーション再起動コマンド
		RestartAppCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute Restart App Command");
			App.RestartApplication();
		});
	}

	public void OnLoaded()
	{
		App.Logger.Debug("InAppBrowserView Loaded");
		// コンフィグから設定を読み込む
		StartPageUrl = ConfigManager.Config.BrowserWindow.StartPage;
		CloseTabAfterOpenInDefaultBrowser = ConfigManager.Config.BrowserWindow.CloseTabAfterOpenInDefaultBrowser;
		loadedDataFolderPath = ConfigManager.Config.BrowserWindow.DataFolder ?? string.Empty;
		DataFolderPath = loadedDataFolderPath;
		DataFolderNoteTextIsVisible = false;
		ViewIsLoaded = true;
	}

	partial void OnStartPageUrlChanged(string value)
	{
		if (!ViewIsLoaded) return; // ビューがロードされていない場合は処理をスキップ
		App.Logger.Debug($"Start Page Url Changed: {value}");
		// コンフィグのスタートページ設定を更新
		ConfigManager.Config.BrowserWindow.StartPage = value;
	}

	partial void OnCloseTabAfterOpenInDefaultBrowserChanged(bool value)
	{
		if (!ViewIsLoaded) return;
		App.Logger.Debug($"Close Tab After Open In Default Browser Changed: {value}");
		ConfigManager.Config.BrowserWindow.CloseTabAfterOpenInDefaultBrowser = value;
	}

	partial void OnDataFolderPathChanged(string value)
	{
		if (!ViewIsLoaded) return; // ビューがロードされていない場合は処理をスキップ
		App.Logger.Debug($"Data Folder Path Changed: {value}");
		// コンフィグの閲覧データ保存先を更新
		ConfigManager.Config.BrowserWindow.DataFolder = value;
		// 適用には再起動が必要なため、ロード時の値から変更された場合は注意書きを表示する
		DataFolderNoteTextIsVisible = value != loadedDataFolderPath;
	}
}
