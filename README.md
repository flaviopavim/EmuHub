<div align="center">

<img src="EmuHub/Assets/icon.png" width="96" alt="EmuHub logo" />

# EmuHub

**One beautiful launcher for every emulator.**<br/>
Point it at your ROMs, pick a console, pick a game, press play.

[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4.svg)](https://dotnet.microsoft.com/)
[![Avalonia 11](https://img.shields.io/badge/UI-Avalonia%2011-8B44AC.svg)](https://avaloniaui.net/)
[![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D6.svg)](#requirements)
[![Languages](https://img.shields.io/badge/languages-EN%20%C2%B7%20PT%20%C2%B7%20ES%20%C2%B7%20JA%20%C2%B7%20ZH-orange.svg)](#-translations)
[![PRs welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](CONTRIBUTING.md)

<img src="docs/screenshots/consoles.jpg" alt="EmuHub console screen: every console fills the screen with a mosaic of its game covers" width="860" />

</div>

---

## Why EmuHub?

Emulation is wonderful, but every console needs a different emulator, with different command lines, different folders and
a different UI. EmuHub hides all of that behind a single, couch-friendly screen:

> *"I have 6,000 ROMs in a messy folder. I want to pick **Super Nintendo**, pick **Super Metroid** and play."*

That is the whole product.

## Features

| | |
|---|---|
| **Automatic library** | Scans folders and subfolders and works out each game's console from its content, extension and folder name. No renaming, no manual sorting. |
| **One-click emulator install** | Missing an emulator? EmuHub downloads it from the official release page and installs it for you (SHA-256 verified when the project publishes a checksum). |
| **Cover art everywhere** | Box art, screenshots and console icons are fetched automatically from the open `libretro-thumbnails` project. |
| **Made for the couch** | Starts in full screen, consoles fill the screen and re-flow when you resize, animated background, big targets. |
| **Any input** | Full navigation with Xbox / XInput controllers, keyboard and mouse. Plus a **Surprise me!** button for a random game. |
| **Finds your emulators** | Detects emulators you already have, in the EmuHub folder or inside your ROM folders, and uses the first one found for each console. |
| **Speaks your language** | English, Portuguese, Spanish, Japanese and Chinese, picked from your Windows language. |
| **Zero install friction** | A real installer (no admin rights needed) or a single portable `.exe`. No .NET runtime required. |

<div align="center">
<img src="docs/screenshots/games.jpg" alt="EmuHub game screen: a full-width grid of cover art with a compact banner for the selected game" width="860" />
<br/><sub>Pick a game from a full-width cover grid. The banner follows your selection.</sub>
</div>

## Supported consoles and emulators

EmuHub knows **37 systems**. Each one is mapped to one or more open source emulators and the first installed one is used.

| Family | Systems | Emulators |
|---|---|---|
| **Nintendo** | NES, SNES, Nintendo 64, Game Boy / Color / Advance, DS, 3DS, GameCube, Wii, Wii U | Mesen, Snes9x, bsnes, Rosalie's Mupen GUI, mGBA, SameBoy, melonDS, Azahar, Dolphin, Cemu |
| **Sony** | PlayStation 1, 2, 3, 4, PSP | DuckStation, PCSX2, RPCS3, shadPS4, PPSSPP |
| **Sega** | Master System, Mega Drive / Genesis, Sega CD, 32X, Saturn, Dreamcast | RetroArch cores, Flycast |
| **Microsoft** | Xbox, Xbox 360 | xemu, Xenia |
| **Atari and others** | Atari 2600 / 7800 / Lynx / Jaguar, PC Engine, Neo Geo Pocket, WonderSwan, MSX, Arcade... | Stella, RetroArch cores |

The full list lives in [`EmuHub/Core/Catalog.cs`](EmuHub/Core/Catalog.cs).

> [!IMPORTANT]
> EmuHub does **not** ship emulators, ROMs, BIOS files, firmware or keys. Use your own files, from games and consoles you own.

## Quick start

### Requirements
- Windows 10 or 11 (64-bit)
- Nothing else. The release build is self-contained.

### Install
1. Grab **`EmuHub-Setup.exe`** from the [Releases](../../releases) page (or [build it yourself](#building-from-source)) and run it.
   Prefer no installer? Run the portable **`EmuHub.exe`** instead.
2. Open EmuHub and click **Library > Add folder...** to choose the folder that holds your ROMs.
3. Pick a console, pick a game and press **PLAY**.
   If the emulator is not installed yet, EmuHub offers to download and install it.

Some emulators also need files that cannot be redistributed (PS1/PS2 BIOS, Dreamcast BIOS, Xbox BIOS, Wii U keys, PS3/PS4 firmware).
Copy those into the emulator's own folder, under `%USERPROFILE%\EmuHub\emulators\`.

### Controls

| Action | Keyboard | Controller (XInput) |
|---|---|---|
| Navigate | arrow keys | D-pad / left stick |
| Open / play | `Enter` | `A` |
| Back | `Esc` / `Backspace` | `B` |
| Configure console | `F2` | `Start` / `Y` |
| Page up / down | `PgUp` / `PgDn` | `LB` / `RB` |
| Search | `/` or `Ctrl+F` | - |
| Full screen | `F11` | - |

Hold `Start` + `Select` for one second to close the emulator and return to EmuHub.

Once a game is running the emulator is in charge. Save and load states use each emulator's own default hotkeys.

## How it works

```mermaid
flowchart LR
    A[ROM folders] --> B[LibraryScanner]
    B -->|content sniffing, extension, folder name| C[(library.json)]
    C --> D[MainWindow]
    E[libretro-thumbnails] -->|cover art, cached| D
    D -->|Play| F[EmulatorLauncher]
    F -->|emulator found?| G{FindExe}
    G -->|yes| H[Start emulator with the ROM]
    G -->|no| I[EmulatorInstaller]
    I -->|official release, SHA-256| H
```

**Console detection** runs in three passes, most reliable first:
1. **Content**: ISO / BIN / CUE headers (PS1, PS2, PSP, Saturn, Sega CD, Xbox, GameCube, Wii), `.rvz` / `.wia` headers,
   Mega Drive / 32X ROM headers, and files inside `.zip` archives.
2. **Extension**: `.sfc`, `.gba`, `.nes`... when only one console uses it.
3. **Folder name**: `PS2`, `Super Nintendo`, `roms\gba`, `Sega Saturn`...

Track files referenced by a `.cue` or `.gdi` are not listed twice, and PS3 / PS4 game folders are recognized as games.
The index is stored in `%USERPROFILE%\EmuHub\library.json`; later scans only re-read new or changed files.

**Cover art** comes from the open `libretro-thumbnails` and `retroarch-assets` repositories on GitHub and is cached in
`%USERPROFILE%\EmuHub\art`. Only the game's **file name** is sent. For names to match, files should follow No-Intro naming,
for example `Super Mario World (USA).sfc`. It can be turned off in the Library window.

## Project layout

```
EmuHub/
  Core/                  logic, no UI
    Catalog.cs           consoles and emulators (start here to add one)
    SystemInfo.cs        extensions, folder aliases and art names per console
    LibraryScanner.cs    finds ROMs and detects their console
    LibraryService.cs    library index and scan orchestration
    ArtService.cs        cover art download and cache
    EmulatorLauncher.cs  finds and starts the emulator
    EmulatorInstaller.cs downloads and installs emulators
    Gamepad.cs           XInput navigation
    Installer.cs         the built-in setup program
    Loc.cs               all UI text, in every language
  Views/                 Avalonia windows (MainWindow, Library, Settings, Setup...)
scripts/
  build-installer.ps1    builds dist\EmuHub-Setup.exe and dist\EmuHub.exe
  download-emulators.ps1 standalone script that downloads the emulators
```

The app is plain C# with Avalonia code-behind. No MVVM framework, no database, no hidden magic: a few small classes you can read in an evening.

## Building from source

Requires the [.NET SDK 10](https://dotnet.microsoft.com/download).

```powershell
# run in debug
dotnet run --project EmuHub

# build the installer (dist\EmuHub-Setup.exe) and the portable exe (dist\EmuHub.exe)
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
```

Handy command lines:

```powershell
# silent install
EmuHub-Setup.exe --silent [--dir "folder"] [--no-desktop] [--no-startmenu] [--no-run]

# install an emulator without opening the UI (ids: stella, mgba, duckstation, pcsx2, ...)
EmuHub.exe --install-emulator mgba
```

The installer is not code-signed, so Windows SmartScreen may warn on first run.
User data lives in `%USERPROFILE%\EmuHub` (override with the `EMUHUB_HOME` environment variable).

## 🌍 Translations

All UI text lives in one file, [`EmuHub/Core/Loc.cs`](EmuHub/Core/Loc.cs). Each entry is `{ en, pt, es, ja, zh }`.
To add a language, append its code to `Loc.Languages` and add one string per entry. Anything missing falls back to English.

| Language | Status |
|---|---|
| English | native |
| Português | complete |
| Español | complete |
| 日本語 | complete |
| 中文 | complete |

Native speakers: proofreading and new languages are very welcome.

## 🤝 Contributing

**Help wanted!** EmuHub is young and there is plenty to do. Good places to jump in:

- [ ] **New consoles and emulators** (add an entry to `Catalog.cs`, a few lines each)
- [ ] **Automatic download** for more emulators (`EmulatorInstaller.cs`)
- [ ] **Per-emulator setup**: controller bindings, hotkeys and first-run wizards so games start with zero fiddling
- [ ] **Save-state slots** shown in the UI (cross-emulator mapping)
- [ ] **Playtime and favourites**, recently played row
- [ ] **Better console detection** for odd dumps and multi-disc games
- [ ] **Linux / macOS support** (Avalonia makes the UI portable; the launcher and installer are the Windows-only parts)
- [ ] **Translations and proofreading**
- [ ] **Screenshots, themes, icons and design ideas**

See [CONTRIBUTING.md](CONTRIBUTING.md) for the setup, code style and how to send a pull request.
Not sure where to start? Open an issue and say hi.

## Legal

Every emulator is an independent project with its own license. Respect the copyright laws of your country: use only ROMs and
BIOS files from games and consoles you own. EmuHub is not affiliated with Nintendo, Sony, Sega, Microsoft, Atari or any other company
mentioned. Their names are used only to identify the systems. Cover art is fetched from the community-maintained
`libretro-thumbnails` repositories and belongs to its respective owners.

## License

[MIT](LICENSE) - free to use, modify and share.

<div align="center"><sub>Made with care. If EmuHub saves you time, a star helps other people find it.</sub></div>
