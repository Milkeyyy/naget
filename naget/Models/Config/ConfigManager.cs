using Avalonia.Controls;
using naget.Models.Config.HotKey;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace naget.Models.Config;

public static class ConfigManager
{
	private static readonly string FilePath = Path.Join(App.ConfigFolder, "Config.json");

	private static ConfigBaseClass _configBase = new();
	/// <summary>
	/// コンフィグクラス
	/// </summary>
	public static ConfigClass Config { get { return _configBase.Config; } }

	/// <summary>
	/// ホットキーマネージャー
	/// </summary>
	public static HotKey.HotKeyManager HotKeyManager { get; } = new();

	/// <summary>
	/// コンフィグを新規作成する
	/// </summary>
	public static void Create()
	{
		_configBase = new()
		{
			// 初期値が設定された ConfigClass を作成
			Config = new ConfigClass()
		};
	}

	/// <summary>
	/// コンフィグをファイルへ保存する
	/// </summary>
	public static void Save()
	{
		// ホットキーを読み込む
		Config.HotKeys = HotKeyManager.Groups;

		App.Logger.Debug("Saving HotKeyGroup");
		foreach (var group in Config.HotKeys)
		{
			App.Logger.Debug(group.Id);
			App.Logger.Debug("- " + group.Name);
			App.Logger.Debug("- " + group.Action);
			App.Logger.Debug("- " + group);
		}

		// ファイルへ保存 (アトミック書き込み)
		string data = JsonSerializer.Serialize(_configBase, AppJsonSerializerContext.Default.ConfigBaseClass);
		string tempPath = FilePath + ".tmp";
		File.WriteAllText(tempPath, data);
		File.Move(tempPath, FilePath, true);
	}

	/// <summary>
	/// コンフィグをファイルから読み込む
	/// </summary>
	public static void Load()
	{
		// ファイルが存在する場合はそのファイルから読み込む
		if (File.Exists(FilePath))
		{
			App.Logger.Debug("Loading config from file");

			// ファイルから読み込んだデータをデシリアライズ (デシリアライズに失敗した場合は新規作成)
			_configBase = JsonSerializer.Deserialize(File.ReadAllText(FilePath), AppJsonSerializerContext.Default.ConfigBaseClass) ?? new ConfigBaseClass();

			if (_configBase.Config == null)
			{
				App.Logger.Debug("- Config is null, Creating new config");
				Create(); // null の場合は新規作成する
				Save();
			}
		}
		// 存在しない場合は新規作成する
		else
		{
			App.Logger.Debug("Creating new config");
			Create();
			Save();
		}

		// コンフィグからホットキーマネージャーへプリセット一覧を読み込む
		if (Config.HotKeys != null)
		{
			HotKeyManager.LoadGroups(Config.HotKeys);
		}
	}

	/// <summary>
	/// 表示言語を設定する (コンフィグの値は更新されない)
	/// </summary>
	/// <param name="code"></param>
	public static void SetLanguage(string code)
	{
		App.Logger.Debug("Setting language to: " + code);
		// 言語コードを設定する
		Assets.Locales.Resources.Culture = new CultureInfo(Config.Language);
	}
}
