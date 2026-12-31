# QBMidicon 3.0.0

**English** | [日本語](README.ja.md)

[![MIT License](https://img.shields.io/badge/License-MIT-blue)](QBMidicon/LICENSE.txt)
[![.NET 10.0](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
[![Avalonia UI 12.2.2](https://img.shields.io/badge/Avalonia%20UI-12.2.2-purple)](https://www.nuget.org/packages/Avalonia/12.2.2)
[![CommunityToolkit.Mvvm 8.4.2](https://img.shields.io/badge/CommunityToolkit.Mvvm-8.4.2-orange)](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2)
[![libMidi 2.1.0](https://img.shields.io/badge/libMidi-2.1.0-teal)](https://www.nuget.org/packages/libMidi/2.1.0)
[![libQBAvalonia 2.0.0](https://img.shields.io/badge/libQBAvalonia-2.0.0-slateblue)](https://www.nuget.org/packages/libQBAvalonia/2.0.0)

<img src="QBMidicon/Resources/Document/Manual/image/logo.png" alt="QBMidicon application icon" width="64" height="64">

QBMidicon is a Windows tool that loads Standard MIDI Files (SMF) and filters and converts them into a form that is easier to use in a DAW. The 3.0 series continues the original WPF application with an Avalonia interface.

> **Version 3.0.0 has not been released yet.** The builds currently on [GitHub Releases](https://github.com/MinMax25/QBMidicon/releases) are the earlier WPF versions (2.0.1 and older).

![The Converted page listing the tracks of a sample song with their channels, event counts, lyric match rates, and note ranges.](QBMidicon/Resources/Document/Manual/image/ConvertedData.png)

**Contents**

- [Features](#features)
- [Downloads and requirements](#downloads-and-requirements)
- [Install, update, and uninstall](#install-update-and-uninstall)
- [Migration from WPF](#migration-from-wpf)
- [User guides and languages](#user-guides-and-languages)
- [Build and test](#build-and-test)
- [License and disclaimer](#license-and-disclaimer)

## Features

- Load SMF files and inspect their track, tempo, key, lyric, and SRT information.
- Automatically split a track containing Program Change events into one track per instrument on load.
- Choose which event types are converted on the **Event Filter** page, and adjust conversion behavior on the **Convert Setting** page.
- View the events of each track from its right-click menu.
- Match lyric events to a track's notes, with the match rate shown as **Lyric %**.
- Export a standalone lyric-tagged vocal MIDI file that can be imported into Synthesizer V.
- Save each output individually.

![The Save SMF File window with a destination folder, a file name prefix, and five output types.](QBMidicon/Resources/Document/Manual/image/SaveSMFData.png)

| Output | File name |
| --- | --- |
| Raw Data | `<prefix>.mid` |
| Filtered Data | `<prefix>_NOPC.mid` |
| Lyric Track Data | `<prefix>_Vocal.mid` |
| Lyric Text Data | `<prefix>_Lyric.txt` |
| Lyric SRT Data | `<prefix>_Lyric.srt` |

The lyric text and SRT files are written only when the source file contains XF karaoke data.

## Downloads and requirements

Version 3.0.0 will be distributed as a framework-dependent Windows x64 ZIP file, `QBMidicon-v3.0.0-win-x64.zip`. It contains the application, its runtime dependencies, and the Japanese and English user guides.

**Requirements:** Windows (x64) and the .NET 10 Runtime (x64). The runtime is not included in the download; the .NET Desktop Runtime 10 (x64) also contains it. Development and testing are done on Windows 11 (x64); other Windows versions have not been tested.

[GitHub Releases](https://github.com/MinMax25/QBMidicon/releases) · [.NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## Install, update, and uninstall

1. **To install**, extract the whole ZIP to a folder of your choice and run `QBMidicon.exe`. Keep the bundled files in their extracted locations; the executable does not run on its own. To carry over settings from version 2.x, [migrate them manually](#migration-from-wpf).
2. **To update**, close the app, back up your settings, and extract the new ZIP to a separate folder. Settings are stored per Windows user in `%APPDATA%\QBMidicon`.
3. **To uninstall**, close the app and delete the application folder. The app does not use the Windows registry. You can also delete `%APPDATA%\QBMidicon` if you no longer need your settings.

## Migration from WPF

Version 3.0.0 stores user settings (`Setting.toml` and `Config/Config.json`) in `%APPDATA%\QBMidicon` instead of the application folder. Version 2.x settings are not migrated automatically, and the 2.x files are not modified or deleted. To carry them over:

1. Close both the old and the new version.
2. Back up any files already present in `%APPDATA%\QBMidicon`.
3. Copy `Setting.toml` from the 2.x application folder to `%APPDATA%\QBMidicon\Setting.toml`, and `Config\Config.json` to `%APPDATA%\QBMidicon\Config\Config.json`.
4. Start version 3.0.0 and check your settings.

Instrument definitions (`Config/Instrument/GM.json`, `GS.json`, and `XG.json`) remain in the application folder.

## User guides and languages

Japanese and English are built in. Select a language on the **Setting** page and choose **Help > Documentation** to open the guide. The guide sources are also in this repository: [English](QBMidicon/Resources/Document/Manual/en/index.html) · [Japanese](QBMidicon/Resources/Document/Manual/ja/index.html) (GitHub shows these as HTML source).

No additional language packs are distributed with this version. See [Language packs](QBMidicon/Languages/README.md) for how external packs are loaded.

## Build and test

On Windows x64, use a .NET SDK that can target .NET 10. The commands below were verified using .NET SDK 11.0.101. Run them from the repository root.

```powershell
dotnet restore QBMidicon.sln
dotnet build QBMidicon.sln -c Release --no-restore
dotnet test QBMidicon.sln -c Release --no-build
```

Dependencies are restored from NuGet as declared in the [app project](QBMidicon/QBMidicon.csproj). See also the [icon reference](docs/IconList.md).

## License and disclaimer

QBMidicon itself is free software under the MIT License (Copyright (c) 2025-2026 Min Max). That license does not cover bundled third-party libraries and assets, which remain subject to their own terms as listed in the [Third-Party Notices](QBMidicon/Resources/ThirdPartyNotices.txt). The QBMidicon license is also available under **Help > About QBMidicon**.

This product includes DNG technology under license by Adobe Systems Incorporated.

Use this software at your own risk and expense. The author and provider assume no responsibility for defects or damages arising from use of the software. Distribution may end without prior notice.

[License text](QBMidicon/LICENSE.txt) · [Third-Party Notices](QBMidicon/Resources/ThirdPartyNotices.txt)
