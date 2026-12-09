# EmuHub

A Windows emulator launcher written in **C# (.NET 10) + Avalonia**. Point it at the folders that hold your ROMs and it
scans everything, detects each game's console, shows the cover art and opens the right emulator with one click.
It works with keyboard, mouse and game controllers (Xbox Series, Xbox One, 360 and other XInput pads).

> EmuHub does **not** ship emulators, ROMs, BIOS files, firmware or keys. Use your own files, from games and consoles you own.

## Features
- **Automatic library:** scans folders and subfolders and classifies every file by console (content, extension and folder name).
- **One-click emulator install:** missing an emulator? EmuHub downloads and installs it from the official release page,
  with a SHA-256 check when the project publishes one.
- **Living-room friendly UI:** starts in full screen, consoles fill the screen and re-flow when you resize the window,
  game covers everywhere, animated background, no clutter.
- **Automatic covers** from the open `libretro-thumbnails` repositories (only the file name is sent).
- **Controller, keyboard and mouse navigation**, plus a "Surprise me!" button that launches a random game.
- **Emulator auto-detection** in the EmuHub folder or in your ROM folders; the first one found is used for each console.
- **Multilingual:** English (default), Portuguese, Spanish, Japanese and Chinese. The language follows your Windows display
  language and can be changed in the Library window.
- **Installer** (no administrator rights needed) and a portable single-file `.exe`.

## Supported consoles
Atari 2600 - NES - SNES - Nintendo 64 - Game Boy / Color / Advance - Nintendo DS - 3DS - GameCube - Wii - Wii U -
PlayStation 1-4 - PSP - Mega Drive / Genesis - Master System - Saturn - Dreamcast - Xbox - Xbox 360 - PC Engine -
Neo Geo Pocket - WonderSwan - Atari 7800 / Lynx / Jaguar - MSX - Arcade and more (see `EmuHub/Core/Catalog.cs`).

Emulators (all open source): Stella, Mesen, Snes9x, bsnes, Rosalie's Mupen GUI, mGBA, SameBoy, melonDS, Azahar, Dolphin,
Cemu, DuckStation, PCSX2, RPCS3, shadPS4, PPSSPP, Flycast, xemu, Xenia, and RetroArch (libretro cores) for the rest.

## Getting started
1. Download `EmuHub-Setup.exe` from the releases page (or build it, see below) and install it, or just run `EmuHub.exe`.
2. Click **Library > Add folder...** and choose the folder with your ROMs.
3. Pick a console, pick a game and press **PLAY**. If the emulator is not installed yet, EmuHub offers to download and
   install it for you. Emulators live in `%USERPROFILE%\EmuHub\emulators\`; ones you already have inside your ROM folders are found too.

BIOS files, firmware and keys (PS1/PS2, Dreamcast, Xbox, Wii U, PS3, PS4...) are not downloaded: copy them to the
emulator's own folder yourself. Dolphin has no automatic download; get it from dolphin-emu.org.

## Controls
| Action | Keyboard | Controller (XInput) |
|---|---|---|
| Navigate | arrow keys | D-pad / left stick |
| Open / play | Enter | A |
| Back | Esc / Backspace | B |
| Configure console | F2 | Start / Y |
| Page | PgUp / PgDn | LB / RB |
| Search | `/` or Ctrl+F | - |
| Full screen | F11 | - |

Inside a game the emulator is in charge of everything. Save and load states use each emulator's own default hotkeys.

## How games are recognized
For every file the console is detected, in this order:
1. **content:** ISO/BIN/CUE headers (PS1, PS2, PSP, Saturn, Sega CD, Xbox, GameCube, Wii), `.rvz`/`.wia` headers,
   Mega Drive / 32X ROM headers, and files inside `.zip` archives;
2. **extension** (`.sfc`, `.gba`, `.nes`... when only one console uses it);
3. **folder name** (`PS2`, `Super Nintendo`, `roms\gba`, `Sega Saturn`...).

Track files referenced by a `.cue` or `.gdi` are not listed twice, and PS3 / PS4 game folders are recognized as games.
The index is stored in `%USERPROFILE%\EmuHub\library.json`; later scans only re-read new or changed files. Files whose
console could not be identified are listed in the Library window (tip: put them in a folder named after the console).

## Cover art
Covers, screenshots and console icons come from the open `libretro-thumbnails` and `retroarch-assets` repositories on
GitHub and are cached in `%USERPROFILE%\EmuHub\art`. Only the game's **file name** is sent. For names to match, files should
follow the No-Intro naming, e.g. `Super Mario World (USA).sfc`. You can turn this off in the Library window.

## Data folder
`%USERPROFILE%\EmuHub` (or the `EMUHUB_HOME` environment variable): `emulators\`, `roms\`, `art\`, `config.json`, `library.json`.

## Building
Requires the [.NET SDK 10](https://dotnet.microsoft.com/download).
```powershell
dotnet run --project EmuHub                                              # run
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1   # builds dist\EmuHub-Setup.exe and dist\EmuHub.exe
```
Silent install: `EmuHub-Setup.exe --silent [--dir "folder"] [--no-desktop] [--no-startmenu] [--no-run]`.
Headless emulator install (useful for scripts): `EmuHub.exe --install-emulator <id>` (for example `stella`, `mgba`, `duckstation`).
The installer is not code-signed, so Windows SmartScreen may warn on first run.

## Project layout
```
EmuHub/            application source (Core = logic, Views = windows)
scripts/           installer build and a standalone emulator download script
EmuHub.slnx        solution
```

## Adding a language
All UI text lives in `EmuHub/Core/Loc.cs`. Each entry is `{ en, pt, es, ja, zh }`: add a language by appending a code to
`Loc.Languages` and one string per entry. Missing strings fall back to English.

## Contributing
Pull requests are welcome. New consoles and emulators go in `EmuHub/Core/Catalog.cs` (name, executables, command-line
arguments), `EmuHub/Core/SystemInfo.cs` (extensions and folder names) and, for automatic download,
`EmuHub/Core/EmulatorInstaller.cs`.

## Legal
Every emulator is an independent project with its own license. Respect the copyright laws of your country: use only ROMs and
BIOS files from games and consoles you own. This project is not affiliated with Nintendo, Sony, Sega, Microsoft, Atari or any
other company mentioned; their names are used only to identify the systems.

## License
[MIT](LICENSE)
