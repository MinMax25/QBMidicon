# QBMidicon

[![Version](https://img.shields.io/badge/Version-3.0.0-brightgreen)](https://github.com/MinMax25/QBMidicon/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](QBMidicon/LICENSE.txt)
[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.2-green)](https://avaloniaui.net/)
[![CommunityToolkit.Mvvm](https://img.shields.io/badge/MVVM%20Toolkit-8.4%2B-orange)](https://github.com/CommunityToolkit/dotnet)
[![libMidi](https://img.shields.io/badge/libMidi-2.1.0-aqua)](https://github.com/MinMax25/libMidi)
[![libQBAvalonia](https://img.shields.io/badge/libQBAvalonia-2.0.0-lavender)](https://github.com/MinMax25/libQBAvalonia)

SMF（Standard MIDI File）を読み込み、DAWで使いやすい形式にフィルタリング・変換するWindows用ツールです。

A Windows tool that loads Standard MIDI Files (SMF) and filters/converts them into a format that's easier to use in a DAW.

<img width="1300" height="800" alt="Image" src="QBMidicon/Resources/Document/Manual/ja/image/Source.png" />

## 概要 / Overview

**日本語**
QBMidicon は、SMFファイルを読み込み、トラックやイベントの内容を確認しながら、不要なイベントの除去やトラック情報の整理、歌詞・SRTデータの調整などを行い、変換後のMIDIデータとして書き出すためのツールです。歌詞イベントをトラックのMIDIデータに引き当てる機能もあり、Synthesizer V に取り込める歌詞付きヴォーカルMIDIも単独で出力できます。

**English**
QBMidicon loads SMF files and lets you inspect their tracks and events, remove unwanted events, clean up track information, and adjust lyric/SRT data before exporting the result as converted MIDI data. It can also match lyric events to a track's MIDI notes, and export a standalone lyric-tagged vocal MIDI file that can be imported into Synthesizer V.

---

## 主な機能 / Features

- **日本語**
  - SMFファイルの読み込み・トラック/テンポ/キー/歌詞/SRT情報の確認
  - Program Change を含むトラックを、読み込み時に自動でインストゥルメント（音色）ごとのトラックに分解
  - Event Filter によるイベント種別ごとの変換対象選別
  - Convert Setting による変換オプションの詳細設定
  - トラックごとのイベント詳細表示（右クリックメニューから）
  - 歌詞イベントのトラックへの引き当て、Lyric % による一致率表示
  - Synthesizer V 用の歌詞付きヴォーカルMIDIの単独出力
  - Raw Data / Filtered Data / Lyric Track Data / Lyric Text Data / Lyric SRT Data の個別出力

- **English**
  - Load SMF files and inspect track / tempo / key / lyric / SRT information
  - Automatically splits a track containing Program Change events into separate tracks per instrument on load
  - Select which event types are included in the conversion via Event Filter
  - Fine-tune conversion behavior via Convert Setting
  - View per-track event details (via right-click context menu)
  - Match lyric events to a track's notes, with a Lyric % match-rate indicator
  - Export a standalone lyric-tagged vocal MIDI file for Synthesizer V
  - Export Raw Data / Filtered Data / Lyric Track Data / Lyric Text Data / Lyric SRT Data individually

---

## Version 3.0.0の主な変更 | Version 3.0.0 Highlights

- UIフレームワークを WPF から Avalonia（12.2）へ移行しました（`libQBAvalonia` 2.0.0、`libMidi` 2.1.0 採用）。
- ユーザー設定ファイル（`Setting.toml` および `Config/Config.json`）の保存先を `%APPDATA%\QBMidicon\` へ変更しました。旧版（v2.x）の設定は自動移行されないため、必要に応じて手動でコピーまたは再設定してください（旧版のファイルは変更・削除されません）。
- 配布音色定義（`Config/Instrument/GM.json`, `GS.json`, `XG.json`）は引き続きアプリケーション配置先に維持されます。
- 第三者コンポーネントのライセンス通知（`Resources/ThirdPartyNotices.txt`）を整備しました。
- Migrated the UI framework from WPF to Avalonia (12.2), adopting `libQBAvalonia` 2.0.0 and `libMidi` 2.1.0.
- Moved user settings (`Setting.toml` and `Config/Config.json`) to `%APPDATA%\QBMidicon\`. Existing v2.x settings are not migrated automatically; copy them manually or reconfigure after updating (v2.x files are not modified or deleted).
- Bundled instrument definitions (`Config/Instrument/GM.json`, `GS.json`, `XG.json`) remain in the application directory.
- Added third-party component license notices (`Resources/ThirdPartyNotices.txt`).

---

## 動作環境 / Requirements

- **日本語**：Windows x64、.NET 10 Desktop Runtime（フレームワーク依存配布）
- **English**：Windows x64, .NET 10 Desktop Runtime (framework-dependent distribution)

---

## インストール / Installation

**日本語**
1. [Releases](https://github.com/MinMax25/QBMidicon/releases) から最新のZIPファイルをダウンロードします
2. 任意の場所に展開し、`QBMidicon.exe` を実行します

アンインストールする場合は展開フォルダを削除してください（レジストリは使用していません）。設定データも削除する場合は `%APPDATA%\QBMidicon` を削除してください。

**English**
1. Download the latest ZIP from the [Releases](https://github.com/MinMax25/QBMidicon/releases) page
2. Extract it to any folder and run `QBMidicon.exe`

To uninstall, delete the extracted folder (the app does not use the Windows registry). To remove user settings as well, delete `%APPDATA%\QBMidicon`.

---

## ライセンス / License

QBMidicon のソースコードは MIT License の下で公開されています（[LICENSE.txt](QBMidicon/LICENSE.txt)）。同梱される第三者コンポーネントにはそれぞれのライセンスが適用されます（`Resources/ThirdPartyNotices.txt` を参照）。

QBMidicon's own source code is licensed under the MIT License ([LICENSE.txt](QBMidicon/LICENSE.txt)). Bundled third-party components remain subject to their own terms (see `Resources/ThirdPartyNotices.txt`).

---

## Credits

&copy; 2025-2026 Min Max
