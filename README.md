# 🌊 FileRipple

> **Propagate any file across your entire folder tree — instantly.**

FileRipple is a Windows desktop application that copies (or links) a single file
into a root folder and every sub-folder inside it, automatically handling
duplicates and permission inheritance.

**Current version:** 1.0.1 · **Platform:** Windows 10 / 11 x64 · **Runtime:** .NET 8 (self-contained)

---

## Features

| Feature | Details |
|---|---|
| **Full Copy** | Creates an independent binary copy in each folder |
| **Hard Link** | One inode, many directory entries — zero extra disk space (same drive only) |
| **Symbolic Link** | A path alias to the original — works cross-drive (requires Admin or Developer Mode) |
| **Smart skip** | Identical file already present? Skipped silently, no prompt |
| **Auto overwrite** | Same file name, different content? Replaced automatically |
| **Permission inheritance** | Newly created files receive the same ACL as their parent folder |
| **Real-time log** | Colour-coded activity log with timestamps for every action |
| **Cancellable** | Stop the run at any time with the ⏹ Stop button |
| **Adaptive layout** | ScrollViewer layout adapts to any window size or DPI scaling |

---

## Requirements

- **OS:** Windows 10 / 11 (x64)
- **Runtime:** .NET 8 — bundled inside the self-contained EXE, no install needed
- **Symbolic links:** require Administrator privileges or
  [Windows Developer Mode](https://learn.microsoft.com/en-us/windows/apps/get-started/enable-your-device-for-development)

---

## Download & Run

1. Download the `publish\` folder from the [Releases](../../releases) page.
2. Keep all files in the same folder (WPF requires a small set of native DLLs
   alongside the EXE — see note below).
3. Double-click `FileRipple.exe` — no installer required.

> **Note on companion DLLs:** WPF's native rendering engine
> (`wpfgfx_cor3.dll`, `D3DCompiler_47_cor3.dll`, etc.) cannot be embedded
> into a single file. Keep the entire `publish\` folder together; do not move
> `FileRipple.exe` out of it.

---

## Build from Source

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
  (the project also builds with .NET 9 / 10 SDKs)

### Clone and run

```powershell
git clone https://github.com/josejorge/FileRipple.git
cd FileRipple

# Run in development mode (no publish needed)
dotnet run --project FileRipple/FileRipple.csproj
```

### Publish a self-contained release EXE

```powershell
dotnet publish FileRipple/FileRipple.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -o publish
```

Output lands in `publish\FileRipple.exe` (plus companion WPF native DLLs).

---

## Usage

1. Click **Browse…** next to *Target Folder* and pick the root directory.
2. Click **Browse…** next to *File to Propagate* and pick any file.
3. Choose a **Propagation Mode**:
   - **📋 Full Copy** — safe default; independent files; works across drives.
   - **🔗 Hard Link** — space-efficient; source and links share the same data;
     same NTFS drive only.
   - **🔀 Symbolic Link** — lightweight path alias; works cross-drive; requires
     Admin rights or Windows Developer Mode.
4. Click **▶ Start Propagation**.
5. Watch the colour-coded activity log and progress bar update in real time.
6. Click **⏹ Stop** at any time to cancel the run gracefully.

---

## Project Structure

```
FileRipple/                        (solution root)
├── .github/
│   └── ISSUE_TEMPLATE/
│       ├── bug_report.md          Bug report template
│       └── feature_request.md     Feature request template
├── FileRipple/                    (C# project)
│   ├── FileRipple.csproj          WPF project file targeting net8.0-windows
│   ├── App.xaml / App.xaml.cs     WPF application entry point
│   ├── MainWindow.xaml            Main window layout (XAML)
│   ├── MainWindow.xaml.cs         Main window interaction logic
│   ├── Models/
│   │   ├── PropagationOptions.cs  Immutable run settings (mode, paths)
│   │   └── PropagationResult.cs   Aggregated run statistics
│   ├── Services/
│   │   ├── FilePropagatorService.cs  Core walk-and-propagate engine
│   │   └── LogLevel.cs            Log severity enum
│   ├── Helpers/
│   │   └── WindowsInterop.cs      P/Invoke wrapper for kernel32 CreateHardLink
│   └── Views/
│       ├── AboutWindow.xaml       About dialog layout
│       └── AboutWindow.xaml.cs    About dialog code-behind
├── publish/                       Build output (gitignored)
├── .gitignore
├── CHANGELOG.md
├── CLAUDE.md                      Notes for AI-assisted development
├── CONTRIBUTING.md
├── FileRipple.slnx                Solution file
├── LICENSE                        MIT
└── README.md                      This file
```

---

## Architecture Notes

- **Service layer** (`FilePropagatorService`) is entirely UI-agnostic — no WPF
  references. It runs on a thread-pool thread (`Task.Run`) and communicates back
  to the UI via `Action<>` events that `MainWindow` marshals through
  `Dispatcher.Invoke`.
- **File identity** is determined by a fast length check followed by a
  byte-level streaming comparison (80 KiB chunks). No hashing is used, which
  avoids loading large files into memory twice.
- **Permission inheritance** reads the parent directory's DACL via
  `System.Security.AccessControl` and writes an equivalent rule set onto the
  new file, stripping container-only inheritance flags.
- **Hard links** are created via P/Invoke to `kernel32!CreateHardLinkW` because
  the BCL does not expose this for file targets.
- **Symbolic links** use `File.CreateSymbolicLink` (available since .NET 6).

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

---

## License

[MIT](LICENSE) © 2026 Jose-Jorge HERNANDEZ
