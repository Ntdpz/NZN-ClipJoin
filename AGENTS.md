# AGENTS.md

## Windows release procedure

A release is ready only after an update from the previous updater-enabled release has been verified for both Installer and Portable. Record the old and new versions, selected assets, and smoke-test results.

1. Identify the last public stable release and obtain its actual Installer and Portable assets. Use a Windows x64 test account or VM. Keep a Portable copy with a settings file and a test file of your own. Install the old Installer into a test path with spaces. For the first updater-enabled release, build a lower-version baseline from the updater-enabled code and use it to exercise both update paths. Older builds without the updater require a manual upgrade. Record this bootstrap exception in the release notes.
2. Set the app project’s `<Version>` in `src/NZN.ClipJoin.App/NZN.ClipJoin.App.csproj` to the next stable `MAJOR.MINOR.PATCH` version. The app, Windows executable metadata, NSIS packages, and Installed Apps entry derive their version from it. Use `vMAJOR.MINOR.PATCH` for the Git tag and use the same version in release notes and any version references you change.
3. Prepare the .NET 10 SDK, NSIS, and FFmpeg bundle per the [Windows packaging guide](docs/windows-packages.md). Set `$env:NZN_CLIPJOIN_FFMPEG_DIR = "$PWD/dist/ffmpeg-win-x64/bin"` so the integration tests run. Run `dotnet test NZN-ClipJoin.slnx -c Release`, `dotnet build NZN-ClipJoin.slnx -c Release`, and `./scripts/Publish-Windows.ps1`. Check command exit codes and inspect the new artifacts in `dist/windows-x64/`. Compare executable file versions, including the app inside the ZIP, with the tag. Compute SHA-256 for all three files using `Get-FileHash -Algorithm SHA256`.
4. Commit and push the release source and tag the exact commit used for the build. Create a draft in GitHub Releases for that tag, with release notes, and upload all three files explicitly. Keep these names stable because the updater selects assets by exact name.

   | Asset | Use |
   | --- | --- |
   | `NZN-ClipJoin-Setup-win-x64.exe` | Installed app updates |
   | `NZN-ClipJoin-Portable-win-x64.zip` | Portable app updates |
   | `NZN-ClipJoin-Run-win-x64.exe` | Standalone launcher for manual download |

   ```powershell
   $tag = 'vMAJOR.MINOR.PATCH'
   $repo = 'Ntdpz/NZN-ClipJoin'
   gh release create $tag --repo $repo --verify-tag --draft --title $tag --notes-file release-notes.md `
       dist/windows-x64/NZN-ClipJoin-Setup-win-x64.exe `
       dist/windows-x64/NZN-ClipJoin-Portable-win-x64.zip `
       dist/windows-x64/NZN-ClipJoin-Run-win-x64.exe
   ```

5. Compare the uploaded asset digests against the local SHA-256 values using `gh api "repos/$repo/releases/tags/$tag" --jq '.assets[] | [.name,.state,.digest] | @tsv'`. Each asset must be uploaded and have a matching `sha256:` digest. Publish with `gh release edit $tag --repo $repo --draft=false --latest`. Confirm that `gh api "repos/$repo/releases/latest" --jq '.tag_name'` returns the intended tag and that the latest endpoint exposes both update assets with matching digests. [GitHub release API](https://docs.github.com/en/rest/releases/releases#get-the-latest-release)
6. Open the old installed app and click **Check for updates**. Check that the dialog displays the correct old and new versions and selects the Setup EXE. Click **Update & restart** and verify the new version opens from the exact same install folder. Confirm Installed Apps shows the new version. Repeat from the previously extracted Portable app and confirm it selects the Portable ZIP, reopens from the same folder, and retains settings and the test file. The standalone launcher runs an extracted Portable payload in its local cache. If you test that format, confirm reopening the same launcher uses the updated cache.
7. In a disposable Windows copy, exercise Portable rollback with a test ZIP that has the expected EXE version metadata but cannot start or signal readiness. Use a test harness or test feed with the correct digest for those bytes. Confirm the old EXE and any overwritten payload files are restored and the old app restarts. Also verify a digest mismatch is rejected before replacement, and that a check from the new build reports no newer version.
8. Report the release URL and smoke-test evidence only after the checks pass. If a public smoke check fails, stop the readiness announcement, tell the maintainer, and correct the release through the repository's release process. Keep production assets and the public tag tied to the exact tested build.
