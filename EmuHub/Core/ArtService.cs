using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace EmuHub.Core;

public enum ArtKind { Boxart, Snap, Title }

/// <summary>
/// Busca capas, capturas de tela e ícones de console, com cache em disco (EmuHub\art).
/// Fonte: repositórios abertos libretro-thumbnails e retroarch-assets, no GitHub.
/// Só o NOME do arquivo do jogo vai na requisição, nada mais.
/// </summary>
public static partial class ArtService
{
    const string ThumbsBase = "https://raw.githubusercontent.com/libretro-thumbnails/";
    const string IconsBase = "https://raw.githubusercontent.com/libretro/retroarch-assets/master/xmb/monochrome/png/";

    static readonly HttpClient Http = CreateClient();
    static readonly SemaphoreSlim Gate = new(4);
    static readonly ConcurrentDictionary<string, Task<string?>> InFlight = new();
    static long _offlineUntil;

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("EmuHub/1.0");
        return c;
    }

    public static string CacheDir => Path.Combine(AppConfig.HomeDir, "art");

    static string Hash(string s) =>
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(s)))[..16];

    [GeneratedRegex(@"[&*/:`<>?\\|""]")]
    private static partial Regex BadChars();

    [GeneratedRegex(@"\s*[\(\[][^\)\]]*[\)\]]")]
    private static partial Regex Tags();

    static string Sanitize(string n) => BadChars().Replace(n, "_");

    /// <summary>Variações de nome para tentar (os nomes do libretro seguem o padrão No-Intro).</summary>
    static IEnumerable<string> NameCandidates(string raw)
    {
        var seen = new HashSet<string>();
        if (seen.Add(raw)) yield return raw;

        var baseName = Tags().Replace(raw, "").Trim();
        // "Nome (USA) (Rev 1)" -> "Nome (USA)"
        var firstTag = Regex.Match(raw, @"^[^\(\[]+\([^\)]*\)");
        if (firstTag.Success && seen.Add(firstTag.Value.Trim())) yield return firstTag.Value.Trim();

        foreach (var region in new[] { "USA", "Europe", "World", "USA, Europe", "Japan", "Brazil" })
        {
            var n = $"{baseName} ({region})";
            if (seen.Add(n)) yield return n;
        }
    }

    // ------------------------------------------------------------------ capas
    /// <summary>Caminho da imagem em cache (sem rede), ou null.</summary>
    public static string? Cached(Game g, ArtKind kind)
    {
        var p = PathFor(g, kind);
        return p != null && File.Exists(p) ? p : null;
    }

    static string? PathFor(Game g, ArtKind kind)
    {
        if (SystemInfo.ArtName(g.SystemId) == null) return null;
        var key = Hash(g.ArtName.Length > 0 ? g.ArtName : g.Name);
        return Path.Combine(CacheDir, g.SystemId, kind.ToString(), key + ".png");
    }

    public static Task<string?> GetAsync(Game g, ArtKind kind, bool download)
    {
        var png = PathFor(g, kind);
        if (png == null) return Task.FromResult<string?>(null);
        if (File.Exists(png)) return Task.FromResult<string?>(png);
        if (!download) return Task.FromResult<string?>(null);

        var miss = Path.ChangeExtension(png, ".miss");
        if (File.Exists(miss) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(miss)).TotalDays < 14)
            return Task.FromResult<string?>(null);
        if (Environment.TickCount64 < Interlocked.Read(ref _offlineUntil))
            return Task.FromResult<string?>(null);

        return InFlight.GetOrAdd(png, _ => Task.Run(async () =>
        {
            try { return await DownloadAsync(g, kind, png, miss); }
            finally { InFlight.TryRemove(png, out Task<string?>? _); }
        }));
    }

    static async Task<string?> DownloadAsync(Game g, ArtKind kind, string png, string miss)
    {
        var art = SystemInfo.ArtName(g.SystemId)!;
        var repo = art.Replace(' ', '_').Replace("&", "_");
        var raw = g.ArtName.Length > 0 ? g.ArtName : g.Name;
        var nameFile = Path.Combine(CacheDir, g.SystemId, "names", Hash(raw) + ".txt");

        var candidates = new List<string>();
        if (kind != ArtKind.Boxart && File.Exists(nameFile))
            candidates.Add(File.ReadAllText(nameFile));
        candidates.AddRange(NameCandidates(raw));

        await Gate.WaitAsync();
        try
        {
            foreach (var cand in candidates.Distinct())
            {
                var url = $"{ThumbsBase}{repo}/master/Named_{KindDir(kind)}/{Uri.EscapeDataString(Sanitize(cand))}.png";
                var bytes = await FetchAsync(url);
                if (bytes == null) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(png)!);
                var tmp = png + ".tmp";
                await File.WriteAllBytesAsync(tmp, bytes);
                File.Move(tmp, png, true);
                Directory.CreateDirectory(Path.GetDirectoryName(nameFile)!);
                await File.WriteAllTextAsync(nameFile, cand);
                return png;
            }

            // não achou em nenhuma variação: lembra para não tentar de novo por 14 dias
            if (Environment.TickCount64 >= Interlocked.Read(ref _offlineUntil))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(png)!);
                await File.WriteAllTextAsync(miss, DateTime.UtcNow.ToString("O"));
            }
        }
        catch { }
        finally { Gate.Release(); }
        return null;
    }

    static string KindDir(ArtKind k) => k switch
    {
        ArtKind.Boxart => "Boxarts",
        ArtKind.Snap => "Snaps",
        _ => "Titles",
    };

    /// <summary>Baixa uma imagem. Null = não existe (404) ou sem rede (marca offline por 1 min).</summary>
    static async Task<byte[]?> FetchAsync(string url)
    {
        try
        {
            using var resp = await Http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            var bytes = await resp.Content.ReadAsByteArrayAsync();
            bool png = bytes.Length > 100 && bytes[0] == 0x89 && bytes[1] == 'P' && bytes[2] == 'N' && bytes[3] == 'G';
            bool jpg = bytes.Length > 100 && bytes[0] == 0xFF && bytes[1] == 0xD8;
            return png || jpg ? bytes : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Interlocked.Exchange(ref _offlineUntil, Environment.TickCount64 + 60_000);
            return null;
        }
    }

    // ------------------------------------------------------------------ ícones dos consoles
    public static async Task<string?> GetSystemIconAsync(string systemId, bool download)
    {
        var name = SystemInfo.IconName(systemId);
        if (name == null) return null;
        var path = Path.Combine(CacheDir, "icons", systemId + ".png");
        if (File.Exists(path)) return path;
        if (!download) return null;
        var miss = path + ".miss";
        if (File.Exists(miss) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(miss)).TotalDays < 14) return null;
        if (Environment.TickCount64 < Interlocked.Read(ref _offlineUntil)) return null;

        var bytes = await FetchAsync(IconsBase + Uri.EscapeDataString(name) + ".png");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (bytes == null)
            {
                if (Environment.TickCount64 >= Interlocked.Read(ref _offlineUntil))
                    await File.WriteAllTextAsync(miss, "x");
                return null;
            }
            await File.WriteAllBytesAsync(path, bytes);
            return path;
        }
        catch { return null; }
    }
}
