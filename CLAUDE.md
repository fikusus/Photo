# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
dotnet build
dotnet run
```

No solution file — the single `.csproj` at the repo root is the entry point.

## Project Overview

**ImageCompositorApp** is a WPF desktop application (.NET 8, Windows) for compositing photos onto template/layout images. It targets photography workflows — overlaying customer photos onto frames/templates, with optional printing support. It also has Steam Deck controller mapping for quick profile switching via function keys.

## Tech Stack

- .NET 8 (`net8.0-windows`), C# 12, WPF + WinForms interop
- `System.Drawing.Common` for all image manipulation (GDI+)
- `AllowUnsafeBlocks` is enabled
- No test project exists

## Architecture

**This is a code-behind WPF app, not MVVM.** Almost all logic lives in `MainWindow.xaml.cs` (~4800 lines). There is no ViewModel layer, dependency injection, or service abstraction beyond `ImageCompositorService`.

Key classes:

- **`MainWindow`** — The entire application UI and business logic: file watchers, image navigation, preview rendering, compositing orchestration, profile save/load, printing, zoom controls, and Steam Deck hotkey handling. All event handlers are wired from XAML code-behind.
- **`ImageCompositorService`** — Stateful service that loads a layout/template image and composites input photos onto it. Handles frame type detection (rectangular, circular, oval, complex), mask generation, feathering, grayscale, and multi-image compositing. Outputs 300 DPI PNGs.
- **`ProfileData`** — Plain data class for serializing/deserializing profile settings (template path, folders, image positions/sizes/scales for up to 3 images, grayscale flags, layout selection, zoom level, print format preference).
- **`MappingRowViewModel`** — Simple INotifyPropertyChanged VM for Steam Deck F-key to profile path bindings.
- **`SteamDeckMappingWindow`** — Secondary window for configuring Ctrl+F1–F12 hotkey-to-profile mappings, persisted as `steamdeck_mapping.json`.
- **`FrameType`** — Enum: AutoDetect, Rectangular, Circular, Oval, Complex, CustomMask.

## Key Patterns

- **FileSystemWatcher** monitors input and output folders for auto-processing and auto-printing newly added images.
- **DispatcherTimer** debounces UI changes (preview updates at 300ms, size text box changes at 350ms).
- **Profiles** are JSON files (`ProfileData` serialized via `System.Text.Json`). Settings also persist to `latest.json` and `app_config.json` in the app's base directory.
- The app supports 1, 2, or 3 image compositing modes with independent position/scale/size/grayscale controls per image.
- Template images are auto-loaded from a folder and navigable via prev/next. Templates with non-96 DPI are auto-converted.
- Printing uses `System.Drawing.Printing.PrintDocument` with an "internal print format" toggle that controls paper sizing.

## UI Styles

Global styles (buttons, toggles, text boxes, cards, etc.) are defined inline in `App.xaml` using a resource dictionary with named color brushes (`PrimaryColor`, `BackgroundColor`, etc.). The design uses rounded corners, drop shadows, and a slate/indigo color palette.
