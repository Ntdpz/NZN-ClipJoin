# Windows packages

The release packages for Windows x64 contain the self-contained .NET app, FFmpeg, and FFprobe. Once downloaded, all three packages run offline.

| Package | First run |
| --- | --- |
| `NZN-ClipJoin-Run-win-x64.exe` | Double-click to prepare the files and start the app. The launcher reuses its copy in `%LOCALAPPDATA%\NZN-ClipJoin\Standalone` next time. |
| `NZN-ClipJoin-Setup-win-x64.exe` | Install for the current user. Setup adds a Start menu shortcut and an entry under **Settings → Apps → Installed apps**. That entry runs the uninstaller. |
| `NZN-ClipJoin-Portable-win-x64.zip` | Extract all files, then open `NZN-ClipJoin.exe`. The app finds the tools in the extracted `tools` folder. |

The installer removes its own files, shortcut, and Windows uninstall entry. Keep outputs in the separate destination folder selected in the app. The uninstaller leaves user-created files such as local settings in the installation folder.

The launcher and installer are unsigned builds. Windows may show a warning depending on how the files were downloaded.

## Build from source

Use Windows x64, the .NET 10 SDK, NSIS, and the x64 edition of w64devkit. Extract the toolchain and download the FFmpeg n9.1 source archive. The FFmpeg build script checks the SHA-256 of the archive before building. [NSIS downloads](https://nsis.sourceforge.io/Download) · [w64devkit v2.12.0](https://github.com/skeeto/w64devkit/releases/tag/v2.12.0) · [FFmpeg n9.1 source archive](https://codeload.github.com/FFmpeg/FFmpeg/tar.gz/refs/tags/n9.1)

From the project root, set the paths to match your machine and run both scripts.

```powershell
.\scripts\Build-FFmpeg.ps1 -SourceArchive 'C:\Build\FFmpeg-n9.1.tar.gz' `
    -ToolchainDirectory 'C:\Build\w64devkit' -Jobs 8
.\scripts\Publish-Windows.ps1 -Dotnet 'C:\dotnet\dotnet.exe' `
    -MakeNsis 'C:\Program Files (x86)\NSIS\makensis.exe'
```

`Build-FFmpeg.ps1` creates `dist/ffmpeg-win-x64/` with the two executables and their source and notices. `Publish-Windows.ps1` packages them into the three downloads in `dist/windows-x64/`. For a different FFmpeg build directory produced by the same script, pass it as `-FfmpegBundle`.

The release packages carry the FFmpeg source and build instructions under `licenses/ffmpeg/`. [Dependency licenses](dependency-licenses.md)
