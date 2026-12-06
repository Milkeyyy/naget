using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using naget.Assets.Locales;
using naget.Helpers;
using System;
using System.Windows.Input;

namespace naget.ViewModels;

public partial class AccessibilityPermissionWindowViewModel : ObservableObject
{
	private readonly DispatcherTimer permissionCheckTimer;
	private bool liveCheckEnabled;
	private bool hookErrorDetected;

	public static string WindowTitle => Resources.Accessibility_Window_Title + " - " + App.ProductName;

	[ObservableProperty]
	private bool isPermissionGranted;

	[ObservableProperty]
	private bool isHookError;

	[ObservableProperty]
	private string statusText = string.Empty;

	public ICommand RequestPermissionCommand { get; }
	public ICommand OpenSystemSettingsCommand { get; }
	public ICommand RestartCommand { get; }
	public ICommand LaterCommand { get; }
	public ICommand ResetPermissionCommand { get; }

	public AccessibilityPermissionWindowViewModel()
	{
		// 権限が許可されたかどうかを定期的に確認する (ライブ確認が有効な間のみ)
		permissionCheckTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
		permissionCheckTimer.Tick += (_, _) =>
		{
			if (!liveCheckEnabled) return;
			if (App.AccessibilityPermissionWindow?.IsVisible != true) return;
			RefreshPermissionState();
		};
		if (OperatingSystem.IsMacOS()) permissionCheckTimer.Start();

		// アクセシビリティ API へのアクセス許可を要求するコマンド
		RequestPermissionCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Request Accessibility API access");
			HotKeyHelper.RequestAccessibilityApiAccess();

			// 直後にタップ生成の確認をするとプロンプトと競合するため、更新はタイマーに任せる
			liveCheckEnabled = true;
		});

		// システム設定のアクセシビリティ画面を開くコマンド
		OpenSystemSettingsCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Open Accessibility System Settings");
			HotKeyHelper.OpenAccessibilitySystemSettings();
		});

		// アプリケーション再起動コマンド
		RestartCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute Restart App Command");
			App.RestartApplication();
		});

		// 後で(ウィンドウを隠す)コマンド
		LaterCommand = new RelayCommand(() =>
		{
			App.AccessibilityPermissionWindow?.Hide();
		});

		// 一覧に登録されない場合に TCC の登録をリセットして再起動するコマンド
		ResetPermissionCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute ResetPermissionCommand");
			HotKeyHelper.ResetAccessibilityPermission();
			App.RestartApplication();
		});
	}

	public void OnLoaded()
	{
		App.Logger.Debug("AccessibilityPermissionWindow Loaded");
		RefreshPermissionState();
	}

	public void EnableLiveCheck()
	{
		liveCheckEnabled = true;
		RefreshPermissionState();
	}

	public void SetHookError()
	{
		hookErrorDetected = true;
		liveCheckEnabled = true;
	}

	public void RefreshPermissionState()
	{
		bool isEnabled = HotKeyHelper.IsAccessibilityApiEnabled();
		if (!isEnabled && liveCheckEnabled) isEnabled = HotKeyHelper.IsAccessibilityApiEnabledLive();

		bool changed = IsPermissionGranted != isEnabled;

		// 実行中に許可されても libuiohook は以前の判定をキャッシュしているため、
		// ここではホットキーを開始せず再起動を促す
		IsPermissionGranted = isEnabled;
		IsHookError = hookErrorDetected && isEnabled;
		StatusText = IsPermissionGranted ? Resources.Accessibility_Status_Granted : Resources.Accessibility_Status_NotGranted;

		if (changed) HotKeyHelper.NotifyAccessibilityApiStateChanged();
	}
}
