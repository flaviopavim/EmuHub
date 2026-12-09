using System.Text.Json;

namespace EmuHub.Core;

/// <summary>Guarda o índice da biblioteca em library.json e dispara as varreduras.</summary>
public static class LibraryService
{
    static string IndexFile => Path.Combine(AppConfig.HomeDir, "library.json");

    public static List<Game> Load()
    {
        try
        {
            if (File.Exists(IndexFile))
                return JsonSerializer.Deserialize<List<Game>>(File.ReadAllText(IndexFile)) ?? new();
        }
        catch { }
        return new();
    }

    static void Save(List<Game> games)
    {
        try
        {
            Directory.CreateDirectory(AppConfig.HomeDir);
            File.WriteAllText(IndexFile, JsonSerializer.Serialize(games));
        }
        catch { }
    }

    /// <summary>Pastas escolhidas pelo usuário + a pasta padrão roms\.</summary>
    public static List<string> Roots(AppConfig cfg) =>
        cfg.LibraryFolders.Append(cfg.RomsRootDir).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static Task<ScanResult> ScanAsync(AppConfig cfg, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var previous = Load();
        var roots = Roots(cfg);
        return Task.Run(() =>
        {
            var r = LibraryScanner.Scan(roots, previous, progress, ct);
            Save(r.Games);
            return r;
        }, ct);
    }
}
