# AGENTS.md

このファイルは OpenCode がリポジトリで作業する際の案内です。

## ビルド・実行

- .NET **11.0** ターゲット (`global.json`: 11.0.100, csproj: `net11.0`)
- 開発ビルド: `dotnet build naget/naget.csproj`
- `build/_build.csproj` は Nuke 10.1.0 のため `net10.0` (アプリ本体は `net11.0`)
- 製品ビルドは NUKE 経由: `./build.cmd --runtime win-x64 --releasechannel nightly --releasenumber <番号>`
- NUKE のエントリポイントは `build/Build.cs`、既定ターゲットは `Compile` (Restore → `UpdateLibraryList` → `dotnet publish`、self-contained JIT)
- `UpdateLibraryList` が `naget/library.json` を `nuget-license` で再生成する。ツールは `.config/dotnet-tools.json` (4.0.19) で固定し、`dotnet tool restore` もターゲット内で実行。初回はネットワークが必要で、失敗時は既存の一覧を残してビルドを継続する
- ライセンス一覧の対象は `naget/naget.csproj`。`scripts/custom.json` で特定パッケージの除外・差し替えができる
- ビルド出力は `_Pack/{runtime}/Build/`
- リリース作業 (vpk パッキングと GitHub Releases アップロード) は `Build_win-x64_nightly.bat` / `Build_win-arm64_nightly.bat` / `Build_osx-arm64_nightly.sh` を使用。CI は `.github/workflows/build-nightly.yml` (nightly)、`.github/workflows/build-beta.yml` (beta)、`.github/workflows/build-release.yml` (release)
- Microsoft Store 用パッケージは `scripts/pack-msix.ps1` で作成する (`dotnet` CLI 不可、Visual Studio の MSBuild が必要)。`Build Release` の `Build Store Package` ジョブが `windows-latest` で同じスクリプトを実行し、`.msixupload` を draft release に添付する。Store 版は self-contained JIT。`scripts/pack-msix.ps1` が WAP に `SelfContained=true` を渡し、`-Platforms` で対象アーキテクチャを指定できる
- リリースは `main` ブランチで管理する。`dev` から `main` へ PR を作成してマージすると、GitHub Actions の `Build Release` が `v{version}` の draft release を自動作成する。公開は手動で行う
- `dev -> main` の PR では `Build Check` (`dotnet build`) のみ実行される
- リリース前に `naget/build.json` の `version` と `CHANGELOG.md` を更新する。Store 提出も同じ `version` を使う
- **テストプロジェクトは存在しない**。テストコマンドを実行しないこと

## アーキテクチャ

### 単一プロジェクト
`sln` に `naget`、`build/_build.csproj`、`naget.Package` (MSIX 用 wapproj) の3プロジェクト。マルチパッケージ構成ではない。

### MVVM
- Avalonia **12.2.1** + `CommunityToolkit.Mvvm` 8.4.2 使用
- VM は `ObservableObject` / `[ObservableProperty]` / `RelayCommand` / `AsyncRelayCommand`
- UI テーマは `FluentAvaloniaUI` 3.1.0 (`FluentAvaloniaTheme`、アクセントカラーは `App.axaml` で定義)。コントロールは `FA*` 名 (`FAAppWindow`、`FATabView` など)
- JSON は source generation (`AppJsonSerializerContext`) を使用
- **Compiled Bindings がデフォルト有効** (`AvaloniaUseCompiledBindingsByDefault=true`)
- 各 `.axaml` のルート要素に `x:DataType="vm:XXXViewModel"` が必須

### WebView
- CEF は廃止済み (CEF_Resources ディレクトリも削除済み)
- `Avalonia.Controls.WebView` の `NativeWebView` を使用 (BrowserWindow / InAppBrowserView)

### ライセンス一覧
- `naget/library.json` はビルド時に生成され、埋め込みリソースとして同梱される
- `App.Libraries` (`List<LibraryInfo>`) を `AboutWindow` のリンクから開く `LicenseWindow` で一覧表示する
- 各行のライセンス名は `HyperlinkButton` (`NavigateUri`) で `LicenseUrl` を既定ブラウザーで開く

### グローバル状態
`App.axaml.cs` が全ウィンドウ、Logger、Updater、WindowService を静的シングルトンで管理。全コンポーネントが `App.XXX` を直接参照する。BrowserWindow のみ初回アクセス時に遅延初期化される。

### 起動フロー
`Program.cs` → `VelopackApp.Build().Run()` → `BuildAvaloniaApp().StartWithClassicDesktopLifetime()` (DEBUG 時は `.WithDeveloperTools()`)
→ `App.Initialize()` (build.json / library.json 読み込み、Logger 初期化、Config/SearchEngine 読み込み、カルチャ適用)
→ `App.OnFrameworkInitializationCompleted()` (トレイ + 各Window作成、テーマ適用、HotKey開始、Updater開始)

### Microsoft Store (MSIX)
- `naget.Package` は `net11.0` のアプリを参照する Windows Application Packaging Project。パッケージ内は self-contained JIT で、x64 + arm64 の msixbundle を `.msixupload` にまとめる
- `scripts/pack-msix.ps1` が `naget/build.json` の `version` を `Package.appxmanifest` に `x.y.z.0` で反映し、`UapAppxPackageBuildMode=StoreUpload` でビルドする。`build.json` はビルド中だけ `release_channel=store` になり、終了後に元へ戻る
- Store 版は Velopack を使わない。`PackageHelper.IsPackaged()` (`GetCurrentPackageFullName`) で判定して更新確認をスキップし、トレイの「アップデートを確認」は `ms-windows-store://pdp/?PFN=...` を開く
- 再起動は `shell:AppsFolder\<PFN>!App` 経由 (`naget.exe` の直接起動はパッケージ ID を失うため)
- 提出手順・掲載文・画像は `Store/`。提出のたびに `naget/build.json` の `version` を上げる
- `Build Release` の `Create Store Submission Draft` ジョブが、Release 公開時に `scripts/store-submission.ps1` で Partner Center の申請ドラフトを作成する (`PendingCommit` のまま。commit はしない)。`STORE_TENANT_ID` / `STORE_CLIENT_ID` / `STORE_CLIENT_SECRET` と `STORE_APPLICATION_ID` / `STORE_SUBMISSION_ENABLED` が必要
- API は「年齢区分を含む提出が 1 回公開済み」であることが前提。初回提出は Partner Center から手動で行う
- パッケージ言語は en-US / ja-JP。`naget.Package` のダミー `.resw` 生成タスクで登録している

### 主要ディレクトリ
| パス | 役割 |
|------|------|
| `naget/Views/` | AXAML UI定義 (`Views/Settings/`、`Views/Dialog/` 含む) |
| `naget/ViewModels/` | `ObservableObject` / `[ObservableProperty]` を使うVMクラス |
| `naget/Models/` | 設定 (`Config/`、`Config/HotKey/`)、検索エンジン、`LibraryInfo` |
| `naget/Helpers/` | ホットキー(SharpHook)、ロガー、Velopack更新、スタートアップ登録 |
| `naget/Services/` | WindowService (ウィンドウ表示制御) |
| `naget/Common/` | Utils 等の共通ユーティリティ |
| `naget/Converter/` | 値コンバーター |
| `naget/Styling/` | 共有スタイル (`Resources.axaml`) |
| `naget/Assets/` | アイコン、ローカライズ resx (`Assets/Locales/`) |
| `naget/Properties/PublishProfiles/` | 公開プロファイル |
| `naget.Package/` | MSIX 用 WAP (wapproj、AppxManifest、タイル画像) |
| `Store/` | Microsoft Store 提出用の画像・掲載文・CSV・プライバシーポリシー |
| `scripts/pack-msix.ps1` | Store 用 `.msixupload` のビルドスクリプト |
| `scripts/store-submission.ps1` | Store submission API で申請ドラフトを作成するスクリプト |
| `scripts/macos-self-signed-cert.sh` | macOS 用の自己署名証明書と codesign ラッパーの用意 |

### バージョン管理
- `naget/build.json` がバージョン情報のマスタ
- **埋め込みリソースとしてビルドされ、かつ NUKE `Build.cs` が実行時に上書きする**
- 書式: `{ "version": "1.0.0", "release_channel": "nightly", "release_number": "0" }`
- Build.cs が `commit_hash` / `build_date` を追記し、`release_number` 未指定時はビルド日時 (yyyyMMddHHmmss) を設定
- `full_version` は `{version}-{channel}.{number}` 形式でBuild.csが生成。release チャンネルだけは `{version}` そのまま

## コーディング規約

- `.editorconfig` に従う。インデント: **タブ** / 改行: **CRLF** / 文字コード: **UTF-8-BOM**
- **常に明示的な型を使用 (`var` 禁止)**
- `this.` 修飾は使用しない
- インターフェースは `I` プレフィックス必須
- C# の namespace 宣言はブロックスコープ (`namespace Foo { }`) 推奨
- **コメントを追加しない** (ソースコードにコメントを書かない)
- `Nullable` 有効。Roslynator + .NET Analyzers (latest-Recommended、`Directory.Build.props` で有効化)

## プラットフォーム・更新関連

- 対応 RID: `win-x64`, `win-arm64`, `osx-arm64`
- macOS では `ShowInDock = false` (トレイ常駐アプリ)
- 更新は Velopack (`vpk` CLI) で管理、チャネル名は `{os}-{arch}-{channel}`、更新ベース URL は `https://nagetupd.milkeyyy.com/{release|beta|nightly}/`
- アップデートチャンネルは設定画面の「アップデート」から release / beta / nightly を選択できる。`ConfigManager.Config.UpdateChannel` に保存し、空欄はビルド時の `release_channel` に従う
- beta ブランチは `dev` から作成し、`dev` → `beta` の PR で更新する。`.github/workflows/build-beta.yml` を手動実行すると `v{version}-beta.N` の draft prerelease を作成し、`update` ブランチの `_redirects` に `/beta/latest` と `/beta/*` を書き込む。`workflow_dispatch` には default branch (`main`) 上にも同じ workflow ファイルが必要
- `Updater` は `UpdateOptions.ExplicitChannel` に `{os}-{arch}-{channel}` を渡してチャンネルを切り替える。ビルド時と異なるチャンネルを選んだ場合のみ `AllowVersionDowngrade` を有効にする
- alpha は通常の選択肢に含めない (`v1.0.0-alpha.1` 固定フィードのため)。alpha ビルドまたは Config が alpha のときだけ表示する
- Microsoft Store 版はチャンネル選択 UI を表示しない (更新はストアが管理する)
- 更新先のパスは `update` ブランチの `_redirects` で GitHub Releases の Assets にリダイレクトしている。release のタグは `Build Release` が公開時に `_redirects` を書き換える
- DEBUG ビルドのみ `AvaloniaUI.DiagnosticsSupport` (DevTools) を使用
- macOS は自己署名証明書 (`naget Self Signed`) で署名する。`scripts/macos-self-signed-cert.sh` が証明書と `--timestamp` を外す codesign ラッパーを用意し、`Build_osx-arm64_nightly.sh` が `VPK_SIGN_APP_IDENTITY` を設定する。証明書が変わると TCC (アクセシビリティ) の許可が失効するため、CI では `MACOS_CERT_P12` / `MACOS_CERT_PASSWORD` に同じ証明書を登録する
- アクセシビリティの判定は `AXIsProcessTrusted` を基本にし、実行中の変化は `HotKeyHelper.IsAccessibilityApiEnabledLive()`（イベントタップ生成）で確認する。タップ生成は初回にシステムダイアログを出すため起動時には呼ばない。実行中に許可された場合は再起動が必要
- `.mcp.json` に Avalonia ドキュメント MCP が定義済み
- **`Build_env.txt` はシークレットを含むため絶対にコミット・操作しないこと**
