# 使用アイコン一覧

更新者：AntiG
最終更新日時：2026-12-31 13:21

アプリ固有のUIアイコン7種類を、AvaloniaのGeometryリソースとして定義します。 [QBMidiconIcons.axaml](../QBMidicon/Styles/QBMidiconIcons.axaml)

## 表示方法

- [`App.axaml`](../QBMidicon/App.axaml) でアイコンのリソース辞書を読み込む。
- `PathIcon` に `Classes="QBIcon"` を指定する。 [`Controls.axaml`](../QBMidicon/Styles/Controls.axaml) の `PathIcon.QBIcon` では、24×24のCanvasをViewboxで拡縮し、図形の外接矩形ではなく設計枠を基準に描画する。ページ見出しでは `PageIcon` クラスも指定する。
- ナビゲーションでは [`ShellViewModel.cs`](../QBMidicon/ViewModels/ShellViewModel.cs) でリソースキーからGeometryを取得し、[`ShellWindow.axaml`](../QBMidicon/Views/ShellWindow.axaml) の `PathIcon` にバインドする。
- 表示サイズはDIP単位です。18 DIP（操作ボタン）および24 DIP（ページ見出し・ナビゲーション・メニュー開閉）の正方形表示枠を使用します。色指定はテーマの `Foreground` に自動追従します。

## 一覧

画像は、[QBMidiconIcons.axaml](../QBMidicon/Styles/QBMidiconIcons.axaml) のGeometryを48×48pxの枠に描画した資料用です。枠と配色は資料用で、アプリでの色や大きさはテーマと表示サイズによります。Geometryを変更した場合は画像も作り直してください。

| No. | 画像 | 用途 | リソースキー | 表示サイズ（DIP） | 出典・区分 | 参照ファイル |
| ---: | :---: | --- | --- | ---: | --- | --- |
| 01 | ![メニュー開閉](images/icons/MenuIcon.png) | メニュー開閉 | `MenuIcon` | 24 | QBDrumMap `QBDrumMapMenuIcon` 流用（MIT） | `ShellWindow.axaml` |
| 02 | ![Sourceページ](images/icons/SourceDataPageIcon.png) | Sourceページ | `SourceDataPageIcon` | 24 | 新規作成（MIDIファイル） | `SourceDataPage.axaml`、`ShellViewModel.cs` |
| 03 | ![Convertedページ](images/icons/ConvertedDataPageIcon.png) | Convertedページ | `ConvertedDataPageIcon` | 24 | QBDrumMap `QBDrumMapConvertMidiIcon` 流用（MIT） | `ConvertedDataPage.axaml`、`ShellViewModel.cs` |
| 04 | ![Event Filterページ](images/icons/EventFilterPageIcon.png) | Event Filterページ | `EventFilterPageIcon` | 24 | 新規作成（フィルター漏斗） | `EventFilterPage.axaml`、`ShellViewModel.cs` |
| 05 | ![Convert Settingページ](images/icons/ConvertSettingPageIcon.png) | Convert Settingページ | `ConvertSettingPageIcon` | 24 | 新規作成（調整スライダー） | `ConvertSettingPage.axaml`、`ShellViewModel.cs` |
| 06 | ![Settingページ](images/icons/SettingPageIcon.png) | Settingページ | `SettingPageIcon` | 24 | QBDrumMap `QBDrumMapSettingsIcon` 流用（MIT） | `SettingPage.axaml`、`ShellViewModel.cs` |
| 07 | ![フォルダー選択](images/icons/OpenFolderIcon.png) | 保存先フォルダー選択 | `OpenFolderIcon` | 18 | QBDrumMap `QBDrumMapOpenFolderIcon` 流用（MIT） | `SavePage.axaml` |

No. 02〜06は、ページ見出しとナビゲーションの両方で使用します。

流用元リポジトリ：[QBDrumMap](https://github.com/MinMax25/QBDrumMap)（MIT License、Copyright (c) 2025-2026 Min Max、参照コミット `18a8f3bdadb839889d18e3efd60107cd7e0386d7` / アイコン導入コミット `1d7201a71731595071f9e9db1dad240813908d77`）。

## 対象外

- libQBAvaloniaが管理するダイアログ系アイコン。
- Expanderの開閉記号など、コントロールテンプレートに属する記号。
- アプリケーションアイコン（`QB.ico`、R04保留中）や国旗画像など、GeometryによるUI操作アイコンとは別の画像資産。
