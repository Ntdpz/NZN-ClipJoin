# Dependency licenses

## NZN-ClipJoin

The project source is released under the MIT license in the repository's LICENSE file.

## .NET Desktop runtime

The Windows x64 portable build includes the .NET Desktop runtime. The ZIP contains the license and notices from the .NET Core runtime pack and the license from the Windows Desktop runtime pack used to publish it. Some Windows runtime components have additional Microsoft terms. [Microsoft .NET license information for Windows](https://github.com/dotnet/core/blob/main/license-information-windows.md)

## FFmpeg and FFprobe

NZN-ClipJoin invokes FFmpeg and FFprobe as separate executables. Obtain them from an FFmpeg Windows build provider. The project's portable ZIP distributes the app and its .NET runtime. Development and integration tests used Gyan's FFmpeg 9.1 Essentials build, which enables GPL components. FFmpeg build options and bundled libraries determine the terms for redistribution of a particular binary. [FFmpeg downloads](https://ffmpeg.org/download.html) · [FFmpeg licensing](https://ffmpeg.org/legal.html) · [Gyan release](https://github.com/GyanD/codexffmpeg/releases/tag/9.1)
