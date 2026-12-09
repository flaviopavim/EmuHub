using System.Text.Json;

namespace EmuHub.Core;

/// <summary>Configuração persistida em %USERPROFILE%\EmuHub\config.json.</summary>
public sealed class AppConfig
{
    public bool Fullscreen { get; set; } = true;
    public bool OnlyWithGames { get; set; } = true;
    public bool DownloadArt { get; set; } = true;
    public bool AutoScan { get; set; } = true;

    /// <summary>Pastas que o usuário apontou para varrer em busca de ROMs.</summary>
    public List<string> LibraryFolders { get; set; } = new();
    public string? RomsRoot { get; set; }
    public string? EmulatorsRoot { get; set; }

    /// <summary>pathKey do emulador -> caminho do .exe</summary>
    public Dictionary<string, string> EmulatorPaths { get; set; } = new();
    /// <summary>id do console -> pasta de ROMs (sobrescreve o padrão)</summary>
    public Dictionary<string, string> RomFolders { get; set; } = new();
    /// <summary>id do console -> id do emulador escolhido</summary>
    public Dictionary<string, string> SelectedEmulator { get; set; } = new();

    // ---------- caminhos ----------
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
            if (sel != null && EmulatorLauncher.FindExe(this, sel) != null) return sel;
        }
        return s.Emulators.FirstOrDefault(e => EmulatorLauncher.FindExe(this, e) != null) ?? s.Emulators[0];
    }

    // ---------- persistência ----------
    public static AppConfig Load()
    {
        try
        {
            Directory.CreateDirectory(HomeDir);
            if (File.Exists(ConfigFile))
                return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigFile)) ?? new AppConfig();
        }
        catch { /* config corrompida: começa do zero */ }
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
        catch { /* sem permissão: ignora */ }
    }

    /// <summary>Cria as pastas roms\&lt;console&gt; e emulators para o usuário colar os arquivos.</summary>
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
