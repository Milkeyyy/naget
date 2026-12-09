using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentAvalonia.UI.Controls;
using naget.Assets.Locales;
using naget.Models.Config;
using naget.Models.SearchEngine;
using naget.Views.Dialog;
using naget.Views.Settings;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace naget.ViewModels.Settings;

public partial class SearchViewModel : ObservableObject
{
	[ObservableProperty]
	private ReadOnlyCollection<SearchEngineViewModel> searchEngineList = new([]);

	[ObservableProperty]
	private int searchWindowOffsetX;

	[ObservableProperty]
	private int searchWindowOffsetY;

	public ICommand CreateSearchEngineCommand { get; }
	public ICommand ReloadSearchEngineCommand { get; }

	private bool ViewIsLoaded;

	public SearchViewModel()
	{
		// 検索エンジンの作成コマンド
		CreateSearchEngineCommand = new AsyncRelayCommand(ShowInputDialogAsync);

		// 検索エンジンの削除コマンド
		ReloadSearchEngineCommand = new RelayCommand(LoadSearchEngineList);
	}

	public void OnLoaded()
	{
		App.Logger.Debug("SearchView Loaded");
		ViewIsLoaded = false;
		SearchWindowOffsetX = ConfigManager.Config.SearchWindow.OffsetX;
		SearchWindowOffsetY = ConfigManager.Config.SearchWindow.OffsetY;
		LoadSearchEngineList();
		ViewIsLoaded = true;
	}

	partial void OnSearchWindowOffsetXChanged(int value)
	{
		if (!ViewIsLoaded) return;
		App.Logger.Debug($"Search Window Offset X Changed: {value}");
		ConfigManager.Config.SearchWindow.OffsetX = value;
	}

	partial void OnSearchWindowOffsetYChanged(int value)
	{
		if (!ViewIsLoaded) return;
		App.Logger.Debug($"Search Window Offset Y Changed: {value}");
		ConfigManager.Config.SearchWindow.OffsetY = value;
	}

	public void LoadSearchEngineList()
	{
		App.Logger.Debug("Load Search Engine List");
		// 検索エンジンのリストを初期化する
		SearchEngineList = new(SearchEngineManager.EngineList.Select(v => new SearchEngineViewModel(v, ReloadSearchEngineCommand)).ToList());
	}

	public async Task ShowInputDialogAsync()
	{
		SearchEngineDialogContentViewModel vm = new();
		FAContentDialog dialog = new()
		{
			// 作成画面
			Content = new SearchEngineDialogContent
			{ DataContext = vm },

			// タイトル
			Title = Resources.Settings_Search_SearchEngine_Dialog_Add,

			// ボタンのテキスト
			IsSecondaryButtonEnabled = false, // 第二ボタンを無効化
			PrimaryButtonText = Resources.Strings_Ok,
			CloseButtonText = Resources.Strings_Cancel,
		};

		// ダイアログを表示する
		FAContentDialogResult result = await dialog.ShowAsync();

		if (result == FAContentDialogResult.Primary)
		{
			App.Logger.Debug("Search Engine Create Dialog - User clicked Create");
			if (string.IsNullOrWhiteSpace(vm.Name) || string.IsNullOrWhiteSpace(vm.Url))
			{
				App.Logger.Debug("Search Engine Create Dialog - Preset Name or URL is empty");
				await SuperDialog.Info(App.SettingsWindow!, Resources.Settings_Search_SearchEngine_Dialog_Add, Resources.Settings_ShortcutKey_Preset_NameIsEmpty);
				await ShowInputDialogAsync();
				return;
			}
			// プリセットを作成する
			SearchEngineManager.Create(vm.Name, vm.Url);

			// 検索エンジン一覧を読み込み直す
			LoadSearchEngineList();
		}
		else
		{
			App.Logger.Debug("Search Engine Create Dialog - User clicked Cancel");
		}
	}
}

public class SearchEngineViewModel
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Uri { get; set; } = string.Empty;

	public ICommand EditSearchEngineCommand { get; }
	public ICommand DeleteSearchEngineCommand { get; }
	public ICommand ReloadSearchEngineCommand { get; }

	public SearchEngineViewModel(SearchEngineClass searchEngine, ICommand reloadCommand)
	{
		Id = searchEngine.Id;
		Name = searchEngine.Name;
		Uri = searchEngine.Uri;
		ReloadSearchEngineCommand = reloadCommand;

		// 検索エンジンの編集コマンド
		EditSearchEngineCommand = new AsyncRelayCommand(ShowEditDialogAsync);

		// 検索エンジンの削除コマンド
		DeleteSearchEngineCommand = new AsyncRelayCommand(ShowDeleteDialogAsync);
	}

	public async Task ShowEditDialogAsync()
	{
		SearchEngineDialogContentViewModel vm = new();
		FAContentDialog dialog = new()
		{
			// 作成画面
			Content = new SearchEngineDialogContent
			{ DataContext = vm },

			// タイトル
			Title = Resources.Settings_Search_SearchEngine_Dialog_Edit,

			// ボタンのテキスト
			IsSecondaryButtonEnabled = false, // 第二ボタンを無効化
			PrimaryButtonText = Resources.Strings_Ok,
			CloseButtonText = Resources.Strings_Cancel,
		};

		// ダイアログのデータコンテキストに現在の検索エンジンの情報を設定する
		vm.Name = Name;
		vm.Url = Uri;

		// ダイアログを表示する
		FAContentDialogResult result = await dialog.ShowAsync();

		if (result == FAContentDialogResult.Primary)
		{
			App.Logger.Debug("Search Engine Create Dialog - User clicked Create");
			if (string.IsNullOrWhiteSpace(vm.Name) || string.IsNullOrWhiteSpace(vm.Url))
			{
				App.Logger.Debug("Search Engine Create Dialog - Preset Name or URL is empty");
				await SuperDialog.Info(App.SettingsWindow!, Resources.Settings_Search_SearchEngine_Dialog_Edit, Resources.Settings_ShortcutKey_Preset_NameIsEmpty);
				await ShowEditDialogAsync();
				return;
			}

			// 検索エンジンの情報を更新する
			SearchEngineManager.Rename(Id, vm.Name);
			SearchEngineManager.UpdateUri(Id, vm.Url);

			// 検索エンジン一覧を読み込み直す
			ReloadSearchEngineCommand.Execute(null);
		}
		else
		{
			App.Logger.Debug("Search Engine Create Dialog - User clicked Cancel");
		}
	}

	private static readonly CompositeFormat deleteDialogContentDesc = CompositeFormat.Parse(Resources.Settings_Search_SearchEngine_Dialog_Delete_Description);
	public async Task ShowDeleteDialogAsync()
	{
		FAContentDialog dialog = new()
		{
			// 説明
			Content = string.Format(null, deleteDialogContentDesc, Name),

			// タイトル
			Title = Resources.Settings_Search_SearchEngine_Dialog_Delete_Title,

			// ボタンのテキスト
			IsSecondaryButtonEnabled = false, // 第二ボタンを無効化
			PrimaryButtonText = Resources.Settings_Search_SearchEngine_Dialog_Delete_Confirm,
			CloseButtonText = Resources.Strings_Cancel,
		};

		// ダイアログを表示する
		FAContentDialogResult result = await dialog.ShowAsync();

		if (result == FAContentDialogResult.Primary)
		{
			App.Logger.Debug("Search Engine Delete Dialog - User clicked Delete");

			// 検索エンジンを削除する
			bool r = SearchEngineManager.Delete(Id);

			// 削除できなかった場合はダイアログで通知する
			if (!r)
			{
				await SuperDialog.Info(
				App.SettingsWindow!,
				Resources.Settings_Search_SearchEngine_Dialog_Delete_CannotDelete_Title,
				Resources.Settings_Search_SearchEngine_Dialog_Delete_CannotDelete_Description
			);
				return;
			}

			// 検索エンジン一覧を読み込み直す
			ReloadSearchEngineCommand.Execute(null);
		}
		else
		{
			App.Logger.Debug("Search Engine Delete Dialog - User clicked Cancel");
		}
	}
}
