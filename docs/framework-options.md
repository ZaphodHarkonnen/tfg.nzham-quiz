# Framework options considered

This document records the GUI stacks evaluated before choosing **C# / .NET with
Avalonia UI** for the NZART quiz application, and why the alternatives were not
chosen. It is meant as a decision record, not a tutorial.

## Requirements that drove the choice

- Native-feeling Linux desktop application (Pop!_OS 24.04 / GNOME).
- Reads a single JSON question bank (~600 questions, 30 topics, 15 figure images).
- Persistent per-question statistics.
- Simple two-screen UI: a quiz screen and a statistics screen.
- Minimal system-level dependencies so the app builds and runs on a stock machine.
- Room to grow towards a "focus on a section" filter.

## Candidates

| Option | Language | Look | Extra system deps | Verdict |
|---|---|---|---|---|
| **Avalonia UI** | C# | Cross-platform, Fluent theme | None | **Chosen** |
| GTK4 (Gir.Core / GtkSharp) | C# | Native GNOME | `libgtk-4-dev`, `libadwaita-1-dev` | Rejected |
| GTK4 (`gtk4-rs`) | Rust | Native GNOME | `libgtk-4-dev` | Rejected |
| `iced` / `slint` / `egui` | Rust | Custom-rendered | None | Viable alternative |
| Tkinter | Python | Basic | None | Rejected (least suitable long-term) |
| Electron / Tauri | JS / Rust | Web-based | Varies | Rejected (heavier) |

### Avalonia UI (C#) — chosen

- Declarative XAML with MVVM, a close mental model to the React components in the
  existing `nzham-exam-prep` web app (this project reuses its `nzart.json`).
- Ships its own renderer (Skia), so **no GTK/Qt development headers are needed**.
  This matters: the target machine had no `libgtk-4-dev` installed.
- Strong typing and a mature toolchain; `Microsoft.Data.Sqlite` covers statistics
  storage with no external server.
- `dotnet publish` produces a self-contained binary for distribution.

Trade-off: not pixel-identical to GNOME's libadwaita styling, and the first build
requires a NuGet restore.

### GTK4 with C# bindings — rejected

Native GNOME appearance via `Gir.Core` or `GtkSharp`. Rejected because it requires
installing `libgtk-4-dev` (and usually `libadwaita-1-dev`) with `sudo`, adding a
setup step for every developer and build machine, for a visual gain that a small
quiz tool does not need. The C# GTK4 binding ecosystem is also less polished than
Avalonia's.

### GTK4 with `gtk4-rs` (Rust) — rejected

The canonical Linux-native Rust GUI. Same `libgtk-4-dev` dependency as the C#
option, plus more boilerplate for a form-driven app. Worth revisiting only if a
fully GNOME-native look becomes a hard requirement.

### `iced` / `slint` / `egui` (Rust) — viable alternative

Pure-Rust GUIs with no system GUI dependencies; `slint` in particular has a
declarative markup style that maps well onto this kind of app. Kept as the
"interesting Rust option" but not built now per the project scope. If a Rust
version is ever wanted for comparison, `iced` (Elm-style) or `slint` (declarative)
would be the starting points, with `serde_json` for parsing and `rusqlite`
(bundled SQLite) for statistics.

### Tkinter (Python) — rejected

Zero setup and fastest to a prototype, but the least capable UI toolkit of the set
and not aligned with the goal of exploring a compiled-desktop stack.

### Electron / Tauri — rejected

Web technology in a desktop shell. The existing project is already a React web
app; a second browser-based stack would add runtime weight without demonstrating a
compiled-desktop approach. Tauri (Rust + web UI) would be the lighter of the two
if web UI were required, but native-widget stacks were preferred.

## Summary

Avalonia gives a native desktop binary, a typed data/stats layer, and no system GUI
packages to install. It was the best fit for the constraints above, while the
GTK4 and Rust options remain documented paths if the look or language preference
changes later.
