# Contributing to EmuHub

Thanks for helping! EmuHub is a small C# / Avalonia app and is meant to stay easy to read. This page gets you from zero to a pull request.

## Setup

1. Install the [.NET SDK 10](https://dotnet.microsoft.com/download) (Windows 10/11).
2. Fork and clone the repository.
3. Run the app:
   ```powershell
   dotnet run --project EmuHub
   ```
4. Use `EMUHUB_HOME` to keep test data away from your real library:
   ```powershell
   $env:EMUHUB_HOME = "C:\temp\emuhub-test"
   dotnet run --project EmuHub
   ```

## Where things live

| I want to... | Edit |
|---|---|
| add a console or an emulator | `EmuHub/Core/Catalog.cs` (+ `SystemInfo.cs` for extensions, folder names, cover-art name) |
| let EmuHub download an emulator | `EmuHub/Core/EmulatorInstaller.cs` (the `Sources` table) |
| improve console detection | `EmuHub/Core/LibraryScanner.cs` |
| change the UI | `EmuHub/Views/` (`MainWindow.axaml` and `.axaml.cs` for the main screen) |
| translate or fix text | `EmuHub/Core/Loc.cs` |

### Adding an emulator in three steps
1. Define it in `Catalog.cs` with `Emu(id, name, exeNames, args, url, fullscreenFlag)`. `args` accepts `{rom}`, `{core}` and `{fs}`.
2. Add it to the `Emulators` list of every console it supports (the first installed one wins).
3. Optional: add a GitHub release source in `EmulatorInstaller.Sources` so it can be installed with one click.

## Code style

- C# with nullable enabled, 4-space indent, file-scoped namespaces.
- **Code, comments and UI keys are in English.** User-visible text goes through `Loc.T("key")`, never hard-coded.
- Keep classes small and comments useful: explain *why*, not *what*.
- No new dependencies unless they clearly pay for themselves.

## Before you open a pull request

- `dotnet build EmuHub.slnx -c Release` passes with no errors.
- You ran the app and tried the change. A screenshot or short GIF in the PR description is great.
- One topic per pull request, with a clear title.
- Never add ROMs, BIOS files, firmware, keys or copyrighted assets to the repository.

## Reporting bugs

Open an issue with your Windows version, what you expected, what happened, and the console / emulator involved.
Please do not attach copyrighted files.

By contributing you agree that your work is released under the [MIT license](LICENSE).
