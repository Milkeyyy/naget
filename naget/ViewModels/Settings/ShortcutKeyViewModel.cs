using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentAvalonia.UI.Controls;
using naget.Assets.Locales;
using naget.Helpers;
using naget.Models.Config;
using naget.Models.Config.HotKey;
using naget.Models.SearchEngine;
using naget.Services;
using naget.Views.Dialog;
using naget.Views.Settings;
using SharpHook.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace naget.ViewModels.Settings;

public partial class ShortcutKeyViewModel : ObservableObject
{
	#region プリセット
	/// <summary>
	/// プリセットの一覧 (リストの一覧へバインドされるオブジェクト)
	/// </summary>
	[ObservableProperty]
	private ReadOnlyCollection<HotKeyGroup> hotKeyPresetList = new([]);
	/// <summary>
	/// 選択中のプリセットのオブジェクト (HotKeyGroup) (リストの選択項目へバインドされるオブジェクト)
	/// </summary>
	[ObservableProperty]
	private HotKeyGroup? selectedPresetItem;
	/// <summary>
	/// 選択中のプリセットのインデックス
	/// </summary>
	[ObservableProperty]
	private int selectedPresetIndex;
	/// <summary>
	/// 選択中のプリセットの名前
	/// </summary>
	public string SelectedPresetName { get { if (SelectedPresetItem != null) return SelectedPresetItem.Name; else return string.Empty; } }
	/// <summary>
	/// 選択中のプリセットのID
	/// </summary>
	public string SelectedPresetId { get { if (SelectedPresetItem != null) return SelectedPresetItem.Id; else return string.Empty; } }
	/// <summary>
	/// プリセット作成コマンド
	/// </summary>
	public ICommand PresetCreateCommand { get; }
	/// <summary>
	/// プリセット名称変更コマンド
	/// </summary>
	public ICommand PresetRenameCommand { get; }
	/// <summary>
	/// プリセット削除コマンド
	/// </summary>
	public ICommand PresetDeleteCommand { get; }
	#endregion

	#region キー登録
	/// <summary>
	/// 登録されたキーの一覧
	/// </summary>
	[ObservableProperty]
	private ReadOnlyCollection<string> registeredKeys = new([]);
	/// <summary>
	/// キーの代わりに表示するメッセージ
	/// </summary>
	[ObservableProperty]
	private string registeredKeysMessage = string.Empty;
	/// <summary>
	/// キーの登録待ちかどうか
	/// </summary>
	[ObservableProperty]
	private bool isWaitingForKey;
	/// <summary>
	/// 登録されたキーが存在するかどうか
	/// </summary>
	public bool HasRegisteredKeys => RegisteredKeys.Count > 0;
	/// <summary>
	/// キー登録ボタンのテキスト
	/// </summary>
	[ObservableProperty]
	private string keyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
	/// <summary>
	/// キー登録ボタンのアイコン
	/// </summary>
	[ObservableProperty]
	private string keyRegisterButtonIcon = "PlayFilled";
	/// <summary>
	/// キー登録モードかどうか
	/// </summary>
	[ObservableProperty]
	private bool keyRegistrationMode;
	/// <summary>
	/// キー登録コマンド
	/// </summary>
	public ICommand KeyRegisterCommand { get; }
	/// <summary>
	/// キー登録終了コマンド
	/// </summary>
	public ICommand KeyRegisterEndCommand { get; }
	/// <summary>
	/// キー登録キャンセルコマンド
	/// </summary>
	public ICommand KeyRegisterCancelCommand { get; }
	#endregion

	#region ホットキーアクション
	/// <summary>
	/// アクションの一覧 (リストの一覧へバインドされるオブジェクト)
	/// </summary>
	public static ReadOnlyCollection<HotKeyAction> HotKeyActionList { get { return HotKeyAction.Actions; } }
	/// <summary>
	/// 選択中のアクションのオブジェクト (リストの選択項目へバインドされるオブジェクト)
	/// </summary>
	[ObservableProperty]
	private HotKeyAction? selectedActionItem;
	/// <summary>
	/// 選択中のアクションのタイプ
	/// </summary>
	public HotKeyActionType SelectedActionType {
		get { return SelectedActionItem!.ActionType; }
		set { SelectedActionItem = HotKeyAction.GetActionByType(value); } // アクションのタイプが変更されたら選択中のアクションのオブジェクトも変更する
	}
	/// <summary>
	/// 選択中のアクションのインデックス
	/// </summary>
	[ObservableProperty]
	private int selectedActionIndex;
	/// <summary>
	/// 選択中のプリセットのアクション
	/// </summary>
	public HotKeyAction? PresetAction { get { return SelectedPresetItem?.Action; } }
	#endregion

	#region アクション: 検索エンジン
	/// <summary>
	/// 検索エンジンの一覧 (リストの一覧へバインドされるオブジェクト)
	/// </summary>
	public static ReadOnlyCollection<SearchEngineClass> SearchEngineList { get { return SearchEngineManager.EngineList; } }
	/// <summary>
	/// 選択中の検索エンジン (リストの選択項目へバインドされるオブジェクト)
	/// </summary>
	[ObservableProperty]
	private SearchEngineClass? selectedSearchEngineItem;
	/// <summary>
	/// 選択中の検索エンジンのインデックス
	/// </summary>
	[ObservableProperty]
	private int searchEngineListSelectedIndex;
	/// <summary>
	/// 検索エンジンのリストを表示するかどうか
	/// </summary>
	[ObservableProperty]
	private bool searchEngineListIsVisible;
	#endregion

	public bool ViewIsLoaded { get; set; }
	public bool HotKeyPresetListLoaded { get; set; }
	public bool HotKeyPresetLoaded { get; set; }
	public bool HotKeyActionLoaded { get; set; }
	public bool HotKeyActionSearchEngineLoaded { get; set; }

	[ObservableProperty]
	private bool accessibilityWarningIsVisible;

	public ICommand ExitCommand { get; }
	public ICommand OpenAccessibilityPermissionDialogCommand { get; }

	public ShortcutKeyViewModel()
	{
		// アクセシビリティ権限の状態が変わったら注意書きを更新する
		HotKeyHelper.AccessibilityApiStateChanged += OnAccessibilityApiStateChanged;

		// プリセット作成コマンド
		PresetCreateCommand = new AsyncRelayCommand(ShowInputDialogAsync);

		// プリセット名称変更コマンド
		PresetRenameCommand = new AsyncRelayCommand(ShowPresetRenameDialogAsync);

		// プリセット削除コマンド
		PresetDeleteCommand = new AsyncRelayCommand(ShowPresetDeleteDialogAsync);

		// キー登録コマンド
		KeyRegisterCommand = new AsyncRelayCommand(async () =>
		{
			App.Logger.Debug("Execute KeyRegisterCommand");
			App.Logger.Debug("- KeyRegistrationMode: " + KeyRegistrationMode);
			if (KeyRegistrationMode)
			{
				App.Logger.Debug("End Key Registration");
				// キー登録モードを終了する
				HotKeyHelper.EndKeyRegistration();
				KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
				KeyRegisterButtonIcon = "PlayFilled";
			}
			else
			{
				App.Logger.Debug("Start Key Registration");
				// キー登録モードに入る
				KeyRegistrationMode = true;
				// キーが押されるたびに押された(登録される)キーを表示する
				Progress<HotKeyRegistrationProgress> progress = new(state =>
				{
					ShowRegistrationProgress(state);
				});
				// キー登録を開始する
				await HotKeyHelper.StartKeyRegistrationAsync(SelectedPresetId, progress);
				KeyRegistrationMode = false;
			}
		});

		// キー登録終了コマンド
		KeyRegisterEndCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute KeyRegisterEndCommand");
			App.Logger.Debug("- KeyRegistrationMode: " + KeyRegistrationMode);
			if (KeyRegistrationMode)
			{
				App.Logger.Debug("End Key Registraion");
				HotKeyHelper.EndKeyRegistration();
				KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
				KeyRegisterButtonIcon = "PlayFilled";
			}
		});

		// キー登録キャンセルコマンド
		KeyRegisterCancelCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute KeyRegisterCancelCommand");
			App.Logger.Debug("- KeyRegistrationMode: " + KeyRegistrationMode);
			if (KeyRegistrationMode)
			{
				App.Logger.Debug("Cancel Key Registraion");
				HotKeyHelper.CancelKeyRegistration();
				KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
				KeyRegisterButtonIcon = "PlayFilled";
				// 現在登録されているキーを表示し直す
				ShowRegisteredKeys(SelectedPresetItem);
			}
		});

		// アクセシビリティ権限の設定画面を開くコマンド
		OpenAccessibilityPermissionDialogCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Execute OpenAccessibilityPermissionDialogCommand");
			WindowService.ShowAccessibilityPermissionWindow();
		});

		ExitCommand = new RelayCommand(() =>
		{
			Environment.Exit(0);
		});
	}

	public void OnLoaded()
	{
		App.Logger.Debug("ShortcutKeyView Loaded");

		ShowRegisteredKeys(null);
		KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
		KeyRegisterButtonIcon = "PlayFilled";

		ViewIsLoaded = true;

		// アクセシビリティ権限が許可されていない場合は注意書きを表示する
		AccessibilityWarningIsVisible = !HotKeyHelper.IsAccessibilityApiEnabled();

		// プリセット等を読み込む 登録されているプリセットの個数が0の場合はnull
		LoadPresetList();
	}

	public static void OnUnloaded()
	{
		App.Logger.Debug("ShortcutKeyView Unloaded");

		// キーの登録をキャンセルする
		HotKeyHelper.CancelKeyRegistration();
	}

	private void ShowRegistrationProgress(HotKeyRegistrationProgress progress)
	{
		if (!progress.IsComplete && progress.Keys.Count == 0)
		{
			RegisteredKeys = new([]);
			RegisteredKeysMessage = Resources.Settings_ShortcutKey_RegisterKeys_PressEscToCancel;
			IsWaitingForKey = false;
			return;
		}

		RegisteredKeys = progress.Keys;
		RegisteredKeysMessage = string.Empty;
		IsWaitingForKey = !progress.IsComplete;
	}

	private void ShowRegisteredKeys(HotKeyGroup? group)
	{
		IsWaitingForKey = false;

		if (group == null)
		{
			RegisteredKeys = new([]);
			RegisteredKeysMessage = string.Empty;
			return;
		}

		if (group.Key == KeyCode.VcUndefined)
		{
			RegisteredKeys = new([]);
			RegisteredKeysMessage = Resources.Settings_ShortcutKey_Preset_NotSet;
			return;
		}

		RegisteredKeys = group.GetKeyNames();
		RegisteredKeysMessage = string.Empty;
	}

	partial void OnRegisteredKeysChanged(ReadOnlyCollection<string> value)
	{
		OnPropertyChanged(nameof(HasRegisteredKeys));
	}

	private void OnAccessibilityApiStateChanged(object? sender, EventArgs e)
	{
		AccessibilityWarningIsVisible = !HotKeyHelper.IsAccessibilityApiEnabled();
	}

	private void LoadPresetList()
	{
		App.Logger.Debug("Load Preset List");

		// プリセットの一覧を取得
		HotKeyPresetList = ConfigManager.HotKeyManager.List;

		HotKeyPresetListLoaded = true;

		// すべての選択リストを初期化
		SelectedPresetIndex = -1;
		SelectedActionIndex = -1;
		SearchEngineListSelectedIndex = -1;
		SelectedPresetItem = null;
		SelectedActionItem = null;
		SelectedSearchEngineItem = null;

		// プリセット一覧が1つ以上の場合は選択リストのインデックスを0に設定する
		if (HotKeyPresetList.Count > 0)
		{
			SelectedPresetIndex = 0;
		}
	}

	private void SaveValue()
	{
		App.Logger.Debug("Save Value");

		if (HotKeyPresetList.Count == 0 || SelectedPresetIndex == -1) return;

		HotKeyAction action = HotKeyPresetList[SelectedPresetIndex].Action;

		// 選択されたプリセットのアクションを設定する
		ConfigManager.HotKeyManager.List[SelectedPresetIndex].ActionType = SelectedActionItem!.ActionType;
		// アクションがウェブ検索の場合は検索エンジンを設定されているものにする
		if (action.ActionType == HotKeyActionType.WebSearch)
		{
			ConfigManager.HotKeyManager.List[SelectedPresetIndex].Action.Property["SearchEngineId"] = SelectedSearchEngineItem!.Id;
		}
	}

	private void LoadSearchEngine()
	{
		if (SelectedPresetItem == null) return;

		App.Logger.Debug("Load Search Engine");
		
		// 検索エンジンを読み込む
		string eid = SelectedPresetItem.Action.Property.GetValueOrDefault(
			"SearchEngineId",
			SearchEngineManager.GetDefaultEngine().Id
		);
		
		App.Logger.Debug(" - SearchEngineId: " + eid);
		
		SearchEngineClass? se = SearchEngineManager.Get(eid);
		if (se != null)
		{
			App.Logger.Debug(" - SearchEngine is not null");
			SelectedSearchEngineItem = se;
		}
		else
		{
			App.Logger.Debug(" - SearchEngine is null");
			SelectedSearchEngineItem = SearchEngineList[0];
		}
	}

	/// <summary>
	/// キー登録モードが変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnKeyRegistrationModeChanged(bool value)
	{
		App.Logger.Debug("KeyRegistrationMode Changed: " + KeyRegistrationMode);
		// キー登録モードが有効になった場合はキー登録ボタンのテキストを変更する
		if (value)
		{
			KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Done;
			KeyRegisterButtonIcon = "Accept";
		}
		else
		{
			KeyRegisterButtonText = Resources.Settings_ShortcutKey_RegisterKeys_Register;
			KeyRegisterButtonIcon = "PlayFilled";
		}
		// 登録されているホットキーを更新する
		if (SelectedPresetIndex >= 0 && SelectedPresetIndex < HotKeyPresetList.Count)
		{
			ShowRegisteredKeys(HotKeyPresetList[SelectedPresetIndex]);
		}
	}

	/// <summary>
	/// 選択されたプリセットが変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnSelectedPresetItemChanged(HotKeyGroup? value)
	{
		App.Logger.Debug("SelectedPresetItem Changed: " + SelectedPresetName);

		KeyRegisterCancelCommand.Execute(null);

		if (value == null)
		{
			App.Logger.Debug("SelectedPresetItem is null");
			ShowRegisteredKeys(null);
			return;
		}

		HotKeyPresetLoaded = false;

		if (!ViewIsLoaded || !HotKeyPresetListLoaded || value == null) return;

		// 選択されたプリセットに登録されているキーを表示する
		ShowRegisteredKeys(value);

		App.Logger.Debug("- Execute");

		// アクションの選択リストをプリセットのアクションにする
		if (value!.Action == null) SelectedActionType = HotKeyActionList[0].ActionType;
		else SelectedActionType = value.ActionType;

		// 選択されたアクションがウェブ検索の場合は検索エンジンのリストを表示する
		SearchEngineListIsVisible = value.Action?.ActionType == HotKeyActionType.WebSearch;

		// アクションがウェブ検索の場合は検索エンジンを設定されているものにする
		if (value.ActionType == HotKeyActionType.WebSearch)
		{
			App.Logger.Debug(" - WebSearch");
			LoadSearchEngine();
		}

		HotKeyPresetLoaded = true;
		
		SaveValue();
	}

	/// <summary>
	/// 選択されたアクションが変更された時の処理
	/// </summary>
	/// <param name="value"></param>
	/// <returns></returns>
	partial void OnSelectedActionItemChanged(HotKeyAction? value)
	{
		App.Logger.Debug("SelectedActionItem Changed: " + value?.Name);

		if (!ViewIsLoaded || !HotKeyPresetListLoaded || value == null) return;

		HotKeyActionLoaded = false;

		if (HotKeyPresetList?.Count != 0 && SelectedPresetItem != null && SearchEngineList != null)
		{
			App.Logger.Debug("- Execute");

			// 選択されたアクションをプリセットに設定する
			SelectedPresetItem.ActionType = value.ActionType;

			// 選択されたアクションがウェブ検索の場合は検索エンジンのリストを表示する
			SearchEngineListIsVisible = SelectedPresetItem.Action.ActionType == HotKeyActionType.WebSearch;

			// アクションがウェブ検索の場合
			if (value.ActionType == HotKeyActionType.WebSearch)
			{
				App.Logger.Debug("- WebSearch");
				LoadSearchEngine();
			}

			HotKeyActionLoaded = true;
		}
		SaveValue();
	}

	partial void OnSearchEngineListIsVisibleChanged(bool value)
	{
		App.Logger.Debug("SearchEngineListIsVisible Changed: " + value);
		HotKeyActionSearchEngineLoaded = false;
	}

	/// <summary>
	/// 選択された検索エンジンが変更された時の処理
	/// </summary>
	partial void OnSelectedSearchEngineItemChanged(SearchEngineClass? value)
	{
		App.Logger.Debug("SelectedSearchEngineItem Changed: " + value?.Id);

		if (!ViewIsLoaded || !HotKeyPresetListLoaded || value == null) return;

		if (HotKeyPresetList?.Count != 0 && SelectedPresetItem != null && SearchEngineList != null)
		{
			// 選択された検索エンジンをアクションに設定する
			if (SelectedActionType == HotKeyActionType.WebSearch)
			{
				SelectedPresetItem.Action.Property["SearchEngineId"] = value.Id;
			}
			SaveValue();
		}
	}

	public async Task ShowInputDialogAsync()
	{
		ShortcutKeyPresetCreatorViewModel vm = new();
		FAContentDialog dialog = new()
		{
			// 作成画面
			Content = new ShortcutKeyPresetCreator
			{ DataContext = vm },

			// タイトル
			Title = Resources.Settings_ShortcutKey_Preset_CreateNewPreset,

			// ボタンのテキスト
			IsSecondaryButtonEnabled = false, // 第二ボタンを無効化
			PrimaryButtonText = Resources.Strings_Ok,
			CloseButtonText = Resources.Strings_Cancel,
			
			// 作成ボタンが押された時の処理
			//PrimaryButtonCommand = command
		};

		FAContentDialogResult result = await dialog.ShowAsync();

		if (result == FAContentDialogResult.Primary)
		{
			App.Logger.Debug("HotKey Preset Create Dialog - User clicked Create");
			if (string.IsNullOrWhiteSpace(vm.PresetName))
			{
				App.Logger.Debug("HotKey Preset Create Dialog - Preset Name is empty");
				await SuperDialog.Info(App.SettingsWindow!, Resources.Settings_ShortcutKey_Preset_CreateNewPreset, Resources.Settings_ShortcutKey_Preset_NameIsEmpty);
				await ShowInputDialogAsync();
				return;
			}
			// プリセットを作成する
			ConfigManager.HotKeyManager.CreateGroup(vm.PresetName);
			// プリセットの一覧を更新
			LoadPresetList();
		}
		else
		{
			App.Logger.Debug("HotKey Preset Create Dialog - User clicked Cancel");
		}
	}

	public async Task ShowPresetRenameDialogAsync()
	{
		if (SelectedPresetItem == null) return;

		string? result = await SuperDialog.Input(Resources.Settings_ShortcutKey_Preset_Dialog_Rename_Title, Resources.Settings_ShortcutKey_Preset_Dialog_Rename_InputTitle);

		// キャンセルボタンが押された場合
		if (result == null) return;

		// 名前が入力されていない場合
		if (string.IsNullOrWhiteSpace(result))
		{
			await SuperDialog.Info(App.SettingsWindow!, Resources.Settings_ShortcutKey_Preset_Dialog_Rename_Title, Resources.Settings_ShortcutKey_Preset_Dialog_Rename_NameIsEmpty);
			await ShowPresetRenameDialogAsync();
			return;
		}

		// 名称変更
		ConfigManager.HotKeyManager.RenameGroup(SelectedPresetItem.Id, result);
		// プリセットの一覧を更新
		LoadPresetList();
	}

	private static readonly CompositeFormat deleteDialogContentDesc = CompositeFormat.Parse(Resources.Settings_ShortcutKey_Preset_Dialog_Delete_Description);
	public async Task ShowPresetDeleteDialogAsync()
	{
		if (SelectedPresetItem == null) return;

		FAContentDialog dialog = new()
		{
			// 説明
			Content = string.Format(null, deleteDialogContentDesc, SelectedPresetItem.Name),

			// タイトル
			Title = Resources.Settings_ShortcutKey_Preset_Dialog_Delete_Title,

			// ボタンのテキスト
			IsSecondaryButtonEnabled = false, // 第二ボタンを無効化
			PrimaryButtonText = Resources.Settings_ShortcutKey_Preset_Dialog_Delete_Confirm,
			CloseButtonText = Resources.Strings_Cancel,
		};

		// ダイアログを表示する
		FAContentDialogResult result = await dialog.ShowAsync();

		if (result == FAContentDialogResult.Primary)
		{
			App.Logger.Debug("Preset Delete Dialog - User clicked Delete");

			// プリセットを削除する
			ConfigManager.HotKeyManager.DeleteGroup(SelectedPresetItem.Id);

			// プリセットを読み込み直す
			LoadPresetList();
		}
		else
		{
			App.Logger.Debug("Preset Delete Dialog - User clicked Cancel");
		}
	}
}
