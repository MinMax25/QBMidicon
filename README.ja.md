# QBMidicon 3.0.0

[English](README.md) | **日本語**

[![MIT License](https://img.shields.io/badge/License-MIT-blue)](QBMidicon/LICENSE.txt)
[![.NET 10.0](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
[![Avalonia UI 12.2.2](https://img.shields.io/badge/Avalonia%20UI-12.2.2-purple)](https://www.nuget.org/packages/Avalonia/12.2.2)
[![CommunityToolkit.Mvvm 8.4.2](https://img.shields.io/badge/CommunityToolkit.Mvvm-8.4.2-orange)](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2)
[![libMidi 2.1.0](https://img.shields.io/badge/libMidi-2.1.0-teal)](https://www.nuget.org/packages/libMidi/2.1.0)
[![libQBAvalonia 2.0.0](https://img.shields.io/badge/libQBAvalonia-2.0.0-slateblue)](https://www.nuget.org/packages/libQBAvalonia/2.0.0)

<img src="QBMidicon/Resources/Document/Manual/image/logo.png" alt="QBMidiconのアプリアイコン" width="64" height="64">

QBMidiconは、SMF（Standard MIDI File）を読み込み、DAWで使いやすい形式にフィルタリング・変換するWindowsアプリです。3.0系は、従来のWPF版を引き継ぐAvalonia版です。

> **3.0.0はまだ公開していません。** 現在[GitHub Releases](https://github.com/MinMax25/QBMidicon/releases)にあるのは、旧WPF版（2.0.1以前）です。

![コンバート済の画面。サンプル曲のトラックごとに、チャンネル、イベント数、歌詞の一致率、音域を表示。](QBMidicon/Resources/Document/Manual/image/ConvertedData.png)

**目次**

- [主な機能](#主な機能)
- [配布と動作環境](#配布と動作環境)
- [導入・更新・アンインストール](#導入更新アンインストール)
- [WPF版からの手動移行](#wpf版からの手動移行)
- [操作ガイドと言語](#操作ガイドと言語)
- [ビルドとテスト](#ビルドとテスト)
- [ライセンスと免責](#ライセンスと免責)

## 主な機能

- SMFファイルを読み込み、トラック、テンポ、キー、歌詞、SRTの情報を確認できます。
- Program Changeを含むトラックは、読み込み時に音色ごとのトラックへ自動で分解します。
- 「イベントフィルター」で変換するイベント種別を選び、「コンバート設定」で変換方法を調整できます。
- トラックの右クリックメニューから、イベントの詳細を表示できます。
- 歌詞イベントをトラックのノートに引き当て、一致率を「Lyric %」で表示します。
- Synthesizer Vに取り込める、歌詞付きのヴォーカルMIDIを単独で出力できます。
- 出力する種類を個別に選んで保存できます。

![SMFの保存画面。保存先フォルダー、ファイル名の接頭辞、5種類の出力を指定。](QBMidicon/Resources/Document/Manual/image/SaveSMFData.png)

| 出力 | ファイル名 |
| --- | --- |
| Raw Data | `<接頭辞>.mid` |
| Filtered Data | `<接頭辞>_NOPC.mid` |
| Lyric Track Data | `<接頭辞>_Vocal.mid` |
| Lyric Text Data | `<接頭辞>_Lyric.txt` |
| Lyric SRT Data | `<接頭辞>_Lyric.srt` |

歌詞テキストとSRTは、元のファイルにXFカラオケのデータがある場合だけ出力します。

## 配布と動作環境

3.0.0は、Windows x64向けのフレームワーク依存形式のZIP `QBMidicon-v3.0.0-win-x64.zip` で配布する予定です。アプリ、実行時依存ファイル、日本語・英語の操作ガイドを含みます。

**必要なもの**：Windows（x64）と、.NET 10 ランタイム（x64）。配布物にランタイムは含みません（.NET デスクトップ ランタイム 10（x64）を導入済みなら追加は不要です）。開発と動作確認はWindows 11（x64）で行っています。ほかの版のWindowsでは動作を確認していません。

[GitHub Releases](https://github.com/MinMax25/QBMidicon/releases) · [.NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## 導入・更新・アンインストール

1. **導入するには**、ZIPを任意のフォルダーにまるごと展開し、`QBMidicon.exe` を実行します。付属ファイルは展開したときの配置を保ってください（exeだけを移動すると起動できません）。2.xの設定を引き継ぐ場合は[手動移行](#wpf版からの手動移行)を行います。
2. **更新するには**、アプリを終了して設定をバックアップし、新しいZIPを別のフォルダーに展開します。設定はWindowsのユーザーごとに `%APPDATA%\QBMidicon` に保存されます。
3. **アンインストールするには**、アプリを終了してアプリのフォルダーを削除します。レジストリは使用していません。設定も不要なら `%APPDATA%\QBMidicon` を削除できます。

## WPF版からの手動移行

3.0.0では、ユーザー設定（`Setting.toml` と `Config/Config.json`）の保存先が、アプリのフォルダーから `%APPDATA%\QBMidicon` に変わりました。2.xの設定は自動移行されません。旧版のファイルは変更も削除もしません。引き継ぐ手順は次のとおりです。

1. 旧版と新版の両方を終了します。
2. `%APPDATA%\QBMidicon` にすでにファイルがある場合は、退避します。
3. 2.xのアプリのフォルダーにある `Setting.toml` を `%APPDATA%\QBMidicon\Setting.toml` に、`Config\Config.json` を `%APPDATA%\QBMidicon\Config\Config.json` にコピーします。
4. 3.0.0を起動し、設定を確認します。

音色定義（`Config/Instrument/GM.json`、`GS.json`、`XG.json`）は、引き続きアプリのフォルダーにあります。

## 操作ガイドと言語

日本語と英語は本体に含まれます。設定画面で言語を選び、「ヘルプ」から「操作ガイド」を開いてください。ガイドのソースはこのリポジトリにもあります：[日本語](QBMidicon/Resources/Document/Manual/ja/index.html) · [英語](QBMidicon/Resources/Document/Manual/en/index.html)（GitHub上ではHTMLのソースとして表示されます）。

この版では追加の言語パックを配布していません。外部の言語パックの読み込み方は[言語パックの説明](QBMidicon/Languages/README.md)を参照してください。

## ビルドとテスト

Windows x64で、.NET 10を対象にビルドできる.NET SDKを使います。下記のコマンドは.NET SDK 11.0.101で確認しています。リポジトリのルートで実行してください。

```powershell
dotnet restore QBMidicon.sln
dotnet build QBMidicon.sln -c Release --no-restore
dotnet test QBMidicon.sln -c Release --no-build
```

依存は[アプリのプロジェクト](QBMidicon/QBMidicon.csproj)の記載に従ってNuGetから復元します。[使用アイコン一覧](docs/IconList.md)もあります。

## ライセンスと免責

QBMidicon自身はMITライセンスの無償ソフトウェアです（Copyright (c) 2025-2026 Min Max）。同梱している第三者のライブラリや素材はこのMITライセンスの対象ではなく、[第三者通知](QBMidicon/Resources/ThirdPartyNotices.txt)に掲載したそれぞれの条件が適用されます。QBMidiconのライセンス本文は「ヘルプ」から「QBMidiconについて」でも確認できます。

This product includes DNG technology under license by Adobe Systems Incorporated.

利用者は自己の責任と費用で本ソフトウェアを利用するものとし、作者・提供者は不具合や利用によって生じた損害について責任を負いません。提供は予告なく終了することがあります。

[ライセンス本文](QBMidicon/LICENSE.txt) · [第三者通知](QBMidicon/Resources/ThirdPartyNotices.txt)
