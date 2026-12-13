param(
    [Parameter(Mandatory)] [string] $SourceArchive,
    [Parameter(Mandatory)] [string] $ToolchainDirectory,
    [ValidateRange(1, 128)] [int] $Jobs = 8,
    [string] $OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist/ffmpeg-win-x64')
)

$ErrorActionPreference = 'Stop'
$archive = (Resolve-Path -LiteralPath $SourceArchive).ProviderPath
$kit = (Resolve-Path -LiteralPath $ToolchainDirectory).ProviderPath
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$hash = '0AC7C9B9806B58EDA00A528DCBA316A2F33D291D949438900EFA811D04B051BD'
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $hash) {
    throw 'Expected the FFmpeg n9.1 source archive from codeload.github.com/FFmpeg/FFmpeg/tar.gz/refs/tags/n9.1.'
}

$stage = Join-Path $target ('.ffmpeg-build-' + [guid]::NewGuid().ToString('N'))
$bin = Join-Path $kit 'bin'
$originalPath = $env:Path
$pushed = $false
New-Item -ItemType Directory -Path $stage -Force | Out-Null

try {
    & tar.exe -xf $archive -C $stage
    if ($LASTEXITCODE -ne 0) { throw 'FFmpeg source extraction failed.' }
    $source = Join-Path $stage 'FFmpeg-n9.1'
    # The GitHub archive has no FF_VERSION. Supply it as in an FFmpeg release tarball
    # so version.sh uses the release number instead of the surrounding project's Git revision.
    $releaseVersion = (Get-Content -Raw -LiteralPath (Join-Path $source 'RELEASE')).Trim()
    [IO.File]::WriteAllText((Join-Path $source 'FF_VERSION'), "$releaseVersion`n", [Text.Encoding]::ASCII)
    $env:Path = "$bin;$originalPath"
    Push-Location -LiteralPath $source
    $pushed = $true
    $configure = @('--target-os=mingw32', '--arch=x86_64', '--enable-static', '--disable-shared',
        '--disable-autodetect', '--disable-network', '--disable-doc', '--disable-debug', '--disable-x86asm', '--disable-ffplay')
    & (Join-Path $bin 'sh.exe') ./configure @configure
    if ($LASTEXITCODE -ne 0) { throw 'FFmpeg configure failed.' }
    & (Join-Path $bin 'make.exe') -j $Jobs V=1 ffmpeg.exe ffprobe.exe
    if ($LASTEXITCODE -ne 0) { throw 'FFmpeg build failed.' }

    $binaries = Join-Path $target 'bin'
    $sources = Join-Path $target 'source'
    New-Item -ItemType Directory -Path $binaries,$sources -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $source 'ffmpeg.exe'),(Join-Path $source 'ffprobe.exe') -Destination $binaries
    Copy-Item -LiteralPath $archive -Destination (Join-Path $sources 'FFmpeg-n9.1.tar.gz')
    Copy-Item -LiteralPath (Join-Path $source 'COPYING.LGPLv2.1'),(Join-Path $source 'LICENSE.md'),
        (Join-Path $kit 'COPYING.MinGW-w64-runtime.txt'),$PSCommandPath -Destination $sources
    $version = & (Join-Path $bin 'gcc.exe') --version | Select-Object -First 1
    if ($LASTEXITCODE -ne 0) { throw 'Unable to read the toolchain version.' }
    @(
        'FFmpeg n9.1 source: https://codeload.github.com/FFmpeg/FFmpeg/tar.gz/refs/tags/n9.1'
        "Source archive SHA-256: $hash"
        "Compiler: $version"
        'Toolchain: https://github.com/skeeto/w64devkit/releases/tag/v2.12.0'
        "Configure: ./configure $($configure -join ' ')"
    ) | Set-Content -LiteralPath (Join-Path $sources 'build-info.txt') -Encoding UTF8
    Get-Item -LiteralPath (Join-Path $binaries 'ffmpeg.exe'),(Join-Path $binaries 'ffprobe.exe')
}
finally {
    if ($pushed) { Pop-Location }
    $env:Path = $originalPath
    $resolvedStage = (Resolve-Path -LiteralPath $stage).ProviderPath
    $resolvedTarget = (Resolve-Path -LiteralPath $target).ProviderPath
    if ((Split-Path -Parent $resolvedStage) -eq $resolvedTarget -and
        (Split-Path -Leaf $resolvedStage) -match '^\.ffmpeg-build-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}
