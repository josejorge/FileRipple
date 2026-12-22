# Changelog

All notable changes to FileRipple are documented here.
This project follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/)
and [Semantic Versioning](https://semver.org/).

---

## [Unreleased]

### Changed
- Internal development notes are no longer part of the public repository.

> Changes staged for the next release.

---

## [1.0.1] — 2026-06-02

### Fixed

- **Startup crash on launch**: `PropMode_Changed` was invoked by the XAML
  parser while setting `IsChecked="True"` on the default radio button, before
  all named Border elements (`BorderHard`, `BorderSoft`) had been created.
  Guard changed to check `BorderSoft` — the last named element in the options
  block — ensuring the handler exits early during partial tree construction.

- **Content clipping on small screens and high-DPI displays**: The eight-row
  outer `Grid` stacked six `Auto`-height rows above a `*`-height log row;
  on smaller windows the `Auto` rows consumed all available space, cutting
  off the log and status bar.  Replaced with a four-row layout: Menu (`Auto`),
  Header (`Auto`), `ScrollViewer` (`*`), StatusBar (`Auto`).  All cards and
  the log now live inside the `ScrollViewer`; the scrollbar appears only when
  the window is genuinely too short, and the status bar is always pinned.
  The About dialog gained `SizeToContent="Height"` so it auto-sizes to its
  content regardless of display scaling.

---

## [1.0.0] — 2026-06-02

### Added

- **Full Copy** mode: independent binary copy of the source file in every folder.
- **Hard Link** mode: NTFS hard link via `CreateHardLink` (same drive only).
- **Symbolic Link** mode: `File.CreateSymbolicLink` pointer to the original file
  (requires Admin rights or Windows Developer Mode).
- Recursive folder enumeration with breadth-first ordering (root → children).
- Smart duplicate detection:
  - Identical file (byte-level comparison) → **skip** silently.
  - Same name, different content → **overwrite** automatically.
- Permission inheritance: newly created files receive the ACL of their
  parent folder.
- Real-time colour-coded activity log (Consolas font, VS Code dark theme).
- Progress bar and per-folder counter updated live during the run.
- Cancellable runs via ⏹ Stop button (cooperative cancellation token).
- About dialog crediting the author with version and license details.
- File → Exit and Help → About menu items.
- Self-contained single-file EXE publish profile (`win-x64`, .NET 8).
- Full XML documentation comments on all public types and members.
- `README.md`, `CONTRIBUTING.md`, `LICENSE` (MIT), `CHANGELOG.md`.
- GitHub issue templates for bug reports and feature requests.

---

[Unreleased]: https://github.com/josejorge/FileRipple/compare/v1.0.1...HEAD
[1.0.1]:      https://github.com/josejorge/FileRipple/compare/v1.0.0...v1.0.1
[1.0.0]:      https://github.com/josejorge/FileRipple/releases/tag/v1.0.0
