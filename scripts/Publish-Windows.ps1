param(
    [string] $Dotnet = 'dotnet',
    [string] $MakeNsis = 'makensis',
    [string] $FfmpegBundle = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist/ffmpeg-win-x64')
)

$ErrorActionPreference = 'Stop'
$nsisCompiler = (Get-Command -Name $MakeNsis -CommandType Application -ErrorAction Stop).Source
$nsisLicense = Join-Path (Split-Path -Parent $nsisCompiler) 'COPYING'
$repo = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $repo 'dist'
$release = Join-Path $dist 'windows-x64'
$stage = Join-Path $dist ('.windows-package-' + [guid]::NewGuid().ToString('N'))
$version = ([xml](Get-Content -Raw -LiteralPath (Join-Path $repo 'src/NZN.ClipJoin.App/NZN.ClipJoin.App.csproj'))).Project.PropertyGroup.Version
$tools = (Resolve-Path -LiteralPath $FfmpegBundle).ProviderPath
$sourceFiles = @('FFmpeg-n9.1.tar.gz', 'COPYING.LGPLv2.1', 'LICENSE.md', 'COPYING.MinGW-w64-runtime.txt',
    'Build-FFmpeg.ps1', 'build-info.txt')

foreach ($file in 'bin/ffmpeg.exe','bin/ffprobe.exe') {
    Get-Item -LiteralPath (Join-Path $tools $file) | Out-Null
}
foreach ($file in $sourceFiles) {
    Get-Item -LiteralPath (Join-Path $tools "source/$file") | Out-Null
}

New-Item -ItemType Directory -Path $stage -Force | Out-Null
try {
    & (Join-Path $PSScriptRoot 'Publish-Portable.ps1') -Dotnet $Dotnet -OutputDirectory $stage | Out-Host
    $payload = Join-Path $stage 'portable-win-x64'
    $payloadTools = Join-Path $payload 'tools'
    $payloadSources = Join-Path $payload 'licenses/ffmpeg'
    New-Item -ItemType Directory -Path $payloadTools,$payloadSources -Force | Out-Null
    Copy-Item -LiteralPath $nsisLicense -Destination (Join-Path $payload 'licenses/NSIS-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $tools 'bin/ffmpeg.exe'),(Join-Path $tools 'bin/ffprobe.exe') -Destination $payloadTools
    foreach ($file in $sourceFiles) {
        Copy-Item -LiteralPath (Join-Path $tools "source/$file") -Destination $payloadSources
    }

    $entries = @(Get-ChildItem -LiteralPath $payload -Recurse -File | Sort-Object FullName)
    $payloadHash = ($entries | Get-FileHash -Algorithm SHA256).Hash -join ''
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $digest = $sha.ComputeHash([Text.Encoding]::ASCII.GetBytes($payloadHash))
        $contentId = [BitConverter]::ToString($digest).Replace('-', '').Substring(0, 16)
    }
    finally { $sha.Dispose() }
    $removeFiles = Join-Path $stage 'UninstallFiles.nsh'
    $removals = foreach ($file in $entries) {
        $relative = $file.FullName.Substring($payload.Length + 1)
        'Delete "$INSTDIR\{0}"' -f $relative
    }
    $removals += foreach ($directory in Get-ChildItem -LiteralPath $payload -Recurse -Directory | Sort-Object FullName -Descending) {
        $relative = $directory.FullName.Substring($payload.Length + 1)
        'RMDir "$INSTDIR\{0}"' -f $relative
    }
    $removals | Set-Content -LiteralPath $removeFiles -Encoding ASCII
    $installerScript = Join-Path $PSScriptRoot 'NZN-ClipJoin.nsi'
    $nsisOptions = @('/V2', "/DAppVersion=$version", "/DPayloadDir=$payload", "/DPayloadId=$version-$contentId",
        "/DUninstallFiles=$removeFiles")
    $standalone = Join-Path $stage 'NZN-ClipJoin-Run-win-x64.exe'
    $installer = Join-Path $stage 'NZN-ClipJoin-Setup-win-x64.exe'
    & $nsisCompiler @nsisOptions '/DStandalone' "/DPackageFile=$standalone" $installerScript
    if ($LASTEXITCODE -ne 0) { throw 'Standalone EXE creation failed.' }
    & $nsisCompiler @nsisOptions "/DPackageFile=$installer" $installerScript
    if ($LASTEXITCODE -ne 0) { throw 'Installer creation failed.' }

    $zip = Join-Path $stage 'NZN-ClipJoin-Portable-win-x64.zip'
    Compress-Archive -Path (Join-Path $payload '*') -DestinationPath $zip -CompressionLevel Fastest
    New-Item -ItemType Directory -Path $release -Force | Out-Null
    Copy-Item -LiteralPath $standalone,$installer,$zip -Destination $release -Force
    Get-ChildItem -LiteralPath $release -File | Select-Object FullName,Length
}
finally {
    $resolvedStage = (Resolve-Path -LiteralPath $stage).ProviderPath
    $resolvedDist = (Resolve-Path -LiteralPath $dist).ProviderPath
    if ((Split-Path -Parent $resolvedStage) -eq $resolvedDist -and
        (Split-Path -Leaf $resolvedStage) -match '^\.windows-package-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}
