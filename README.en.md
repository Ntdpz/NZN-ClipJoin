# NZN-ClipJoin

[Home](README.md) · **English** · [ภาษาไทย](README.th.md)

<img src="docs/logo.png" alt="NZN-ClipJoin logo with a two-tone pink owl and a play symbol on a dark background" width="88" />

NZN-ClipJoin is an open-source Windows desktop app that joins the files from a split GoPro HERO7 recording into a single MP4. Open a folder on an SD card or local drive, preview the chapters in order, and join them with FFmpeg stream copy to preserve the original video and audio quality. The entire workflow runs offline.

![NZN-ClipJoin showing the recording list, preview, and chapter filmstrip](docs/screenshot.png)

## Features

- Automatically group and sort GoPro clips by filename, with warnings for missing or duplicate chapters.
- Browse thumbnails, play recordings, and preview chapter transitions in the main window. The recording you preview is independent of the boxes you check for merging.
- Queue several recordings at once and monitor progress, bytes written, throughput, and estimated time remaining. You can stop the queue while it runs.
- Check available space and validate the finished file before saving. The app skips existing output names and reports the outcome of each recording.
- Use the Thai interface in light or dark mode, with a pink accent palette. Hover over an icon to see its action.

## Install and run

Check [GitHub Releases](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest) for Windows x64 downloads. If no packages are listed, follow the [Windows packaging guide](docs/windows-packages.md) to build them under `dist/windows-x64/`. All three packages include the .NET Desktop Runtime, FFmpeg, and FFprobe.

| Download | How to use it |
| --- | --- |
| [NZN-ClipJoin-Run-win-x64.exe](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Run-win-x64.exe) | Double-click to open. The launcher prepares its files under your Windows profile on first use. |
| [NZN-ClipJoin-Setup-win-x64.exe](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Setup-win-x64.exe) | Install for your Windows account, then open NZN-ClipJoin from Start. Uninstall from **Settings → Apps → Installed apps**. |
| [NZN-ClipJoin-Portable-win-x64.zip](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Portable-win-x64.zip) | Extract the whole ZIP into a writable folder, then open `NZN-ClipJoin.exe`. Keep the `tools` folder beside it. |

### Portable ZIP with your own FFmpeg

The app-only ZIP built by `Publish-Portable.ps1` includes the .NET Desktop Runtime. To use that ZIP with your own FFmpeg build, follow these steps.

1. Extract `NZN-ClipJoin-win-x64.zip` into a folder you can write to, such as `C:\Apps\NZN-ClipJoin`. The packaging script below creates the ZIP at `dist/NZN-ClipJoin-win-x64.zip`.
2. Open `NZN-ClipJoin.exe`.
3. Download a Windows build of FFmpeg. Put `ffmpeg.exe` and `ffprobe.exe` together in a `tools` folder next to the app. You can also open Settings in the upper-right corner, select the folder containing both executables, and save. A green dot next to **FFmpeg** means the app found both tools. [Download FFmpeg](https://ffmpeg.org/download.html)

```text
NZN-ClipJoin/
├── NZN-ClipJoin.exe
├── START-HERE.md
└── tools/
    ├── ffmpeg.exe
    └── ffprobe.exe
```

## Preview and join recordings

1. Drop the folder containing your clips onto the window, or use the folder icon beside the source field. For a GoPro SD card, select the folder that directly contains the MP4 files, such as `E:\DCIM\100GOPRO`.
2. Click a thumbnail on the left to load the preview on the right, then press Play. Click a chapter in the filmstrip to jump to its start. The marks on the timeline show the chapter boundaries.
3. To check a transition, select the second chapter or any later chapter and press the transition preview icon at the right end of the timeline.
4. Check the recordings to join. Select an existing output folder separate from the source folder, then click **รวมวิดีโอ** (Merge videos).
5. Once the queue finishes, use the document icon to see the results or the open-folder icon to find the output files, such as `GoPro_2833.mp4`.

[Quick-start guide in Thai](docs/usage.md) · [Interface design notes](design.md)

## Supported filenames and output naming

The app accepts GoPro MP4 filenames with a `GH` or `GX` prefix, a two-digit chapter number, and a four-digit recording ID. For example, `GH012833.MP4` is chapter `01` of recording `2833` with the `GH` prefix. Filename matching is case-insensitive, and recording IDs such as `0042` retain their leading zeros.

- Recordings are grouped by source folder, prefix, and recording ID. Chapters are sorted numerically. For example, `GH012833.MP4`, `GH022833.MP4`, and `GH032833.MP4` form `GoPro_2833.mp4`.
- If the same queue contains both `GH` and `GX` recordings with ID `2833`, the outputs are named `GoPro_GH_2833.mp4` and `GoPro_GX_2833.mp4`.
- The gap check covers the range between the first and last chapters found. Use the original card or the expected recording length to check for missing chapters at either end.
- Files such as `notes.txt` or `GH012833.MOV` appear in the unsupported-files list.

## How merging works

| Case | App behavior |
| --- | --- |
| Single-chapter recording | Copies the entire file and checks its streams, duration, and size. |
| Multi-chapter recording | Uses FFprobe to check stream compatibility, then joins the chapters with FFmpeg stream copy. |
| Timecode (`tmcd`) or SOS (`fdsc`) in a multi-chapter recording | By default, the app prompts the first time it encounters these tracks in a queue. Choose whether to omit them or skip affected recordings. The choice applies to the current queue. Settings also offers an automatic omission option. |
| GoPro GPMD telemetry (`gpmd`) | Copies the track and checks its sample count when FFprobe can read it. The results show when sample-count verification is unavailable. |
| Container metadata | Multi-chapter output uses tags from the first chapter. Some camera-specific metadata may change or be lost when writing the MP4 container. |
| Output name already exists | Skips the recording and continues the queue. |
| Queue is cancelled | Stops the active write and cancels the remaining queue. Results saved earlier are available in the output folder. |

The app writes to a temporary file in the output folder, validates it with FFprobe, and renames it to the final filename after validation. See the verification notes for the HERO7 samples used and the scope of testing. [Verification notes](docs/implementation-plan.md)

## Develop from source

The desktop app uses **C#**, **.NET 10**, and **WPF/XAML**. FFmpeg and FFprobe run as separate executables. The test suite uses xUnit.

Install the .NET 10 SDK and Git on Windows. In PowerShell, clone the repository and set the FFmpeg path to the folder containing both `ffmpeg.exe` and `ffprobe.exe`. [Download the .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

```powershell
git clone https://github.com/Ntdpz/NZN-ClipJoin.git
cd NZN-ClipJoin
$env:NZN_CLIPJOIN_FFMPEG_DIR = 'C:\ffmpeg\bin'
dotnet build NZN-ClipJoin.slnx -c Release
dotnet run --project src/NZN.ClipJoin.App -c Release
```

### FFmpeg configuration

The app saves its settings in `NZN-ClipJoin.settings.json` next to the executable. The file stores the tools directory, theme, and preference for automatically omitting Timecode and SOS tracks.

The tools directory saved in Settings takes precedence over `NZN_CLIPJOIN_FFMPEG_DIR`. When both are unset, the app searches the `tools` folder beside the executable, the executable's folder, and the directories in `PATH`, in that order. Keep `ffmpeg.exe` and `ffprobe.exe` in the same directory.

### Project layout

| Component | Responsibility |
| --- | --- |
| [App](src/NZN.ClipJoin.App) | WPF windows, `MainViewModel`, preview playback through Windows, and settings. |
| [Core](src/NZN.ClipJoin.Core) | Filename parsing, recording grouping, output naming, queue control, and timeline calculations. |
| [Infrastructure](src/NZN.ClipJoin.Infrastructure) | FFmpeg and FFprobe process calls, thumbnails, output capacity checks, and file writing and validation. |
| [Tests](tests/NZN.ClipJoin.Tests) | Filename, grouping, timeline, and media integration tests. |
| [scripts](scripts) | Windows x64 packaging and FFmpeg build scripts. |

Use the Core library to read recording groups and their chapter counts.

```csharp
using System;
using System.IO;
using NZN.ClipJoin.Core;

var files = Directory.EnumerateFiles(@"E:\DCIM\100GOPRO");
GroupingResult result = RecordingGrouper.GroupFiles(files);

foreach (RecordingGroup recording in result.Recordings)
{
    Console.WriteLine($"{recording.Key.Prefix}{recording.Key.RecordingId}: {recording.Chapters.Count} chapters");
}
```

`GroupingResult` includes both the recording groups and `UnsupportedFiles`. Pass in paths from directory enumeration when calling Core directly, since source directory comparisons are case-sensitive.

## Run tests

```powershell
$env:NZN_CLIPJOIN_FFMPEG_DIR = 'C:\ffmpeg\bin'
dotnet test NZN-ClipJoin.slnx -c Release
```

Core tests cover filename parsing, grouping, and chapter boundaries. Media tests generate short H.264 clips to check copying, joining, cancellation, output collisions, and track omission approval. Point `NZN_CLIPJOIN_FFMPEG_DIR` to a build with the `libx264` encoder, such as Gyan's Essentials build. xUnit skips media tests if FFmpeg and FFprobe are unavailable. [FFmpeg Windows builds](https://ffmpeg.org/download.html)

The HERO7 fixture covers 20 filenames grouped into five recordings. [HERO7 filename fixture](tests/NZN.ClipJoin.Tests/Fixtures/GoProHero7Filenames.txt)

| Recording ID | Chapters | Files |
| --- | --- | ---: |
| 2833 | 01–06 | 6 |
| 2834 | 01 | 1 |
| 2835 | 01–02 | 2 |
| 2836 | 01–07 | 7 |
| 2837 | 01–04 | 4 |

## Build the app-only portable ZIP

Close any copy of the app running from `dist/portable-win-x64` so the script can replace the executable.

```powershell
.\scripts\Publish-Portable.ps1
```

If `dotnet` is outside your `PATH`, pass the full path to the SDK executable.

```powershell
.\scripts\Publish-Portable.ps1 -Dotnet 'C:\dotnet\dotnet.exe'
```

The script creates `dist/NZN-ClipJoin-win-x64.zip` and `dist/portable-win-x64/NZN-ClipJoin.exe`. The ZIP contains the executable with the .NET Runtime, the `START-HERE.md` guide, and license files. Set up FFmpeg and FFprobe using the installation steps above.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| No clips appear | Select the folder directly containing the MP4 files and check that they follow the supported GoPro naming format. |
| The FFmpeg dot is not green | In Settings, select the folder containing both `ffmpeg.exe` and `ffprobe.exe`, then save. |
| The merge button is disabled | Read the message beside the button, select an output folder separate from the source, and check a recording that is ready to merge. |
| A recording has a chapter warning | Click the recording to see the missing or duplicate chapter numbers above the preview. Resolve the file issue, then rescan. |
| A preview does not play | Try opening the source file in a Windows media player and check whether the required decoder is available. The app reports FFmpeg merge results separately. |
| The queue finishes with no new files | Open the results to check for existing output names, insufficient storage, or incompatible streams. |
| The estimated output is too large for FAT32 | Select an NTFS or exFAT output drive for files around 4 GiB or larger. |

## Contributing

- Report bugs or suggest features in [GitHub Issues](https://github.com/Ntdpz/NZN-ClipJoin/issues). For a merge or preview bug, include the app version, Windows version, example filenames, and steps to reproduce it.
- To submit a change, fork the repository, create a branch, and run the test command above. Open a [pull request](https://github.com/Ntdpz/NZN-ClipJoin/pulls) describing the change and how you verified it.

## License

The NZN-ClipJoin source is licensed under MIT. The Windows packages include the app and .NET Runtime license notices, along with the LGPL notices and source for the bundled FFmpeg build. [MIT license](LICENSE) · [Dependency licenses](docs/dependency-licenses.md)
