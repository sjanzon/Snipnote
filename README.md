# Snipnote

**English** · [Deutsch](README.de.md)

A lean screenshot tool for Windows. Snipnote sits in the system tray, captures a region, a window or the entire
screen with `PrtScn`, and opens the result in an editor right away.

![Snipnote editor with a highlighted row, a pixelated card number, numbers, an arrow and a speech bubble](docs/images/en/editor.png)

**Contents:** [Features](#features) · [Installation](#installation) · [Getting started](#getting-started) ·
[Keyboard and mouse](#keyboard-and-mouse) · [Settings](#settings) · [Privacy](#privacy) ·
[Known limitations](#known-limitations) · [Building from source](#building-from-source) · [License](#license)

## Features

### Capture with pixel precision

Drag a region or click a window. A magnifier shows the exact pixel under the pointer and the size of the selection.
Optional crosshair lines across the whole screen help you line things up.
You can also repeat the last region, capture the entire screen, or use a delay to catch open menus.

![Selecting a region with the magnifier](docs/images/en/capture.png)

### Annotate and redact

- Arrows, lines, rectangles, ellipses and freehand drawing
- Text, speech bubbles and automatic numbering, each with its own text, background and border color; borders are rounded, square, dashed or dotted
- Three bubble shapes (rectangular, oval, cloud) and three kinds of tails, which you can point anywhere
- Highlighter, pixelation, and shapes that cover an area with color or remove it from the image
- Crop, scale, rotate by any angle, flip, unlimited undo and redo
- Elements stay editable: select them later to move, recolor or delete them
- Elements may extend beyond the screenshot, and the image grows with them
- Copy to the clipboard or save as PNG or JPG
- If you prefer, skip the editor and copy captures directly, or choose each time

New areas around the screenshot are transparent in PNG files and white in JPG files.

### Append while scrolling

Capture a region, scroll down and append the next section. Snipnote finds the overlap and joins both captures. Repeat this
as often as you like. If no overlap is found, the new capture is placed below in full.

![Two captures of a scrolled page become one continuous image](docs/images/en/scrolling.png)

### Copy text from images

Text recognition uses the engine built into Windows. Drag a region or read the entire image, and the text is on your
clipboard. It works offline, and nothing leaves your computer. Pixelated and removed areas stay unreadable.

![Recognizing text in a selected region](docs/images/en/ocr.png)

### Make it yours

Light and dark theme plus well-known color schemes such as Nord, Dracula, Gruvbox, Catppuccin and Solarized, English and
German, freely assignable shortcuts, magnifier, default tool and color, file format
and more.

![Theme selection in the settings, shown in the Nord theme](docs/images/en/themes.png)

## Installation

Requires 64-bit Windows 10 (version 2004 or later) or Windows 11.

1. Download `Snipnote-Setup-<version>.exe` from the [releases](../../releases).
2. Run it and choose whether to install it just for you or for all users, then pick your language. Only the installation
   for all users needs admin rights. .NET is included.

The installer is not signed, so Windows may show a warning. In that case, click “More info” and then “Run anyway”.

**Updating:** Run the newer installer. It keeps your settings and the choice between “just me” and “all users”. To change
that choice, uninstall Snipnote first.

**Uninstalling:** Use the Windows settings under “Apps”. Your Snipnote settings are kept in `%AppData%\Snipnote`. Delete that
folder if you no longer need them.

## Getting started

1. Start Snipnote. Its icon appears in the system tray, possibly behind the small arrow.
2. Press `PrtScn` or click the tray icon. Drag a region, or click a window to capture all of it.
3. The editor opens. Pick a tool on the left, its options appear in the bar at the bottom.
4. Press `Ctrl+C` to copy the image or `Ctrl+S` to save it.

Right-click the tray icon for all capture modes, the settings and starting Snipnote with Windows.

If `PrtScn` does not respond, another program is using the key. Snipnote takes it over as soon as it becomes available.

## Keyboard and mouse

### Capture

These shortcuts work everywhere in Windows and can be changed in the settings.

| Shortcut | Action |
|---|---|
| `PrtScn` | Capture a region or window |
| `Shift+PrtScn` | Capture the last region again |
| `Ctrl+PrtScn` | Delayed capture |
| `Ctrl+Shift+PrtScn` | Capture the entire screen |
| `Ctrl+Alt+PrtScn` | Append after scrolling |
| `Esc` or right-click | Cancel the selection |

### Tools in the editor

Each tool has its own key, which is also shown in its tooltip. The keys depend on the language of the user interface, the
[German README](README.de.md#werkzeuge-im-editor) lists the German ones.

| Key | Tool |
|---|---|
| `S` | Select |
| `A` | Arrow |
| `L` | Line |
| `R` | Rectangle |
| `E` | Ellipse |
| `F` | Freehand |
| `T` | Text |
| `B` | Speech bubble |
| `N` | Numbering |
| `H` | Highlighter |
| `P` | Pixelate |
| `C` | Crop/Scale |
| `D` | Rotate/Flip |
| `O` | Recognize and copy text |

### Editing

| Shortcut | Action |
|---|---|
| `Ctrl+C` | Copy the image to the clipboard |
| `Ctrl+S` | Save as PNG or JPG |
| `Ctrl+Z` | Undo |
| `Ctrl+Y` or `Ctrl+Shift+Z` | Redo |
| `Del` | Delete the selected element |
| Arrow keys | Move the selected element by 1 pixel |
| `Shift`+arrow keys | Move the selected element by 10 pixels |
| `Shift` while drawing or resizing | Squares, circles, and lines in steps of 45° |
| `Enter` or `F2` | Edit the selected text or speech bubble |
| Double-click with the Select tool | Edit the text or speech bubble |
| `Enter` while typing | New line |
| `Ctrl+Enter` or `Esc` while typing | Finish the text |
| `Enter` or double-click while cropping | Apply the crop |
| `Esc` | Step by step: cancel the current action, discard the crop, deselect, switch to the Select tool |

### View

| Shortcut | Action |
|---|---|
| `Ctrl`+mouse wheel | Zoom in or out at the pointer |
| Mouse wheel | Scroll vertically |
| `Shift`+mouse wheel | Scroll horizontally |
| Drag with the middle mouse button | Move the view |
| Click the zoom percentage | Switch between original size and fit to window |

## Settings

| Page | What you can change |
|---|---|
| General | Theme, language, start with Windows |
| Capture | Shortcuts, delay (3, 5 or 10 seconds), include the mouse pointer, after capturing: open the editor, also copy, copy only or ask every time |
| Magnifier | Size, magnification, crosshair in the magnifier and across the screen |
| Editor | Toolbar at the bottom or top, tool and color when opening, file format, JPG quality, close after copying or saving |

Shortcuts can use `PrtScn`, `Pause`, `Scroll Lock` and `F1` to `F24`, with or without modifier keys. Other keys need
`Ctrl+Shift` or `Alt+Shift`, so that shortcuts never get in the way of typing.

![Settings window with the keyboard shortcuts](docs/images/en/settings.png)

## Privacy

Snipnote needs no account and no internet connection, and it sends no data. Screenshots only exist in memory until you save or
copy them, there is no history. The settings are stored in `%AppData%\Snipnote\settings.json`.

## Known limitations

- When you capture a window by clicking it, other windows covering it are captured too.
- Appending only works when scrolling down, and no longer after cropping or rotating.
- Freehand strokes can be moved but not resized.
- After rotating by a free angle, existing elements become part of the image. Steps of 90° and flipping keep them editable.
- Text recognition needs a Windows language with OCR support. If it is missing, Snipnote tells you where to add it.

## Building from source

You need Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Run the commands in the folder of the repository.

```powershell
dotnet run --project src\Snipnote
```

To build the installer, you also need [Inno Setup 6](https://jrsoftware.org/isinfo.php). The result ends up in `installer\out`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File installer\bauen.ps1
```

`neustart.ps1` closes a running Snipnote, rebuilds it and starts it again, which is handy during development.

The test programs run in Git Bash with `bash tests/run.sh`, or individually with `bash tests/run.sh Editor`. They briefly
open real windows, and their output is in German.

| Folder | Content |
|---|---|
| `src/Snipnote` | The application |
| `tests` | Test programs, and `Readmebilder`, which creates the images in this README |
| `installer` | Inno Setup script and build script |
| `docs/images` | Images for the READMEs |

Snipnote is written in C# with WPF and uses no NuGet packages.

## Contributing

Bug reports and suggestions are welcome in the [issues](../../issues). For bugs, please include your Windows version, the
scaling of your monitors and the steps that lead to the problem.

## License

Copyright © 2026 Sven Janzon

Snipnote is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as
published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
It comes without any warranty. See [LICENSE](LICENSE) for details.

The installer also contains the .NET runtime by Microsoft, which has its own license terms. They are in the `licenses` folder of
the installation.
