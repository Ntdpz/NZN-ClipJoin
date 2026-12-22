# NZN-ClipJoin design

The desktop workspace keeps source and output paths above a recording browser and inline viewer. The viewer's filmstrip shows the chapter order before merging. Settings, consent, and results use the same Thai interface and palette.

| Element | Treatment |
| --- | --- |
| Logo | Draw a violet owl with angular eyes and a play triangle for ClipJoin. The Ntdpz channel artwork informs the palette. The workspace, Windows icon, and installer use the ClipJoin mark. |
| Theme | Use violet `#8106AE` on light surfaces and lilac `#D48DFF` on dark surfaces for the primary action, focus, selection, and timeline. Keep FFmpeg readiness green. |
| Type | Leelawadee UI with Segoe UI fallback. Use 16–18 DIP for controls, 14 DIP for supporting text, and 20–24 DIP for names and headings. |
| Layout | Keep both folder paths above the split workspace. The browser uses a cover, recording ID, chapter count, and input size. |
| Discoverability | Use outline icons with tooltips and accessible names for routine actions. Use a text-only primary action that switches to folder selection when the output is missing. |
| Preview | Follow the filmstrip pattern from Final Cut Pro. Each frame selects a chapter in the inline player. Mark each cut on the seek bar and make the active cut distinguishable. |
| Feedback | Surface progress and results in the workspace. Show reasons for skipped items and require the existing decision before omitting camera tracks. |
| Accessibility | Use a visible keyboard focus ring, preserve native tab order, and pair status colors with text. Aim for at least 4.5:1 contrast for normal text. |

[Final Cut Pro browser views](https://support.apple.com/en-gb/guide/final-cut-pro/verd00d3ae7/mac) · [NN/g usability heuristics](https://www.nngroup.com/articles/ten-usability-heuristics/) · [W3C contrast guidance](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum)
