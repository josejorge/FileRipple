# Contributing to FileRipple

Thank you for considering a contribution!  This document explains how to report
bugs, request features, and submit pull requests.

---

## Code of Conduct

Be respectful and constructive.  All participants are expected to follow
basic professional courtesy.

---

## Reporting Bugs

1. Search [existing issues](../../issues) to avoid duplicates.
2. Open a **Bug Report** using the issue template.
3. Include:
   - FileRipple version (shown in Help → About)
   - Windows version
   - Steps to reproduce
   - Expected vs. actual behaviour
   - Any relevant log output (copy from the Activity Log panel)

---

## Requesting Features

1. Check [existing issues](../../issues) for similar requests.
2. Open a **Feature Request** using the issue template.
3. Describe the use case, not just the implementation idea.

---

## Submitting a Pull Request

### Setup

```bash
git clone https://github.com/your-username/FileRipple.git
cd FileRipple
dotnet restore FileRipple/FileRipple.csproj
dotnet build   FileRipple/FileRipple.csproj
```

### Guidelines

- **One concern per PR.**  Keep changes focused.
- **Follow existing style.**  Four-space indentation, XML doc-comments on all
  public members, no trailing whitespace.
- **Test manually** with all three propagation modes (Copy, Hard Link, Symlink)
  before submitting.
- **Update `CHANGELOG.md`** under the `[Unreleased]` heading.
- **Add or update XML doc-comments** for any public API changes.

### PR Checklist

- [ ] Code builds without warnings (`dotnet build -warnaserror`)
- [ ] All three propagation modes tested on Windows
- [ ] `CHANGELOG.md` updated
- [ ] Existing behaviour not regressed

---

## Development Notes

| Area | File |
|---|---|
| Core walk-and-propagate logic | `Services/FilePropagatorService.cs` |
| Windows hard-link P/Invoke | `Helpers/WindowsInterop.cs` |
| UI layout | `MainWindow.xaml` |
| UI interaction | `MainWindow.xaml.cs` |
| Data models | `Models/` |

The service layer is intentionally UI-agnostic (no WPF references).  Keep it
that way so it can be unit-tested or reused in a CLI front-end in the future.

---

## License

By contributing you agree that your changes will be licensed under the
[MIT License](LICENSE).
