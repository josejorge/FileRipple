# Changelog

All notable changes to FileRipple are documented here.
This project follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/)
and [Semantic Versioning](https://semver.org/).

---

## [Unreleased]

> Changes staged for the next release.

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

[Unreleased]: https://github.com/your-username/FileRipple/compare/v1.0.0...HEAD
[1.0.0]:      https://github.com/your-username/FileRipple/releases/tag/v1.0.0
