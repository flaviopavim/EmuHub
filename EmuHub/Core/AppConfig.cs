using System.Text.Json;

namespace EmuHub.Core;

/// <summary>Settings persisted in %USERPROFILE%\EmuHub\config.json.</summary>
public sealed class AppConfig
{
    public bool Fullscreen { get; set; } = true;
    public bool OnlyWithGames { get; set; } = true;
    public bool DownloadArt { get; set; } = true;
    public bool AutoScan { get; set; } = true;
    /// <summary>The automatic setup was already offered at startup.</summary>
    public bool SetupOffered { get; set; }

    /// <summary>UI language code ("en", "pt", "es", "ja", "zh") or empty to follow the system language.</summary>
    public string Language { get; set; } = "";

    /// <summary>Folders the user pointed to for scanning ROMs.</summary>
    public List<string> LibraryFolders { get; set; } = new();
    public string? RomsRoot { get; set; }
    public string? EmulatorsRoot { get; set; }

    /// <summary>emulator pathKey -> .exe path</summary>
    public Dictionary<string, string> EmulatorPaths { get; set; } = new();
    /// <summary>console id -> ROM folder (overrides the default)</summary>
    public Dictionary<string, string> RomFolders { get; set; } = new();
    /// <summary>console id -> chosen emulator id</summary>
    public Dictionary<string, string> SelectedEmulator { get; set; } = new();

    // ---------- paths ----------
    public static string HomeDir { get; } =
        Environment.GetEnvironmentVariable("EMUHUB_HOME") is { Length: > 0 } h
            ? h
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "EmuHub");

    static string ConfigFile => Path.Combine(HomeDir, "config.json");

    public string RomsRootDir => RomsRoot is { Length: > 0 } r ? r : Path.Combine(HomeDir, "roms");
    public string EmulatorsRootDir => EmulatorsRoot is { Length: > 0 } r ? r : Path.Combine(HomeDir, "emulators");

    public string RomFolderFor(SystemDef s) =>
        RomFolders.TryGetValue(s.Id, out var p) && p.Length > 0 ? p : Path.Combine(RomsRootDir, s.Id);

    public EmulatorDef EmulatorFor(SystemDef s)
    {
        if (SelectedEmulator.TryGetValue(s.Id, out var id))
        {
            var sel = s.Emulators.FirstOrDefault(e => e.Id == id);
            if (sel != null && EmulatorLauncher.IsReady(this, sel)) return sel;
        }
        return s.Emulators.FirstOrDefault(e => EmulatorLauncher.IsReady(this, e)) ?? s.Emulators[0];
    }

    // ---------- persistence ----------
    public static AppConfig Load()
    {
        try
        {
            Directory.CreateDirectory(HomeDir);
            if (File.Exists(ConfigFile))
                return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigFile)) ?? new AppConfig();
        }
        catch { /* corrupt config: start from scratch */ }
        return new AppConfig();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(HomeDir);
            File.WriteAllText(ConfigFile,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* no permission: ignore */ }
    }

    /// <summary>Creates the roms\&lt;console&gt; and emulators folders so the user can drop files in.</summary>
    public void EnsureFolders()
    {
        try
        {
            Directory.CreateDirectory(EmulatorsRootDir);
            Directory.CreateDirectory(RomsRootDir);
        }
        catch { }
    }
}
