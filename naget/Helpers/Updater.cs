using Avalonia.Controls;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using naget.Assets.Locales;
using naget.Models.Config;
using naget.Services;
using naget.Views.Dialog;
using System;
using System.Text;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;
using System.Linq;

namespace naget.Helpers;

public class Updater
{
	private FATaskDialog downloadDialog;
	private int downloadProgressValue;
	private FATaskDialogProgressState downloadProgressState;

	public Updater()
	{
		// ダイアログの初期化
		downloadDialog = new()
		{
			ShowProgressBar = true,
			XamlRoot = WindowService.GetSettingsWindow()
		};
	}

	public async void Start()
	{
		// Microsoft Store 版はストアが更新を管理するため、Velopack での確認は行わない
		if (PackageHelper.IsPackaged())
		{
			App.Logger.Debug("Store build: update check is delegated to the Microsoft Store.");
			return;
		}

		// バックグラウンドでアップデートを確認
		await CheckAndUpdateAttempt(silent: true);
	}

	public Task ManualCheck(bool showDialog = false)
	{
		// Microsoft Store 版はアプリのストア ページを開く
		if (PackageHelper.IsPackaged())
		{
			PackageHelper.OpenStorePage();
			return Task.CompletedTask;
		}

		return CheckAndUpdateAttempt(silent: !showDialog);
	}

	private async Task CheckAndUpdateAttempt(bool silent)
	{
		try
		{
			string channel = GetEffectiveChannel();
			string url = GetUpdateUrl(channel);
			App.Logger.Debug($"Update URL: {url} (channel: {channel})");

			SimpleWebSource source = new(url);
			UpdateOptions options = new()
			{
				ExplicitChannel = $"{VelopackRuntimeInfo.SystemRid}-{channel}",
				AllowVersionDowngrade = channel != App.ProductReleaseChannel
			};
			UpdateManager mgr = new(source, options);

			var newVersion = await mgr.CheckForUpdatesAsync();

			if (newVersion == null)
			{
				App.Logger.Debug("No updates available.");
				if (!silent)
				{
					await ShowNoUpdateDialog();
				}
				return;
			}

			App.Logger.Debug($"Update available: {newVersion.TargetFullRelease.Version}");

			// Show dialog to user
			if (await ShowUpdateAvailableDialog(newVersion))
			{
				await DownloadAndInstall(mgr, newVersion);
			}
		}
		catch (Exception ex)
		{
			App.Logger.Error($"Update check failed: {ex.Message}");
			if (!silent)
			{
				// エラー表示が必要ならここに追加
			}
		}
	}

	private async Task DownloadAndInstall(UpdateManager mgr, UpdateInfo info)
	{
		try
		{
			InitDownloadDialog();
			Window? window = downloadDialog.XamlRoot as Window;
			if (window != null)
			{
				window.Show();
				var dialogTask = downloadDialog.ShowAsync();

				await mgr.DownloadUpdatesAsync(info, (progress) =>
				{
					// Update progress
					Dispatcher.UIThread.Post(() =>
					{
						downloadProgressValue = progress;
						downloadDialog.SetProgressBarState(downloadProgressValue, FATaskDialogProgressState.Normal);
						downloadDialog.Content = string.Format(null, CompositeFormat.Parse(Resources.Updater_Dialog_Download_Downloading_Description), downloadProgressValue);
					});
				});

				// インストール中
				Dispatcher.UIThread.Post(() =>
				{
					downloadDialog.Title = Resources.Updater_Dialog_Download_Install_Title + " - " + App.ProductName;
					downloadDialog.SubHeader = Resources.Updater_Dialog_Download_Install_Title;
					downloadDialog.Content = Resources.Updater_Dialog_Download_Install_Description;
					if (downloadDialog.Buttons.Count > 0) downloadDialog.Buttons[0].IsEnabled = false; // Disable cancel
				});

				// 少し待機
				await Task.Delay(2000);

				mgr.ApplyUpdatesAndRestart(info);
			}
		}
		catch (Exception ex)
		{
			App.Logger.Error($"Update installation failed: {ex.Message}");
			Dispatcher.UIThread.Post(() =>
			{
				downloadProgressState = FATaskDialogProgressState.Error;
				downloadDialog.SetProgressBarState(downloadProgressValue, downloadProgressState);
				downloadDialog.Content = Resources.Updater_Dialog_Download_Failed_Description;
				downloadDialog.Buttons.Clear();
				downloadDialog.Buttons.Add(new FATaskDialogButton(Resources.Dialog_Button_Close, FATaskDialogStandardResult.Close));
			});
		}
	}

	private void InitDownloadDialog()
	{
		downloadDialog.Title = Resources.Updater_Dialog_Download_Downloading_Title + " - " + App.ProductName;
		downloadDialog.SubHeader = Resources.Updater_Dialog_Download_Downloading_Title;
		downloadDialog.Content = string.Empty;
		downloadDialog.Buttons.Clear();
		downloadDialog.Buttons.Add(new FATaskDialogButton(Resources.Dialog_Button_Cancel, FATaskDialogStandardResult.Cancel));
		downloadDialog.XamlRoot = WindowService.GetSettingsWindow();
		downloadProgressValue = 0;
		downloadProgressState = FATaskDialogProgressState.Normal;
		downloadDialog.SetProgressBarState(0, FATaskDialogProgressState.Normal);
	}

	private static async Task<bool> ShowUpdateAvailableDialog(UpdateInfo info)
	{
		CompositeFormat desc = CompositeFormat.Parse(Resources.Updater_Dialog_UpdateAvailable_VersionInfo);
		FATaskDialog dialog = new()
		{
			Title = Resources.Updater_Dialog_UpdateAvailable_Title + " - " + App.ProductName,
			Header = Resources.Updater_Dialog_UpdateAvailable_Title,
			SubHeader = Resources.Updater_Dialog_UpdateAvailable_Description,
			Content = string.Format(null, desc, App.ProductFullVersion, info.TargetFullRelease.Version.ToFullString()), // Check version property
			Buttons = {
				new FATaskDialogButton(Resources.Dialog_Button_Yes, FATaskDialogStandardResult.Yes),
				new FATaskDialogButton(Resources.Dialog_Button_No, FATaskDialogStandardResult.No)
			},
			XamlRoot = WindowService.GetSettingsWindow()
		};

		Window? window = dialog.XamlRoot as Window;
		if (window != null) window.Show();
		FATaskDialogStandardResult dialogResult = (FATaskDialogStandardResult)await dialog.ShowAsync();

		return dialogResult == FATaskDialogStandardResult.Yes;
	}

	private static async Task ShowNoUpdateDialog()
	{
		CompositeFormat desc = CompositeFormat.Parse(Resources.Updater_Dialog_UpdateNotAvailable_Description);
		await SuperDialog.Info(
			WindowService.GetSettingsWindow()!,
			Resources.Updater_Dialog_UpdateNotAvailable_Title,
			string.Format(null, desc, App.ProductFullVersion)
		);
	}

	public static string GetEffectiveChannel()
	{
		string configured = ConfigManager.Config.UpdateChannel;
		if (string.IsNullOrEmpty(configured)) return App.ProductReleaseChannel;

		return configured switch
		{
			"alpha" => "alpha",
			"beta" => "beta",
			"release" => "release",
			"nightly" => "nightly",
			_ => App.ProductReleaseChannel
		};
	}

	private static string GetUpdateUrl(string channel)
	{
		// 1. コマンドライン引数から URL を探す
		for (int i = 0; i < App.CmdArgs.Length; i++)
		{
			if ((App.CmdArgs[i].Equals("/UpdateUrl", StringComparison.OrdinalIgnoreCase) ||
				 App.CmdArgs[i].Equals("--update-url", StringComparison.OrdinalIgnoreCase)) &&
				i + 1 < App.CmdArgs.Length)
			{
				string url = App.CmdArgs[i + 1];
				App.Logger.Debug($"Using custom Update URL from args: {url}");
				return url;
			}
		}

		// 2. チャネル別のデフォルト URL を返す
		// Velopack はディレクトリの URL を期待する
		string baseUrl = channel switch
		{
			"alpha" => "https://nagetupd.milkeyyy.com/alpha/",
			"beta" => "https://nagetupd.milkeyyy.com/beta/",
			"release" => "https://nagetupd.milkeyyy.com/release/",
			_ => "https://nagetupd.milkeyyy.com/nightly/"
		};
		return baseUrl;
	}
}
