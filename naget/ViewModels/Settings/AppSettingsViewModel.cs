using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using naget.Assets.Locales;
using naget.Helpers;
using naget.Models.Config;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace naget.ViewModels.Settings;

public partial class AppSettingsViewModel : ObservableObject
{
	private bool ViewIsLoaded;

	[ObservableProperty]
	private bool languageNoteTextIsVisible;

	public ICommand RestartAppCommand { get; }

	#region テーマ設定関連
	public static ReadOnlyCollection<string> ThemeList => ConfigClass.ThemeList;

	[ObservableProperty]
	private string selectedTheme = string.Empty;
	#endregion

	#region 言語設定関連
	public static ReadOnlyCollection<Language> LanguageList => ConfigClass.LanguageList;

	[ObservableProperty]
	private Language selectedLanguage = LanguageList[0];
	#endregion

	#region スタートアップ関連
	[ObservableProperty]
	private bool startupEnabled;

	[ObservableProperty]
	private bool startupBusy = true;

	[ObservableProperty]
	private bool startupErrorIsVisible;
	#endregion

	#region アップデート関連
	public ICommand CheckUpdateCommand { get; }

	public static bool IsUpdateChannelVisible => !PackageHelper.IsPackaged();

	public ReadOnlyCollection<UpdateChannelOption> UpdateChannelList { get; }

	[ObservableProperty]
	private UpdateChannelOption selectedUpdateChannel = null!;
	#endregion

	public static bool IsDonationVisible => !PackageHelper.IsPackaged();

	public ICommand AboutClickCommand { get; }

	public AppSettingsViewModel()
	{
		// アプリケーション再起動コマンド
		RestartAppCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute Restart App Command");
			App.RestartApplication();
		});

		// アップデートチェックコマンド
		CheckUpdateCommand = new AsyncRelayCommand(() => App.Updater.ManualCheck(true));

		List<UpdateChannelOption> updateChannels =
		[
			new("release", Resources.Settings_Update_Channel_Release),
			new("beta", Resources.Settings_Update_Channel_Beta),
			new("nightly", Resources.Settings_Update_Channel_Nightly)
		];
		if (App.ProductReleaseChannel == "alpha" || ConfigManager.Config.UpdateChannel == "alpha")
		{
			updateChannels.Insert(0, new("alpha", Resources.Settings_Update_Channel_Alpha));
		}
		UpdateChannelList = updateChannels.AsReadOnly();
		SelectedUpdateChannel = UpdateChannelList[0];

		// アプリケーション情報表示コマンド
		AboutClickCommand = new RelayCommand(() =>
		{
			App.AboutWindow!.ShowDialog(App.SettingsWindow!);
		});
	}

	public async Task OnLoadedAsync()
	{
		App.Logger.Debug("AppSettingsView Loaded");

		ViewIsLoaded = false;

		// テーマ
		// コンフィグのテーマ設定から該当するテーマを取得して選択中テーマに設定する
		SelectedTheme = ThemeList.FirstOrDefault(t => t == ConfigManager.Config.Theme) ?? ThemeList[0];

		// 言語
		// コンフィグの言語設定から該当する言語を取得して選択中言語に設定する
		SelectedLanguage = LanguageList.FirstOrDefault(l => l.Code == ConfigManager.Config.Language) ?? LanguageList[0];
		// ローカライズ設定の言語と選択リストの言語が異なる場合は注意書きテキストを表示する
		LanguageNoteTextIsVisible = SelectedLanguage.Code != Assets.Locales.Resources.Culture.Name;

		// スタートアップ
		StartupBusy = true;
		StartupEnabled = await StartupManager.GetEnabledAsync();
		StartupBusy = false;

		SelectedUpdateChannel = UpdateChannelList.FirstOrDefault(c => c.Code == Updater.GetEffectiveChannel()) ?? UpdateChannelList[UpdateChannelList.Count - 1];

		ViewIsLoaded = true;
	}

	/// <summary>
	/// テーマが変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnSelectedThemeChanged(string value)
	{
		if (!ViewIsLoaded) return; // ビューがロードされていない場合は処理をスキップ
		App.Logger.Debug($"Selected Theme Changed: {value}");
		// アプリ全体のテーマを変更
		App.ChangeTheme(value);
		// コンフィグのテーマ設定を更新
		ConfigManager.Config.Theme = value;
	}

	/// <summary>
	/// 言語が変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnSelectedLanguageChanged(Language value)
	{
		if (!ViewIsLoaded) return; // ビューがロードされていない場合は処理をスキップ
		App.Logger.Debug($"Selected Language Changed: {value.DisplayName} ({value.Code})");
		// ローカライズ設定の言語と選択リストの言語が異なる場合は注意書きテキストを表示する
		LanguageNoteTextIsVisible = value.Code != Assets.Locales.Resources.Culture.Name;
		// コンフィグの言語設定を更新
		ConfigManager.Config.Language = value.Code;
	}

	partial void OnSelectedUpdateChannelChanged(UpdateChannelOption value)
	{
		if (!ViewIsLoaded) return;
		App.Logger.Debug($"Selected Update Channel Changed: {value.Code}");
		ConfigManager.Config.UpdateChannel = value.Code;
		ConfigManager.Save();
	}

	/// <summary>
	/// スタートアップ設定が変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnStartupEnabledChanged(bool value)
	{
		_ = UpdateStartupEnabledAsync(value);
	}

	private async Task UpdateStartupEnabledAsync(bool value)
	{
		if (!ViewIsLoaded || StartupBusy) return;
		App.Logger.Debug($"Selected Startup Changed: {value}");
		StartupBusy = true;
		try
		{
			if (!await StartupManager.SetEnabledAsync(value))
			{
				StartupErrorIsVisible = true;
				StartupEnabled = !value;
			}
			else
			{
				StartupErrorIsVisible = false;
			}
		}
		catch (Exception ex)
		{
			App.Logger.Error($"Failed to change startup setting: {ex.Message}");
			StartupErrorIsVisible = true;
		}
		finally
		{
			StartupBusy = false;
		}
	}
}
