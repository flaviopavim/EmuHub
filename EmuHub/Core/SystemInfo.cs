namespace EmuHub.Core;

/// <summary>Metadados extras por console: nome no libretro-thumbnails e apelidos de pasta.</summary>
public static class SystemInfo
{
    /// <summary>Nome do console no repositório libretro-thumbnails (null = sem capas).</summary>
    static readonly Dictionary<string, string?> Art = new()
    {
        ["atari2600"] = "Atari - 2600",
        ["atari7800"] = "Atari - 7800",
        ["lynx"] = "Atari - Lynx",
        ["jaguar"] = "Atari - Jaguar",
        ["nes"] = "Nintendo - Nintendo Entertainment System",
        ["snes"] = "Nintendo - Super Nintendo Entertainment System",
        ["n64"] = "Nintendo - Nintendo 64",
        ["gb"] = "Nintendo - Game Boy",
        ["gbc"] = "Nintendo - Game Boy Color",
        ["gba"] = "Nintendo - Game Boy Advance",
        ["nds"] = "Nintendo - Nintendo DS",
        ["virtualboy"] = "Nintendo - Virtual Boy",
        ["gamecube"] = "Nintendo - GameCube",
        ["wii"] = "Nintendo - Wii",
        ["wiiu"] = "Nintendo - Wii U",
        ["3ds"] = "Nintendo - Nintendo 3DS",
        ["ps1"] = "Sony - PlayStation",
        ["ps2"] = "Sony - PlayStation 2",
        ["ps3"] = "Sony - PlayStation 3",
        ["ps4"] = null,
        ["psp"] = "Sony - PlayStation Portable",
        ["mastersystem"] = "Sega - Master System - Mark III",
        ["gamegear"] = "Sega - Game Gear",
        ["megadrive"] = "Sega - Mega Drive - Genesis",
        ["segacd"] = "Sega - Mega-CD - Sega CD",
        ["32x"] = "Sega - 32X",
        ["saturn"] = "Sega - Saturn",
        ["dreamcast"] = "Sega - Dreamcast",
        ["xbox"] = "Microsoft - Xbox",
        ["xbox360"] = "Microsoft - Xbox 360",
        ["pce"] = "NEC - PC Engine - TurboGrafx 16",
        ["neogeo"] = "SNK - Neo Geo",
        ["ngp"] = "SNK - Neo Geo Pocket",
        ["arcade"] = "FBNeo - Arcade Games",
        ["wonderswan"] = "Bandai - WonderSwan",
        ["colecovision"] = "Coleco - ColecoVision",
        ["msx"] = "Microsoft - MSX",
        ["3do"] = "The 3DO Company - 3DO",
    };

    public static string? ArtName(string systemId) => Art.GetValueOrDefault(systemId);

    /// <summary>Nome do ícone monocromático no retroarch-assets (pode não existir).</summary>
    public static string? IconName(string systemId) => systemId switch
    {
        "ps4" => "Sony - PlayStation 4",
        "arcade" => "FBNeo - Arcade Games",
        _ => ArtName(systemId),
    };

    /// <summary>Apelidos (normalizados: minúsculo, só letras e números) de nomes de pasta.</summary>
    public static readonly Dictionary<string, string[]> Aliases = new()
    {
        ["atari2600"] = ["atari2600", "2600", "a2600", "atari26"],
        ["atari7800"] = ["atari7800", "7800"],
        ["lynx"] = ["lynx", "atarilynx"],
        ["jaguar"] = ["jaguar", "atarijaguar"],
        ["nes"] = ["nes", "famicom", "nintendoentertainmentsystem", "nintendo8bit", "fc"],
        ["snes"] = ["snes", "supernes", "supernintendo", "superfamicom", "sfc", "supernintendoentertainmentsystem"],
        ["n64"] = ["n64", "nintendo64"],
        ["gb"] = ["gb", "gameboy", "nintendogameboy"],
        ["gbc"] = ["gbc", "gameboycolor", "nintendogameboycolor"],
        ["gba"] = ["gba", "gameboyadvance", "nintendogameboyadvance"],
        ["nds"] = ["nds", "ds", "nintendods"],
        ["virtualboy"] = ["virtualboy", "vb"],
        ["gamecube"] = ["gamecube", "gc", "ngc", "nintendogamecube"],
        ["wii"] = ["wii", "nintendowii"],
        ["wiiu"] = ["wiiu", "nintendowiiu"],
        ["3ds"] = ["3ds", "n3ds", "nintendo3ds"],
        ["ps1"] = ["ps1", "psx", "psone", "ps", "playstation", "playstation1", "sonyplaystation"],
        ["ps2"] = ["ps2", "playstation2", "sonyplaystation2"],
        ["ps3"] = ["ps3", "playstation3", "sonyplaystation3"],
        ["ps4"] = ["ps4", "playstation4", "sonyplaystation4"],
        ["psp"] = ["psp", "playstationportable", "sonyplaystationportable"],
        ["mastersystem"] = ["mastersystem", "sms", "segamastersystem"],
        ["gamegear"] = ["gamegear", "gg", "segagamegear"],
        ["megadrive"] = ["megadrive", "genesis", "md", "segagenesis", "segamegadrive", "segamegadrivegenesis"],
        ["segacd"] = ["segacd", "megacd", "segamegacd"],
        ["32x"] = ["32x", "sega32x"],
        ["saturn"] = ["saturn", "segasaturn"],
        ["dreamcast"] = ["dreamcast", "dc", "segadreamcast"],
        ["xbox"] = ["xbox", "originalxbox", "microsoftxbox"],
        ["xbox360"] = ["xbox360", "x360", "microsoftxbox360"],
        ["pce"] = ["pcengine", "turbografx", "turbografx16", "pce", "tg16", "pcenginecd", "turbografxcd"],
        ["neogeo"] = ["neogeo", "neo", "snkneogeo"],
        ["ngp"] = ["neogeopocket", "ngp", "ngpc", "neogeopocketcolor"],
        ["arcade"] = ["arcade", "mame", "fbneo", "fba", "fbalpha"],
        ["wonderswan"] = ["wonderswan", "ws", "wsc", "wonderswancolor"],
        ["colecovision"] = ["colecovision", "coleco"],
        ["msx"] = ["msx", "msx2"],
        ["3do"] = ["3do"],
    };
}
