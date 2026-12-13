# Dependency licenses

## NZN-ClipJoin

The project source is released under the MIT license in the repository's LICENSE file.

## .NET Desktop runtime

The Windows x64 portable build includes the .NET Desktop runtime. The ZIP contains the license and notices from the .NET Core runtime pack and the license from the Windows Desktop runtime pack used to publish it. Some Windows runtime components have additional Microsoft terms. [Microsoft .NET license information for Windows](https://github.com/dotnet/core/blob/main/license-information-windows.md)

## FFmpeg and FFprobe

NZN-ClipJoin invokes FFmpeg and FFprobe as separate executables. The full Windows packages include a build of FFmpeg n9.1 under LGPL 2.1 or later. The packages include the FFmpeg source archive, the configure options, the build script, and the MinGW-w64 runtime notices in `licenses/ffmpeg/`. [FFmpeg source](https://github.com/FFmpeg/FFmpeg/tree/n9.1) · [FFmpeg licensing](https://ffmpeg.org/legal.html)

The app-only ZIP from `Publish-Portable.ps1` expects FFmpeg and FFprobe from a Windows build provider. The provider's build options and libraries determine the terms for that download. Some development and integration tests used Gyan's FFmpeg 9.1 Essentials build, which enables GPL components. [FFmpeg downloads](https://ffmpeg.org/download.html) · [Gyan release](https://github.com/GyanD/codexffmpeg/releases/tag/9.1)

## NSIS

The standalone launcher and Windows installer are built with NSIS and use its zlib compression module. The packages include `licenses/NSIS-LICENSE.txt`. [NSIS licensing](https://nsis.sourceforge.io/License)
