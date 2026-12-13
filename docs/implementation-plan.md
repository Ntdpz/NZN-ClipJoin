# Implementation plan

## V0.1 — Core Engine

- [x] Check the workspace, Git, the .NET SDK, FFmpeg, and FFprobe. Initialize a local Git repository.
- [x] Create the .NET 10 solution with a core library and an xUnit test project.
- [x] Parse HERO7 filenames and group clips by source directory, prefix, and recording ID.
- [x] Sort chapters numerically and report gaps, duplicates, and unsupported files.
- [x] Verify the five expected recordings using the supplied fixture of 20 filenames.
- [x] Build and test the solution and document the core API and known issues.

Verification on Windows x64 with SDK 10.0.405: Release build succeeded with zero warnings or errors. All 20 xUnit cases passed.

Environment check: Git 2.56.1 was available. The .NET SDK was installed locally for development. Neither FFmpeg nor FFprobe was on `PATH` during this phase.

## V0.2 — Video Processing

- [x] Inspect ordered stream configurations, duration, and size using FFprobe. Skip incompatible recordings.
- [x] Copy single-file recordings and remux multi-chapter recordings with FFmpeg stream copy.
- [x] Check output capacity and FAT32, write to a temporary location, verify streams, and publish without overwriting.
- [x] Verify the processing pipeline with generated media, including cancellation, error isolation, and GPMD sample counts.

Phase verification: Release build succeeded and the 28 cases present at the end of V0.2 passed with FFmpeg 9.1.

## V0.3 — Desktop Application

- [x] Add a WPF/MVVM interface for browsing, dragging, and pasting folder paths.
- [x] Show recordings, expandable chapter rows, warnings, selection, settings, and queued results.
- [x] Display current and overall progress, bytes written, measured throughput, ETA, and elapsed time. Support cancellation.

Phase verification: Release build succeeded and all 28 cases passed. Opening the app, importing generated or sampled media, and selecting an output folder enabled a working merge.

## V1.0 — Portable Windows Release

- [x] Verify the self-contained Windows x64 ZIP and launch its executable.
- [x] Import all 20 supplied files (69.78 GB) as five recordings in the final UI and verify chapter expansion.
- [x] Merge two short excerpts copied from HERO7 chapters through the UI. FFprobe reported H.264 at 2704×1520 and 60000/1001 fps, AAC, and two GPMD samples whose SHA-256 packet hashes matched both source excerpts. A single-file result matched its source SHA-256.
- [x] Exercise the default skip and explicit removal paths for unsupported timecode in integration tests. Real HERO7 inspection identified separate tmcd and fdsc tracks.
- [x] Document [usage](usage.md), [dependencies and licenses](dependency-licenses.md), and the [running UI](screenshot.jpg).

Final verification: Release build completed with zero warnings or errors and 30/30 xUnit cases passed, including the media tests. The app was launched on Windows 11 x64. The whole 69.78 GB source batch, Windows 10, and preservation of every private GoPro atom were outside this verification run.

## V1.0.1 — Merge confirmation

- [x] Ask for approval when the first compatible recording requires omitting GoPro timecode or SOS. The choice applies to the current batch.
- [x] Show a clear message if zero files were saved, with a results view that lists the reason for each skipped file.
- [x] Verify ZIP contents and run 31/31 cases, including denying and granting approval before the writer starts. Confirm that the existing single-file result in Videos matches its source SHA-256.

## V1.0.2 — Desktop layout

- [x] Group folder controls in a side panel. Give recordings their own table and show one segment per chapter.
- [x] Align batch progress and actions in the footer. Apply the dark UI to settings, results, and the track approval dialog.
- [x] Render the standard and minimum window sizes, including an expanded recording. Refresh the [UI preview](screenshot.png).
- [x] Verify the portable ZIP and pass all 31 automated cases.

## V1.1.0 — Recording preview

- [x] Play source chapters in merge order, seek on a shared timeline, and jump back from a selected cut to preview its transition.
- [x] Read a thumbnail from each chapter on demand using FFmpeg and keep preview data in memory.
- [x] Verify playback, pause, a cross-chapter seek, and automatic transition using generated H.264 clips. Open the first two original HERO7 chapters at 2704×1520.
- [x] Pass 38 automated cases, including timeline boundaries and preview thumbnail extraction. Add the [preview screenshot](preview.png) to the usage documentation.

## V1.1.1 — App mark

- [x] Add the [ClipJoin mark](logo.png) to the WPF header and embed a multi-size Windows icon in the application.
- [x] Refresh the portable package, confirm the mark in the published executable, and pass all 38 automated cases.

## V1.2.0 — Readable Thai workspace

- [x] Organize the app around folder selection, preview and selection, and merge. Show the reason when merging is unavailable.
- [x] Localize the main window, preview, settings, consent, and results. Add a light default and a saved dark option.
- [x] Inspect empty, populated, and compact windows. The checked text and control-label color pairs measured at least 6.05:1 contrast.
- [x] Verify the Thai existing-output message without overwriting the test file, check preview playback, verify the portable ZIP, and pass all 38 automated cases.

## V1.2.1 — Visual action cues

- [x] Add consistent outline icons to workspace actions, recording states, preview controls, settings, and confirmation dialogs.
- [x] Show chapter cuts on the preview timeline and verify the marker's position and selection state with a two-chapter clip.
- [x] Refresh the screenshots and portable ZIP. Verify all 38 automated cases and preview playback.

## V1.2.2 — Icon-only actions

- [x] Use icon-only buttons in the main window, preview, and settings. Give each action a tooltip and an accessible name.
- [x] Inspect standard and compact layouts. Verify 27 icon buttons, playback across chapter boundaries, and all 38 automated tests.
- [x] Check the portable ZIP against all seven published files and launch the updated executable.

## V1.3.0 — Inline viewer and chapter filmstrip

- [x] Switch the recording browser to cover images and move playback, seeking, and the chapter filmstrip into the workspace.
- [x] Give the active recording and the next available action a distinct visual treatment. Keep playback selection independent from the merge queue.
- [x] Inspect both workspace sizes, open two original HERO7 chapters, and exercise playback across a generated chapter boundary. Pass all 38 tests and verify the portable ZIP.
