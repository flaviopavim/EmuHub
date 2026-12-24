using System.Diagnostics;
using System.Text;

namespace EmuHub.Core;

/// <summary>
/// Leaves the emulators ready to play: copies BIOS files to where each one reads them and writes a
/// first configuration (no setup wizard, controller mapped). Only touches emulators inside the EmuHub
/// emulators folder, and never overwrites a configuration or file that already exists.
/// </summary>
public static class EmulatorSetup
{
    /// <summary>Consoles that do not work without a BIOS / firmware file.</summary>
    static readonly string[] NeedsBios = ["ps1", "ps2", "ps3", "segacd", "xbox"];

    /// <summary>Consoles that have games in the library but no BIOS anywhere.</summary>
    public static List<SystemDef> MissingBios(IEnumerable<Game> games, IReadOnlyList<BiosFile> bios)
    {
        var have = bios.Select(b => b.SystemId).ToHashSet();
        var used = games.Select(g => g.SystemId).ToHashSet();
        return Catalog.Systems.Where(s => NeedsBios.Contains(s.Id) && used.Contains(s.Id) && !have.Contains(s.Id)).ToList();
    }

    /// <summary>What has to be installed so every console with games can play (one emulator per console).</summary>
    public static List<EmulatorDef> Plan(AppConfig cfg, IEnumerable<Game> games)
    {
        EmulatorLauncher.ClearCache();
        var used = games.Select(g => g.SystemId).ToHashSet();
        return Catalog.Systems
            .Where(s => used.Contains(s.Id) && !s.Emulators.Any(e => EmulatorLauncher.IsReady(cfg, e)))
            .Select(s => s.Emulators.FirstOrDefault(EmulatorInstaller.CanInstall))
            .OfType<EmulatorDef>()
            .DistinctBy(e => e.Id)
            .ToList();
    }

    /// <summary>Copies BIOS files and writes first-run configuration for every installed emulator.</summary>
    public static void Configure(AppConfig cfg, IReadOnlyList<BiosFile> bios)
    {
        EmulatorLauncher.ClearCache();
        foreach (var emu in Catalog.Systems.SelectMany(s => s.Emulators).DistinctBy(e => e.PathKey))
        {
            var exe = EmulatorLauncher.FindExe(cfg, emu);
            if (exe == null || !IsInside(exe, cfg.EmulatorsRootDir)) continue;
            var dir = Path.GetDirectoryName(exe)!;
            try
            {
                switch (emu.PathKey)
                {
                    case "duckstation": DuckStation(dir, bios); break;
                    case "pcsx2": Pcsx2(dir, bios); break;
                    case "retroarch": RetroArch(dir, bios); break;
                    case "dolphin": Dolphin(dir); break;
                    case "flycast": Copy(bios, "dreamcast", Path.Combine(dir, "data")); break;
                    case "rpcs3": Ps3Firmware(exe, bios); break;
                }
            }
            catch { /* one emulator failing must not stop the others */ }
        }
    }

    static bool IsInside(string path, string root) =>
        Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    static void Copy(IReadOnlyList<BiosFile> bios, string system, string dest)
    {
        foreach (var b in bios.Where(b => b.SystemId == system))
        {
            var target = Path.Combine(dest, b.CanonicalName);
            if (File.Exists(target)) continue;
            Directory.CreateDirectory(dest);
            File.Copy(b.Path, target);
        }
    }

    static void WriteIfMissing(string path, string content)
    {
        if (File.Exists(path)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content.ReplaceLineEndings("\r\n"), new UTF8Encoding(false));
    }

    /// <summary>
    /// Data folder of an emulator. If the user already has settings elsewhere, those are respected;
    /// otherwise the emulator is made portable (everything next to its .exe).
    /// </summary>
    static string DataDir(string exeDir, string settingsFile, params string[] userDirs)
    {
        if (File.Exists(Path.Combine(exeDir, "portable.txt")) || File.Exists(Path.Combine(exeDir, "portable.ini"))) return exeDir;
        var existing = userDirs.FirstOrDefault(d => File.Exists(Path.Combine(d, settingsFile)));
        if (existing != null) return existing;
        File.WriteAllText(Path.Combine(exeDir, "portable.txt"), "");
        return exeDir;
    }

    static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static string AppData => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    // Controller 1 = first XInput / SDL pad, with a keyboard fallback. Names differ between emulators.
    static string Pad(string south, string east, string west, string north)
    {
        (string Key, string Pad, string Keyboard)[] map =
        [
            ("Up", "DPadUp", "Up"), ("Down", "DPadDown", "Down"), ("Left", "DPadLeft", "Left"), ("Right", "DPadRight", "Right"),
            ("Cross", south, "K"), ("Circle", east, "L"), ("Square", west, "J"), ("Triangle", north, "I"),
            ("Start", "Start", "Return"), ("Select", "Back", "Backspace"),
            ("L1", "LeftShoulder", "Q"), ("R1", "RightShoulder", "E"), ("L2", "+LeftTrigger", "1"), ("R2", "+RightTrigger", "3"),
            ("L3", "LeftStick", "2"), ("R3", "RightStick", "4"),
            ("LUp", "-LeftY", "W"), ("LDown", "+LeftY", "S"), ("LLeft", "-LeftX", "A"), ("LRight", "+LeftX", "D"),
            ("RUp", "-RightY", "T"), ("RDown", "+RightY", "G"), ("RLeft", "-RightX", "F"), ("RRight", "+RightX", "H"),
        ];
        return string.Join("\n", map.Select(m => $"{m.Key} = SDL-0/{m.Pad}\n{m.Key} = Keyboard/{m.Keyboard}"));
    }

    static void DuckStation(string dir, IReadOnlyList<BiosFile> bios)
    {
        var data = DataDir(dir, "settings.ini", Path.Combine(LocalAppData, "DuckStation"), Path.Combine(Documents, "DuckStation"));
        var biosDir = Path.Combine(data, "bios");
        // a BIOS folder that already has files was set up by the user
        if (!Directory.Exists(biosDir) || !Directory.EnumerateFiles(biosDir).Any()) Copy(bios, "ps1", biosDir);

        WriteIfMissing(Path.Combine(data, "settings.ini"),
            "[Main]\nSettingsVersion = 3\nSetupWizardIncomplete = false\nConfirmPowerOff = false\n\n" +
            "[AutoUpdater]\nCheckAtStartup = false\n\n" +
            "[Pad1]\nType = AnalogController\n" + Pad("A", "B", "X", "Y") + "\n");
    }

    static void Pcsx2(string dir, IReadOnlyList<BiosFile> bios)
    {
        var data = DataDir(dir, Path.Combine("inis", "PCSX2.ini"), Path.Combine(Documents, "PCSX2"));
        var ini = Path.Combine(data, "inis", "PCSX2.ini");
        if (File.Exists(ini)) return; // already configured by the user

        var biosDir = Path.Combine(data, "bios");
        Copy(bios, "ps2", biosDir);
        // American BIOS first: most libraries are multi-region and it boots in English
        var first = bios.Where(b => b.SystemId == "ps2")
            .OrderByDescending(b => b.CanonicalName.Contains("39001") || b.CanonicalName.Contains("usa", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();

        // without a BIOS the wizard stays on, so PCSX2 itself explains what is missing
        if (first == null) return;
        WriteIfMissing(ini,
            "[UI]\nSettingsVersion = 1\nSetupWizardIncomplete = false\nConfirmShutdown = false\n\n" +
            "[AutoUpdater]\nCheckAtStartup = false\n\n" +
            "[Folders]\nBios = bios\n\n" +
            $"[Filenames]\nBIOS = {first.CanonicalName}\n\n" +
            "[Pad1]\nType = DualShock2\n" + Pad("FaceSouth", "FaceEast", "FaceWest", "FaceNorth") + "\n");
    }

    static void RetroArch(string dir, IReadOnlyList<BiosFile> bios)
    {
        var system = Path.Combine(dir, "system");
        foreach (var id in new[] { "ps1", "segacd", "saturn" }) Copy(bios, id, system);
        Copy(bios, "dreamcast", Path.Combine(system, "dc"));

        // Start+Select quits back to EmuHub, L3+R3 opens the menu
        WriteIfMissing(Path.Combine(dir, "retroarch.cfg"),
            "input_quit_gamepad_combo = \"4\"\ninput_menu_toggle_gamepad_combo = \"2\"\n" +
            "quit_press_twice = \"false\"\nsystem_directory = \":\\system\"\n");
    }

    static void Dolphin(string dir)
    {
        var data = DataDir(dir, Path.Combine("Config", "Dolphin.ini"),
            Path.Combine(AppData, "Dolphin Emulator"), Path.Combine(Documents, "Dolphin Emulator"));
        if (data != dir) return;
        WriteIfMissing(Path.Combine(dir, "User", "Config", "Dolphin.ini"),
            "[Analytics]\nPermissionAsked = True\nEnabled = False\n[Interface]\nConfirmStop = False\n[Display]\nFullscreen = True\n");
    }

    static void Ps3Firmware(string exe, IReadOnlyList<BiosFile> bios)
    {
        var pup = bios.FirstOrDefault(b => b.SystemId == "ps3");
        if (pup == null || Directory.Exists(Path.Combine(Path.GetDirectoryName(exe)!, "dev_flash", "sys", "external"))) return;
        Process.Start(new ProcessStartInfo(exe, $"--installfw \"{pup.Path}\"") { UseShellExecute = false });
    }
}
