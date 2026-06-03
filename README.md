# 🌊 FileRipple

> **Propagate any file across your entire folder tree — instantly.**

FileRipple is a Windows desktop application that copies (or links) a single file
into a root folder and every sub-folder inside it, automatically handling
duplicates and permission inheritance.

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

---

## Requirements

- **OS:** Windows 10 / 11 (x64)
- **Runtime:** .NET 8 (included in the self-contained EXE — no install needed)
- **Symbolic links:** require Administrator privileges or
  [Windows Developer Mode](https://learn.microsoft.com/en-us/windows/apps/get-started/enable-your-device-for-development)

---

## Download & Run

1. Download `FileRipple.exe` from the [Releases](../../releases) page.
2. Double-click to run — no installer required.

---

## Build from Source

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later

### Steps

```bash
git clone https://github.com/your-username/FileRipple.git
cd FileRipple

# Run in development mode
dotnet run --project FileRipple/FileRipple.csproj

# Build a self-contained single-file EXE (Windows x64)
dotnet publish FileRipple/FileRipple.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish
```

The compiled executable will be at `publish\FileRipple.exe`.

---

## Usage

1. Click **Browse…** next to *Target Folder* and pick the root directory.
2. Click **Browse…** next to *File to Propagate* and pick any file.
3. Choose a **Propagation Mode**:
   - **Full Copy** — safe default, independent files, works anywhere.
   - **Hard Link** — space-efficient, source and links share data, same drive only.
   - **Symbolic Link** — cross-drive pointer, requires elevated privileges.
4. Click **▶ Start Propagation**.
5. Watch the colour-coded activity log and progress bar.
6. Click **⏹ Stop** at any time to cancel.

---

## Project Structure

```
FileRipple/
├── FileRipple.csproj          WPF project file (.NET 8)
├── App.xaml / App.xaml.cs     Application entry point
├── MainWindow.xaml / .cs      Main UI and interaction logic
├── Models/
│   ├── PropagationOptions.cs  User-selected settings (immutable record)
│   └── PropagationResult.cs   Run statistics returned after completion
├── Services/
│   ├── FilePropagatorService.cs  Core walk-and-propagate engine
│   └── LogLevel.cs            Severity enum for log entries
├── Helpers/
│   └── WindowsInterop.cs      P/Invoke wrapper for CreateHardLink
└── Views/
    ├── AboutWindow.xaml / .cs About dialog
```

---

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

---

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

---

## License

[MIT](LICENSE) © 2026 Jose-Jorge HERNANDEZ
