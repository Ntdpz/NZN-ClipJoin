param(
    [string] $Dotnet = 'dotnet',
    [string] $OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist')
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$app = Join-Path $repo 'src/NZN.ClipJoin.App'
$dist = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$stage = Join-Path $dist ('.publish-' + [guid]::NewGuid().ToString('N'))
$portable = Join-Path $dist 'portable-win-x64'
New-Item -ItemType Directory -Path $stage,$portable -Force | Out-Null

try {
    $publishArgs = @(
        'publish', (Join-Path $app 'NZN.ClipJoin.App.csproj'), '-c', 'Release', '-r', 'win-x64',
        '--self-contained', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
        '-p:DebugType=none', '-p:DebugSymbols=false', '-o', $stage, '--nologo'
    )
    & $Dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        throw 'Portable publish failed.'
    }

    Copy-Item -LiteralPath (Join-Path $repo 'LICENSE') -Destination (Join-Path $stage 'LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $repo 'docs/usage.md') -Destination (Join-Path $stage 'START-HERE.md')
    Copy-Item -LiteralPath (Join-Path $repo 'docs/dependency-licenses.md') -Destination $stage

    $assets = Get-Content -Raw -LiteralPath (Join-Path $app 'obj/project.assets.json') | ConvertFrom-Json
    $runtimeNames = @('Microsoft.NETCore.App.Runtime.win-x64', 'Microsoft.WindowsDesktop.App.Runtime.win-x64')
    $runtimeDeps = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies |
        Where-Object { $_.name -in $runtimeNames }
    foreach ($runtimeName in $runtimeNames) {
        $runtime = $runtimeDeps | Where-Object name -eq $runtimeName | Select-Object -First 1
        if ($null -eq $runtime -or $runtime.version -notmatch '^\[([^, ]+),') {
            throw "Cannot resolve the runtime pack used for $runtimeName."
        }

        $version = $Matches[1]
        $key = $runtimeName.ToLowerInvariant() + '/' + $version
        $pack = $assets.packageFolders.PSObject.Properties.Name |
            ForEach-Object { Join-Path $_ $key } | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        if (-not $pack) {
            throw "Cannot find the restored runtime pack $key."
        }

        $licenses = @(Get-ChildItem -LiteralPath $pack -File | Where-Object Name -Match '^(LICENSE|THIRD[-_. ]?PARTY)')
        if ($licenses.Count -eq 0) {
            throw "The restored runtime pack $key did not provide license files."
        }

        foreach ($license in $licenses) {
            Copy-Item -LiteralPath $license.FullName -Destination (Join-Path $stage "$runtimeName-$($license.Name)")
        }
    }

    $files = @(Get-ChildItem -LiteralPath $stage -File)
    if (-not ($files.Name -contains 'NZN-ClipJoin.exe')) {
        throw 'Publish did not produce NZN-ClipJoin.exe.'
    }

    $zip = Join-Path $dist 'NZN-ClipJoin-win-x64.zip'
    Compress-Archive -LiteralPath $files.FullName -DestinationPath $zip -CompressionLevel Fastest -Force
    Copy-Item -LiteralPath $files.FullName -Destination $portable -Force
    Get-Item -LiteralPath $zip,(Join-Path $portable 'NZN-ClipJoin.exe') | Select-Object FullName,Length
}
finally {
    $resolvedStage = (Resolve-Path -LiteralPath $stage).ProviderPath
    $resolvedDist = (Resolve-Path -LiteralPath $dist).ProviderPath
    if ((Split-Path -Parent $resolvedStage) -eq $resolvedDist -and
        (Split-Path -Leaf $resolvedStage) -match '^\.publish-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    }
}
