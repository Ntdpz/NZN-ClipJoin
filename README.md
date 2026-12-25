<div align="center">
  <img src="assets/cover.png" alt="NZN-ClipJoin cover with the owl logo and main app window" width="100%" />

  <br /><br />

  <h1>NZN-ClipJoin</h1>
  <p><b>Join split GoPro HERO7 clips into a single MP4 on Windows</b></p>
  <p><b>English</b> · <a href="README.th.md" hreflang="th">ภาษาไทย</a></p>

  <p>
    <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases/latest">
      <img src="https://img.shields.io/github/v/release/Ntdpz/NZN-ClipJoin?style=for-the-badge&amp;label=Version&amp;color=ff6b6b" alt="Latest Version" />
    </a>
    <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases">
      <img src="https://img.shields.io/github/downloads/Ntdpz/NZN-ClipJoin/total?style=for-the-badge&amp;label=Downloads&amp;color=1dd1a1" alt="Total Downloads" />
    </a>
    <img src="https://img.shields.io/badge/Free-100%25_Open_Source-48dbfb?style=for-the-badge" alt="Free and open source" />
  </p>

  <br />

  <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases/latest">
    <img src="assets/btn-download-nzn.png" height="80" alt="Download Latest Version" />
  </a>

  <p>
    <sub>Download the latest version for free • <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases">Browse all releases</a></sub>
  </p>
</div>

---

## 🖥️ Screenshots

<div align="center">
  <img src="assets/screen-1.png" width="240" alt="Main window with a GoPro recording list, preview, and chapter timeline" />
  &nbsp;
  <img src="assets/screen-2.png" width="240" alt="Settings for the theme, FFmpeg folder, and track omission" />
  &nbsp;
  <img src="assets/screen-3.png" width="240" alt="Confirmation dialog for omitting Timecode and SOS tracks" />
</div>

---

## ✨ Features

* **Group and sort chapters automatically.** The app recognizes GoPro `GH` and `GX` filenames and flags missing or duplicate chapters.
* **Preview before joining.** Play chapters in order and check the transitions between them.
* **Queue multiple recordings.** FFmpeg stream copy preserves the original video and audio quality. The app shows progress and validates each output before saving.
* **Free to use.** Preview and join clips offline.

---

## 📥 Download and install

All three Windows x64 packages include the .NET Desktop Runtime, FFmpeg, and FFprobe.

1. Click **Download** above to open the latest release.
2. Find the **Assets** section at the bottom of the release.
3. Download and run **`NZN-ClipJoin-Setup-win-x64.exe`**, then open NZN-ClipJoin from the Start menu.

| Other packages | How to open |
| --- | --- |
| [Run EXE](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Run-win-x64.exe) | Double-click to open. On first launch, the app extracts its files under your Windows user profile. |
| [Portable ZIP](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Portable-win-x64.zip) | Extract the entire ZIP to a writable folder and run `NZN-ClipJoin.exe`. Keep the `tools` folder beside the executable. |

For version 1.4.0 or later, select **Check for updates** in the main window. For earlier versions, download the latest package from GitHub Releases.

## Quick start

1. Select the folder that directly contains your GoPro MP4 files, such as `E:\DCIM\100GOPRO`
2. Click a thumbnail to preview a recording, then check the recordings you want to join.
3. Choose a separate output folder and click **รวมวิดีโอ** (Merge videos).

[User guide in Thai](docs/usage.md) · [Build Windows packages](docs/windows-packages.md) · [Dependency licenses](docs/dependency-licenses.md)

---

<details><summary>Usage reference, troubleshooting, and development</summary>

Portable ZIP with your own FFmpeg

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

##

Supported filenames and output naming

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

##

</details>

---

## 💬 Feedback

Report bugs or suggest features on [GitHub Issues](https://github.com/Ntdpz/NZN-ClipJoin/issues). Include the app version, Windows version, and steps to reproduce the issue in bug reports. For code changes, fork the repository, run the tests, and describe how you verified the change in your [pull request](https://github.com/Ntdpz/NZN-ClipJoin/pulls).

---

<div align="center">
  <br />
  <a href="https://github.com/Ntdpz">
    <img src="assets/signature-nzn.png" height="65" alt="Created by NZN" />
  </a>
  <p>
    <b>Developed by NZN</b><br />
    <sub><a href="https://github.com/Ntdpz?tab=repositories">More apps by NZN</a> • Open source (<a href="LICENSE">MIT</a>)</sub>
  </p>
</div>
