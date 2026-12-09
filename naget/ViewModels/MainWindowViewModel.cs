using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using naget.Common;
using naget.Helpers;
using naget.Models.SearchEngine;
using naget.Services;
using System;
using System.Windows.Input;

namespace naget.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
	public string ProductNameText { get; } = App.ProductName;
	public string ProductVersionText { get; } = App.ProductVersion;

	[ObservableProperty]
	private string searchWord = string.Empty;

	// 選択中の検索エンジン
	private SearchEngineClass? _currentSearchEngine;

	[ObservableProperty]
	private string? currentSearchEngineName;

	// 検索実行コマンド
	public ICommand SearchCommand { get; }

	/// <summary>
	/// ブラウザーを開いて検索を実行する
	/// </summary>
	private void DoSearch()
	{
		// ブラウザーを表示して検索結果を開く
		WindowService.ShowBrowser(string.Format(_currentSearchEngine!.Uri, SearchWord));
		// 検索画面を閉じる
		WindowService.HideMainWindow();
	}

	/// <summary>
	/// 指定されたIDの検索エンジンを使用して検索を実行する
	/// </summary>
	/// <param name="EngineId">対象となる検索エンジンのID</param>
	public void Search(string? EngineId)
	{
		// 検索エンジンを読み込む
		if (EngineId != null)
		{
			SearchEngineClass? engine = SearchEngineManager.Get(EngineId);
			_currentSearchEngine = engine ?? SearchEngineManager.EngineList[0];
		}
		else
		{
			_currentSearchEngine = SearchEngineManager.EngineList[0];
		}
		// 検索エンジンの名前を更新
		CurrentSearchEngineName = _currentSearchEngine.Name;
		// 検索テキストの内容を消す
		SearchWord = string.Empty;

		// ウィンドウを表示してアクティブにする
		WindowService.ShowMainWindow();

		// ウィンドウを中央に移動する
		WindowService.CenterMainWindow();
	}

	public MainWindowViewModel()
	{
		_currentSearchEngine = SearchEngineManager.EngineList[0];
		SearchCommand = new RelayCommand(DoSearch);
	}
}
