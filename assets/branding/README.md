<picture>
  <source media="(prefers-color-scheme: dark)" srcset="hero-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="hero-light.svg">
  <img alt="CP.ReactiveUI.Primitives.Windows: Windows events as observables" src="hero-dark.png">
</picture>

# Branding

The mark shows an application window with a stream of events that runs through it. The frame is open where the stream enters and leaves.

## Files

| File | Use | Background |
| --- | --- | --- |
| `icon.svg`, `icon-64.png` to `icon-512.png` | The packages and square avatars. | Any |
| `icon-small.svg`, `icon-small-16.png` to `icon-small-32.png` | Sizes of 32 pixels and less. It has fewer details. | Any |
| `icon.ico` | Windows applications. It has the sizes 16, 20, 24, 32, 48, 64, 128, and 256. | Any |
| `mark-light`, `mark-dark` | The mark without a tile. | Light, dark |
| `mark-monochrome-black`, `mark-monochrome-white` | One colour, for print and for notification area icons. | Light, dark |
| `logo-light`, `logo-dark` | The mark with the name, for page headers. | Light, dark |
| `hero-light`, `hero-dark` | The picture at the top of the README. The panel has its own background, so each one is readable on every page. | Any |
| `social-preview-light.png`, `social-preview-dark.png` | The social preview of the repository, 1280 x 640. | Any |

Use the SVG file where you can, and the PNG file with the same name elsewhere.

## Light And Dark Mode

GitHub selects the picture for the mode of the reader:

```html
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/logo-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/logo-light.svg">
  <img alt="CP.ReactiveUI.Primitives.Windows" src="assets/branding/logo-light.svg" height="64">
</picture>
```

nuget.org shows Markdown images only. `dotnet pack` therefore replaces each `<picture>` of the README with its `<img>` file. Use a file there that is readable on light and on dark pages.

## Colours

| Name | Light | Dark |
| --- | --- | --- |
| Signal, start of the gradient | `#1D4ED8` | `#5B9BFF` |
| Signal, end of the gradient | `#0EA5E9` | `#4FD8FF` |
| Event | `#FF5C72` | `#FF5C72` |
| Text | `#0B1B3F` | `#F2F7FF` |
| Secondary text | `#4A5D85` | `#A9BCE0` |
| Panel | `#F8FBFF` to `#DDEBFF` | `#0A1228` to `#12275A` |

The words are outlines of the typeface [Inter](https://github.com/rsms/inter), which has the SIL Open Font License 1.1.

## Rules

- Keep free space around the mark of at least a quarter of its height.
- Do not change the colours, the proportions, or the angle.
- Do not put the mark next to the Windows logo of Microsoft in a way that suggests an endorsement.

## Change The Drawings

`tools/generate-branding.cs` draws every file in this folder. Change the drawing there, then run it from the root of the repository with a folder that has the static Inter font files:

```powershell
dotnet run tools/generate-branding.cs -- <folder with the Inter font files>
```
