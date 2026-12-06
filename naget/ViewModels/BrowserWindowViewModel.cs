using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using naget.Assets.Locales;
using naget.Helpers;
using naget.Models.BrowserHistory;
using naget.Models.Config;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace naget.ViewModels;

public partial class BrowserWindowViewModel : ObservableObject
{
	[ObservableProperty]
	private string windowTitleText = Resources.Window_InAppBrowser;

	[ObservableProperty]
	private WindowState windowState = WindowState.Normal;

	[ObservableProperty]
	private double width = 1280;

	[ObservableProperty]
	private double height = 720;

	[ObservableProperty]
	private bool addressBoxFocused;

	private readonly Panel webViewHost;

	public ObservableCollection<BrowserTabViewModel> Tabs { get; } = [];

	[ObservableProperty]
	private BrowserTabViewModel? selectedTab;

	[ObservableProperty]
	private bool webViewCanGoBack;

	[ObservableProperty]
	private bool webViewCanGoForward;

	[ObservableProperty]
	private string address = string.Empty;

	public ObservableCollection<BrowserHistoryEntry> HistoryEntries { get; } = [];

	[ObservableProperty]
	private string historyFilter = string.Empty;

	[ObservableProperty]
	private bool hasHistoryEntries;

	[ObservableProperty]
	private bool isHistoryListEmpty = true;

	[ObservableProperty]
	private bool isHistoryClearButtonVisible = true;

	[ObservableProperty]
	private bool isClearHistoryConfirmVisible;

	public ICommand NavigateCommand { get; }

	public ICommand CutCommand { get; }

	public ICommand CopyCommand { get; }

	public ICommand PasteCommand { get; }

	public ICommand UndoCommand { get; }

	public ICommand RedoCommand { get; }

	public ICommand SelectAllCommand { get; }

	public ICommand DeleteCommand { get; }

	public ICommand BackCommand { get; }

	public ICommand ForwardCommand { get; }

	public ICommand ReloadCommand { get; }

	public ICommand OpenInDefaultBrowserCommand { get; }

	public ICommand NewTabCommand { get; }

	public ICommand ShowClearHistoryConfirmCommand { get; }

	public ICommand CancelClearHistoryCommand { get; }

	public ICommand ClearHistoryCommand { get; }

	public BrowserWindowViewModel(Panel host)
	{
		webViewHost = host;

		NavigateCommand = new RelayCommand(() =>
		{
			if (Uri.TryCreate(Address, UriKind.Absolute, out Uri? uri))
			{
				if (SelectedTab is null) OpenNewTab(uri);
				else SelectedTab.Navigate(uri);
			}
		});

		CutCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.Cut();
		});

		CopyCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.Copy();
		});

		PasteCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.Paste();
		});

		UndoCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.Undo();
		});

		RedoCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.Redo();
		});

		SelectAllCommand = new RelayCommand(() =>
		{
			SelectedTab?.WebView.TryGetCommandManager()?.SelectAll();
		});

		DeleteCommand = new AsyncRelayCommand(async () =>
		{
			if (SelectedTab is not null)
			{
				await SelectedTab.WebView.InvokeScript("document.execCommand('delete')");
			}
		});

		BackCommand = new RelayCommand(() =>
		{
			SelectedTab?.GoBack();
		});

		ForwardCommand = new RelayCommand(() =>
		{
			SelectedTab?.GoForward();
		});

		ReloadCommand = new RelayCommand(() =>
		{
			SelectedTab?.Refresh();
		});

		// 既定のブラウザーで開く (信頼境界のため http/https のみ許可)
		OpenInDefaultBrowserCommand = new RelayCommand(() =>
		{
			string url = SelectedTab?.Url ?? string.Empty;
			if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
				(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
			{
				App.Logger.Debug("Open in default browser: " + uri);
				Process.Start(new ProcessStartInfo(uri.ToString())
				{
					UseShellExecute = true
				});

				if (ConfigManager.Config.BrowserWindow.CloseTabAfterOpenInDefaultBrowser && SelectedTab is BrowserTabViewModel tab)
				{
					App.Logger.Debug("Close tab after opening in default browser");
					CloseTab(tab);
				}
			}
			else
			{
				App.Logger.Debug("Open in default browser: Invalid URL: " + url);
			}
		});

		NewTabCommand = new RelayCommand(() =>
		{
			OpenNewTab();
		});

		ShowClearHistoryConfirmCommand = new RelayCommand(() =>
		{
			IsClearHistoryConfirmVisible = true;
			IsHistoryClearButtonVisible = false;
		});

		CancelClearHistoryCommand = new RelayCommand(() =>
		{
			IsClearHistoryConfirmVisible = false;
			IsHistoryClearButtonVisible = true;
		});

		ClearHistoryCommand = new RelayCommand(() =>
		{
			App.Logger.Debug("Clear Browser History");
			BrowserHistoryManager.Clear();
			RefreshHistoryList();
		});
	}

	public void OnWindowOpened()
	{
		App.Logger.Debug("BrowserWindow Opened");

		// ウィンドウの設定を読み込む
		Width = ConfigManager.Config.BrowserWindow.Width;
		Height = ConfigManager.Config.BrowserWindow.Height;
		if (ConfigManager.Config.BrowserWindow.State == WindowState.Minimized) WindowState = WindowState.Normal;
		else WindowState = ConfigManager.Config.BrowserWindow.State;

		// ウィンドウをマウスカーソルが存在するディスプレイの中央へ移動する
		PixelPoint? centerPos = HotKeyHelper.GetCenterScreen(App.BrowserWindow);
		if (centerPos is PixelPoint pos)
		{
			App.BrowserWindow.Position = pos;
		}
	}

	public void OnWindowClosing()
	{
		App.Logger.Debug("BrowserWindow Closed");

		// ウィンドウの設定を保存する
		if (WindowState == WindowState.Normal)
		{
			ConfigManager.Config.BrowserWindow.Width = Width;
			ConfigManager.Config.BrowserWindow.Height = Height;
		}
		ConfigManager.Config.BrowserWindow.State = WindowState;

		foreach (BrowserTabViewModel tab in Tabs.ToArray())
		{
			CloseTab(tab);
		}
	}

	public void OpenNewTab()
	{
		Uri? uri = Uri.TryCreate(ConfigManager.Config.BrowserWindow.StartPage, UriKind.Absolute, out Uri? startPage) ? startPage : null;
		OpenNewTab(uri);
	}

	public void OpenNewTab(Uri? uri)
	{
		BrowserTabViewModel tab = new(uri, OpenNewTab);
		tab.PropertyChanged += Tab_PropertyChanged;
		tab.WebView.IsVisible = false;
		webViewHost.Children.Add(tab.WebView);
		Tabs.Add(tab);
		SelectedTab = tab;
	}

	public void CloseTab(BrowserTabViewModel tab)
	{
		int index = Tabs.IndexOf(tab);
		if (index < 0) return;

		tab.PropertyChanged -= Tab_PropertyChanged;
		tab.WebView.IsVisible = false;
		Tabs.Remove(tab);
		_ = UnloadTabAsync(tab);

		if (Tabs.Count == 0)
		{
			SelectedTab = null;
			Address = string.Empty;
			WindowTitleText = Resources.Window_InAppBrowser;
			WebViewCanGoBack = false;
			WebViewCanGoForward = false;
			App.BrowserWindow.Hide();
			return;
		}

		if (SelectedTab is null || !Tabs.Contains(SelectedTab))
		{
			SelectedTab = Tabs[Math.Min(index, Tabs.Count - 1)];
		}
	}

	private async Task UnloadTabAsync(BrowserTabViewModel tab)
	{
		try
		{
			await tab.UnloadAsync();
		}
		catch (Exception ex)
		{
			App.Logger.Debug("Failed to unload tab: " + ex.Message);
		}
		finally
		{
			webViewHost.Children.Remove(tab.WebView);
		}
	}

	partial void OnSelectedTabChanged(BrowserTabViewModel? value)
	{
		foreach (BrowserTabViewModel tab in Tabs)
		{
			tab.WebView.IsVisible = ReferenceEquals(tab, value);
		}

		if (value is null) return;

		if (!AddressBoxFocused) Address = value.Url;
		WindowTitleText = value.Title;
		WebViewCanGoBack = value.CanGoBack;
		WebViewCanGoForward = value.CanGoForward;
		value.WebView.Focus();
	}

	private void Tab_PropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (sender is not BrowserTabViewModel tab) return;
		if (!ReferenceEquals(tab, SelectedTab)) return;

		if (!AddressBoxFocused) Address = tab.Url;
		WindowTitleText = tab.Title;
		WebViewCanGoBack = tab.CanGoBack;
		WebViewCanGoForward = tab.CanGoForward;
	}

	// アドレスバーのフォーカスが外れたら、入力内容を正規のページURLに戻す
	partial void OnAddressBoxFocusedChanged(bool value)
	{
		if (!value) Address = SelectedTab?.Url ?? string.Empty;
	}

	public void RefreshHistoryList()
	{
		HistoryEntries.Clear();

		IEnumerable<BrowserHistoryEntry> query = BrowserHistoryManager.Entries;
		if (!string.IsNullOrWhiteSpace(HistoryFilter))
		{
			query = query.Where(e =>
				e.Url.Contains(HistoryFilter, StringComparison.OrdinalIgnoreCase) ||
				e.Title.Contains(HistoryFilter, StringComparison.OrdinalIgnoreCase));
		}

		foreach (BrowserHistoryEntry entry in query)
		{
			HistoryEntries.Add(entry);
		}

		HasHistoryEntries = HistoryEntries.Count > 0;
		IsHistoryListEmpty = !HasHistoryEntries;
		IsClearHistoryConfirmVisible = false;
		IsHistoryClearButtonVisible = true;
	}

	public void OpenHistoryEntry(BrowserHistoryEntry entry)
	{
		if (Uri.TryCreate(entry.Url, UriKind.Absolute, out Uri? uri))
		{
			App.Logger.Debug("Open History Entry: " + entry.Url);
			SelectedTab?.Navigate(uri);
		}
	}

	partial void OnHistoryFilterChanged(string value)
	{
		RefreshHistoryList();
	}
}
