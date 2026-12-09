namespace EmuHub.Core;

/// <summary>
/// Um emulador. Args aceita os marcadores {rom}, {core} e {fs} (flag de tela cheia).
/// Emuladores com <see cref="Core"/> rodam dentro do RetroArch (libretro).
/// </summary>
public sealed record EmulatorDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string[] ExeNames { get; init; }
    public required string Args { get; init; }
    public required string Url { get; init; }
    public string Fullscreen { get; init; } = "";
    public string? Core { get; init; }

    /// <summary>Todos os núcleos do RetroArch compartilham o mesmo executável.</summary>
    public string PathKey => Core is null ? Id : "retroarch";
}

public sealed record SystemDef
{
    public required string Id { get; init; }
    public required string Maker { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required string[] Extensions { get; init; }
    public required EmulatorDef[] Emulators { get; init; }

    /// <summary>Jogos que são pastas (ex.: PS3, PS4). Lista de arquivos de entrada, relativos à pasta do jogo.</summary>
    public string[]? FolderEntries { get; init; }
}

public static class Catalog
{
    const string RetroArchUrl = "https://www.retroarch.com/?page=platforms";

    static EmulatorDef Ra(string core, string label) => new()
    {
        Id = "ra-" + core,
        Name = "RetroArch · " + label,
        ExeNames = ["retroarch.exe"],
        Args = "{fs} -L \"{core}\" \"{rom}\"",
        Fullscreen = "-f",
        Url = RetroArchUrl,
        Core = core,
    };

    static EmulatorDef Emu(string id, string name, string[] exes, string args, string url, string fs = "") =>
        new() { Id = id, Name = name, ExeNames = exes, Args = args, Url = url, Fullscreen = fs };

    // ---- emuladores standalone (todos open source) ----
    static readonly EmulatorDef Stella = Emu("stella", "Stella", ["Stella.exe", "Stella-*-x64.exe", "Stella*.exe"], "\"{rom}\"", "https://stella-emu.github.io/downloads.html");
    static readonly EmulatorDef Mesen = Emu("mesen", "Mesen", ["Mesen.exe"], "\"{rom}\"", "https://www.mesen.ca/", "--fullscreen");
    static readonly EmulatorDef Snes9x = Emu("snes9x", "Snes9x", ["snes9x-x64.exe", "snes9x.exe"], "\"{rom}\"", "https://www.snes9x.com/downloads.php", "-fullscreen");
    static readonly EmulatorDef Bsnes = Emu("bsnes", "bsnes", ["bsnes.exe"], "\"{rom}\"", "https://github.com/bsnes-emu/bsnes/releases", "--fullscreen");
    static readonly EmulatorDef Rmg = Emu("rmg", "Rosalie's Mupen GUI (Mupen64Plus)", ["RMG.exe"], "{fs} \"{rom}\"", "https://github.com/Rosalie241/RMG/releases", "-f");
    static readonly EmulatorDef Mgba = Emu("mgba", "mGBA", ["mGBA.exe"], "{fs} \"{rom}\"", "https://mgba.io/downloads.html", "-f");
    static readonly EmulatorDef SameBoy = Emu("sameboy", "SameBoy", ["sameboy.exe", "SameBoy.exe"], "\"{rom}\"", "https://sameboy.github.io/");
    static readonly EmulatorDef MelonDs = Emu("melonds", "melonDS", ["melonDS.exe"], "{fs} \"{rom}\"", "https://melonds.kuribo64.net/downloads.php", "-f");
    static readonly EmulatorDef Dolphin = Emu("dolphin", "Dolphin", ["Dolphin.exe"], "-b -e \"{rom}\"", "https://dolphin-emu.org/download/");
    static readonly EmulatorDef Cemu = Emu("cemu", "Cemu", ["Cemu.exe"], "{fs} -g \"{rom}\"", "https://cemu.info/", "-f");
    static readonly EmulatorDef Azahar = Emu("azahar", "Azahar (3DS)", ["azahar.exe", "azahar-qt.exe", "citra-qt.exe"], "\"{rom}\"", "https://azahar-emu.org/");
    static readonly EmulatorDef DuckStation = Emu("duckstation", "DuckStation", ["duckstation-qt-x64-ReleaseLTCG.exe", "duckstation-qt.exe"], "-batch {fs} -- \"{rom}\"", "https://www.duckstation.org/", "-fullscreen");
    static readonly EmulatorDef Pcsx2 = Emu("pcsx2", "PCSX2", ["pcsx2-qt.exe"], "-batch {fs} -- \"{rom}\"", "https://pcsx2.net/downloads/", "-fullscreen");
    static readonly EmulatorDef Pcsx2Classic = Emu("pcsx2-1.6", "PCSX2 1.6 (clássico)", ["pcsx2.exe", "pcsx2-r*.exe"], "--nogui {fs} \"{rom}\"", "https://pcsx2.net/downloads/", "--fullscreen");
    static readonly EmulatorDef Fceux = Emu("fceux", "FCEUX", ["fceux64.exe", "fceux.exe"], "{fs} \"{rom}\"", "https://fceux.com/web/download.html", "--fullscreen 1");
    static readonly EmulatorDef Project64 = Emu("project64", "Project64", ["Project64.exe"], "\"{rom}\"", "https://www.pj64-emu.com/downloads/");
    static readonly EmulatorDef Rpcs3 = Emu("rpcs3", "RPCS3", ["rpcs3.exe"], "--no-gui \"{rom}\"", "https://rpcs3.net/download");
    static readonly EmulatorDef ShadPs4 = Emu("shadps4", "shadPS4 (experimental)", ["shadPS4.exe"], "-g \"{rom}\"", "https://github.com/shadps4-emu/shadPS4/releases");
    static readonly EmulatorDef Ppsspp = Emu("ppsspp", "PPSSPP", ["PPSSPPWindows64.exe", "PPSSPPWindows.exe"], "\"{rom}\" {fs}", "https://www.ppsspp.org/download", "--fullscreen");
    static readonly EmulatorDef Flycast = Emu("flycast", "Flycast", ["flycast.exe"], "\"{rom}\"", "https://flycast.org/");
    static readonly EmulatorDef Xemu = Emu("xemu", "xemu", ["xemu.exe"], "-full-screen -dvd_path \"{rom}\"", "https://xemu.app/");
    static readonly EmulatorDef Xenia = Emu("xenia", "Xenia Canary", ["xenia_canary.exe", "xenia.exe"], "\"{rom}\"", "https://github.com/xenia-canary/xenia-canary-releases/releases");

    static SystemDef S(string id, string maker, string name, string color, string[] exts,
        EmulatorDef[] emus, string[]? folderEntries = null) =>
        new() { Id = id, Maker = maker, Name = name, Color = color, Extensions = exts, Emulators = emus, FolderEntries = folderEntries };

    static readonly string[] CdExt = ["cue", "chd", "iso", "ccd", "m3u", "pbp"];

    public static readonly SystemDef[] Systems =
    [
        // ---------------- Atari ----------------
        S("atari2600", "Atari", "Atari 2600", "#C2410C", ["a26", "bin", "zip"], [Stella, Ra("stella", "Stella")]),
        S("atari7800", "Atari", "Atari 7800", "#B45309", ["a78", "bin", "zip"], [Ra("prosystem", "ProSystem")]),
        S("lynx", "Atari", "Atari Lynx", "#A16207", ["lnx", "zip"], [Ra("handy", "Handy")]),
        S("jaguar", "Atari", "Atari Jaguar", "#9A3412", ["j64", "jag", "rom", "zip"], [Ra("virtualjaguar", "Virtual Jaguar")]),

        // ---------------- Nintendo ----------------
        S("nes", "Nintendo", "Nintendo (NES)", "#DC2626", ["nes", "fds", "unf", "zip"], [Mesen, Fceux, Ra("mesen", "Mesen"), Ra("nestopia", "Nestopia")]),
        S("snes", "Nintendo", "Super Nintendo", "#7C3AED", ["sfc", "smc", "fig", "swc", "zip"], [Snes9x, Bsnes, Ra("snes9x", "Snes9x")]),
        S("n64", "Nintendo", "Nintendo 64", "#16A34A", ["z64", "n64", "v64", "zip"], [Rmg, Project64, Ra("mupen64plus_next", "Mupen64Plus-Next"), Ra("parallel_n64", "ParaLLEl N64")]),
        S("gb", "Nintendo", "Game Boy", "#65A30D", ["gb", "zip"], [Mgba, SameBoy, Ra("gambatte", "Gambatte"), Ra("mgba", "mGBA")]),
        S("gbc", "Nintendo", "Game Boy Color", "#9333EA", ["gbc", "zip"], [Mgba, SameBoy, Ra("gambatte", "Gambatte"), Ra("mgba", "mGBA")]),
        S("gba", "Nintendo", "Game Boy Advance", "#4F46E5", ["gba", "zip"], [Mgba, Ra("mgba", "mGBA"), Ra("vba_next", "VBA Next")]),
        S("nds", "Nintendo", "Nintendo DS", "#0891B2", ["nds", "dsi", "zip"], [MelonDs, Ra("desmume", "DeSmuME")]),
        S("virtualboy", "Nintendo", "Virtual Boy", "#BE123C", ["vb", "vboy", "zip"], [Ra("mednafen_vb", "Mednafen VB")]),
        S("gamecube", "Nintendo", "GameCube", "#6D28D9", ["iso", "gcm", "rvz", "ciso", "gcz", "wia", "tgc"], [Dolphin]),
        S("wii", "Nintendo", "Nintendo Wii", "#0EA5E9", ["iso", "wbfs", "rvz", "wad", "gcz", "ciso", "wia"], [Dolphin]),
        S("wiiu", "Nintendo", "Nintendo Wii U", "#0284C7", ["wua", "wud", "wux", "rpx"], [Cemu]),
        S("3ds", "Nintendo", "Nintendo 3DS", "#DB2777", ["3ds", "cia", "cci", "cxi", "3dsx"], [Azahar]),

        // ---------------- Sony ----------------
        S("ps1", "Sony", "PlayStation", "#64748B", CdExt, [DuckStation, Ra("pcsx_rearmed", "PCSX ReARMed"), Ra("mednafen_psx_hw", "Beetle PSX HW")]),
        S("ps2", "Sony", "PlayStation 2", "#2563EB", ["iso", "chd", "cso", "gz", "cue", "bin"], [Pcsx2, Pcsx2Classic]),
        S("ps3", "Sony", "PlayStation 3", "#1D4ED8", ["iso"], [Rpcs3],
            folderEntries: ["PS3_GAME/USRDIR/EBOOT.BIN", "USRDIR/EBOOT.BIN", "EBOOT.BIN"]),
        S("ps4", "Sony", "PlayStation 4", "#1E3A8A", [], [ShadPs4],
            folderEntries: ["eboot.bin", "EBOOT.BIN"]),
        S("psp", "Sony", "PlayStation Portable", "#0F766E", ["iso", "cso", "pbp", "chd"], [Ppsspp, Ra("ppsspp", "PPSSPP")]),

        // ---------------- Sega ----------------
        S("mastersystem", "Sega", "Master System", "#E11D48", ["sms", "zip"], [Ra("genesis_plus_gx", "Genesis Plus GX"), Ra("picodrive", "PicoDrive")]),
        S("gamegear", "Sega", "Game Gear", "#BE185D", ["gg", "zip"], [Ra("genesis_plus_gx", "Genesis Plus GX")]),
        S("megadrive", "Sega", "Mega Drive / Genesis", "#1E40AF", ["md", "gen", "smd", "bin", "zip"], [Ra("genesis_plus_gx", "Genesis Plus GX"), Ra("picodrive", "PicoDrive")]),
        S("segacd", "Sega", "Sega CD / Mega CD", "#1D4ED8", ["cue", "chd", "iso", "m3u"], [Ra("genesis_plus_gx", "Genesis Plus GX"), Ra("picodrive", "PicoDrive")]),
        S("32x", "Sega", "Sega 32X", "#1E3A8A", ["32x", "zip"], [Ra("picodrive", "PicoDrive")]),
        S("saturn", "Sega", "Sega Saturn", "#334155", ["cue", "chd", "iso", "ccd", "m3u"], [Ra("mednafen_saturn", "Beetle Saturn"), Ra("yabasanshiro", "YabaSanshiro"), Ra("kronos", "Kronos")]),
        S("dreamcast", "Sega", "Dreamcast", "#EA580C", ["gdi", "cdi", "chd", "cue", "m3u"], [Flycast, Ra("flycast", "Flycast")]),

        // ---------------- Microsoft ----------------
        S("xbox", "Microsoft", "Xbox", "#15803D", ["iso"], [Xemu]),
        S("xbox360", "Microsoft", "Xbox 360", "#166534", ["iso", "xex", "zar"], [Xenia]),

        // ---------------- Outros ----------------
        S("pce", "NEC", "PC Engine / TurboGrafx-16", "#D97706", ["pce", "sgx", "cue", "chd", "zip"], [Ra("mednafen_pce_fast", "Beetle PCE Fast"), Ra("mednafen_pce", "Beetle PCE")]),
        S("neogeo", "SNK", "Neo Geo", "#CA8A04", ["zip", "7z", "neo"], [Ra("fbneo", "FinalBurn Neo")]),
        S("ngp", "SNK", "Neo Geo Pocket", "#A16207", ["ngp", "ngc", "zip"], [Ra("mednafen_ngp", "Beetle NeoPop")]),
        S("arcade", "Arcade", "Arcade (FBNeo)", "#EF4444", ["zip", "7z"], [Ra("fbneo", "FinalBurn Neo"), Ra("mame", "MAME")]),
        S("wonderswan", "Bandai", "WonderSwan", "#0D9488", ["ws", "wsc", "zip"], [Ra("mednafen_wswan", "Beetle Cygne")]),
        S("colecovision", "Coleco", "ColecoVision", "#4D7C0F", ["col", "rom", "zip"], [Ra("bluemsx", "blueMSX")]),
        S("msx", "Microsoft", "MSX", "#0369A1", ["rom", "mx1", "mx2", "dsk", "cas", "zip"], [Ra("bluemsx", "blueMSX")]),
        S("3do", "Panasonic", "3DO", "#9F1239", ["iso", "cue", "chd"], [Ra("opera", "Opera")]),
    ];

    public static SystemDef? ById(string id) => Systems.FirstOrDefault(s => s.Id == id);
}
