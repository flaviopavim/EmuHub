using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace EmuHub.Core;

public sealed class ScanResult
{
    public List<Game> Games { get; } = new();
    public List<string> Unidentified { get; } = new();
    public int FilesSeen { get; set; }
    public int Reused { get; set; }
}

public readonly record struct ScanProgress(string Current, int Files, int Found);

/// <summary>
/// Varre pastas e subpastas atrás de ROMs e descobre o console de cada uma:
/// 1) pelo conteúdo (cabeçalho do disco, do .rvz, dentro do .zip, do .cue);
/// 2) pela extensão (quando só um console usa aquela extensão);
/// 3) pelo nome da pasta (ex.: "PS2", "Super Nintendo", "roms\gba").
/// </summary>
public static partial class LibraryScanner
{
    // extensão -> consoles que a usam
    static readonly Dictionary<string, List<string>> ExtMap = BuildExtMap();

    // apelidos de pasta, do mais longo para o mais curto
    static readonly (string Alias, string System)[] AliasList = Catalog.Systems
        .SelectMany(s => SystemInfo.Aliases.GetValueOrDefault(s.Id, [s.Id]).Select(a => (a, s.Id)))
        .OrderByDescending(x => x.a.Length)
        .ToArray();

    static readonly Dictionary<string, string> AliasExact = AliasList
        .GroupBy(x => x.Alias).ToDictionary(g => g.Key, g => g.First().System);

    static readonly HashSet<string> SkipDirs = new(StringComparer.OrdinalIgnoreCase)
        { "$RECYCLE.BIN", "System Volume Information", "@eaDir", "node_modules" };

    static Dictionary<string, List<string>> BuildExtMap()
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in Catalog.Systems)
            foreach (var e in s.Extensions)
            {
                if (e is "m3u") continue; // m3u duplicaria os discos
                if (!map.TryGetValue(e, out var l)) map[e] = l = new List<string>();
                l.Add(s.Id);
            }
        return map;
    }

    static string Norm(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    static string? HintFromSegments(IReadOnlyList<string> segs)
    {
        for (int i = segs.Count - 1; i >= 0; i--)
        {
            var n = Norm(segs[i]);
            if (n.Length == 0) continue;
            if (AliasExact.TryGetValue(n, out var sys)) return sys;
            foreach (var (alias, s) in AliasList)
                if (alias.Length >= 5 && n.Contains(alias)) return s;
        }
        return null;
    }

    // ------------------------------------------------------------------ varredura
    public static ScanResult Scan(IEnumerable<string> roots, IReadOnlyCollection<Game> previous,
        IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var result = new ScanResult();
        var prev = previous.GroupBy(g => g.Path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int tick = 0;

        void Add(Game g)
        {
            if (seen.Add(g.Path)) result.Games.Add(g);
        }

        foreach (var root0 in roots.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var root = root0.TrimEnd('\\', '/');
            if (root.Length == 2 && root[1] == ':') root += "\\";
            if (!Directory.Exists(root)) continue;

            var rootName = Path.GetFileName(root);
            var stack = new Stack<(string Dir, string[] Segs)>();
            stack.Push((root, rootName.Length > 0 ? [rootName] : []));

            while (stack.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var (dir, segs) = stack.Pop();

                string[] files, subdirs;
                try
                {
                    files = Directory.GetFiles(dir);
                    subdirs = Directory.GetDirectories(dir);
                }
                catch { continue; }

                // jogos que são pasta (PS3 / PS4): não entra dentro
                if (TryFolderGame(dir, out var folderGame))
                {
                    Add(folderGame!);
                    continue;
                }

                var hint = HintFromSegments(segs);

                // arquivos de faixa referenciados por .cue/.gdi não são jogos por si só
                var consumed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in files)
                {
                    var e = Path.GetExtension(f);
                    if (e.Equals(".cue", StringComparison.OrdinalIgnoreCase) || e.Equals(".gdi", StringComparison.OrdinalIgnoreCase))
                        foreach (var r in ReferencedFiles(f)) consumed.Add(Path.GetFullPath(Path.Combine(dir, r)));
                }

                foreach (var f in files)
                {
                    var ext = Path.GetExtension(f).TrimStart('.').ToLowerInvariant();
                    if (!ExtMap.ContainsKey(ext)) continue;
                    if (consumed.Contains(Path.GetFullPath(f))) continue;

                    result.FilesSeen++;
                    if (++tick % 40 == 0)
                        progress?.Report(new ScanProgress(dir, result.FilesSeen, result.Games.Count));

                    long size = 0, mtime = 0;
                    try
                    {
                        var fi = new FileInfo(f);
                        size = fi.Length;
                        mtime = fi.LastWriteTimeUtc.Ticks;
                    }
                    catch { continue; }

                    if (prev.TryGetValue(f, out var old) && old.Size == size && old.Mtime == mtime)
                    {
                        Add(old);
                        result.Reused++;
                        continue;
                    }

                    var sys = Classify(f, ext, size, hint);
                    if (sys == null)
                    {
                        result.Unidentified.Add(f);
                        continue;
                    }

                    var raw = Path.GetFileNameWithoutExtension(f);
                    Add(new Game(Names.Clean(raw), f, sys, raw, size, mtime));
                }

                foreach (var d in subdirs)
                {
                    var name = Path.GetFileName(d);
                    if (name.StartsWith('.') || SkipDirs.Contains(name)) continue;
                    stack.Push((d, [.. segs, name]));
                }
            }
        }

        progress?.Report(new ScanProgress("", result.FilesSeen, result.Games.Count));
        result.Games.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return result;
    }

    static bool TryFolderGame(string dir, out Game? game)
    {
        game = null;
        try
        {
            var name = Path.GetFileName(dir);
            string[] ps3 = [Path.Combine(dir, "PS3_GAME", "USRDIR", "EBOOT.BIN"), Path.Combine(dir, "USRDIR", "EBOOT.BIN")];
            var e3 = ps3.FirstOrDefault(File.Exists);
            if (e3 != null && (Directory.Exists(Path.Combine(dir, "PS3_GAME")) || File.Exists(Path.Combine(dir, "PARAM.SFO"))))
            {
                game = new Game(Names.Clean(name), e3, "ps3", name);
                return true;
            }
            var e4 = Path.Combine(dir, "eboot.bin");
            if (File.Exists(e4) && Directory.Exists(Path.Combine(dir, "sce_sys")))
            {
                game = new Game(Names.Clean(name), e4, "ps4", name);
                return true;
            }
        }
        catch { }
        return false;
    }

    [GeneratedRegex("\"([^\"]+)\"|(\\S+\\.(?:bin|raw|iso|img|wav))", RegexOptions.IgnoreCase)]
    private static partial Regex FileRef();

    static IEnumerable<string> ReferencedFiles(string cueOrGdi)
    {
        var list = new List<string>();
        try
        {
            bool cue = cueOrGdi.EndsWith(".cue", StringComparison.OrdinalIgnoreCase);
            foreach (var line in File.ReadLines(cueOrGdi).Take(400))
            {
                var t = line.Trim();
                if (cue)
                {
                    if (!t.StartsWith("FILE", StringComparison.OrdinalIgnoreCase)) continue;
                    var m = FileRef().Match(t);
                    if (m.Success) list.Add(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
                }
                else
                {
                    // gdi: "1 0 4 2352 track01.bin 0"
                    foreach (Match m in FileRef().Matches(t))
                        list.Add(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);
                }
            }
        }
        catch { }
        return list;
    }

    // ------------------------------------------------------------------ classificação
    static string? Classify(string path, string ext, long size, string? hint)
    {
        var cands = ExtMap[ext];
        string? sniffed = null;
        try
        {
            sniffed = ext switch
            {
                "iso" or "img" or "mdf" or "gcm" or "tgc" => SniffDisc(path),
                "bin" => SniffCart(path) ?? (size > 1_000_000 ? SniffDisc(path) : null),
                "cue" => SniffCue(path),
                "rvz" or "wia" => SniffWia(path),
                "zip" => SniffZip(path),
                _ => null,
            };
        }
        catch { /* arquivo bloqueado ou corrompido: cai para hint/extensão */ }

        // CD de PS1 cabe em ~800 MB; acima disso (ou numa pasta "PS2") é DVD de PS2,
        // cujo SYSTEM.CNF pode ficar além do trecho lido e cair na regra genérica "PLAYSTATION".
        if (sniffed == "ps1" && ext is "iso" or "img" or "bin" && (hint == "ps2" || size > 800L * 1024 * 1024))
            sniffed = "ps2";

        if (sniffed != null && cands.Contains(sniffed)) return sniffed;
        if (hint != null && cands.Contains(hint)) return hint;
        if (cands.Count == 1) return cands[0];

        return ext switch
        {
            "bin" when size <= 65536 => "atari2600",
            "gcm" or "tgc" => "gamecube",
            "wbfs" or "wad" => "wii",
            _ => null,
        };
    }

    static byte[] ReadHead(string path, int max)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var buf = new byte[(int)Math.Min(fs.Length, max)];
        int read = 0;
        while (read < buf.Length)
        {
            int n = fs.Read(buf, read, buf.Length - read);
            if (n <= 0) break;
            read += n;
        }
        return read == buf.Length ? buf : buf[..read];
    }

    static bool Has(byte[] buf, string text) =>
        buf.AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;

    static uint BigEndian(byte[] b, int off) =>
        b.Length < off + 4 ? 0 : (uint)(b[off] << 24 | b[off + 1] << 16 | b[off + 2] << 8 | b[off + 3]);

    static string? SniffDisc(string path)
    {
        var b = ReadHead(path, 4 * 1024 * 1024);
        if (BigEndian(b, 0x1C) == 0xC2339F3D) return "gamecube";
        if (BigEndian(b, 0x18) == 0x5D1C9EA3) return "wii";
        if (Has(b, "SEGA SEGASATURN")) return "saturn";
        if (Has(b, "SEGADISCSYSTEM") || Has(b, "SEGA MEGA DRIVE") || Has(b, "SEGA GENESIS")) return "segacd";
        if (Has(b, "PSP_GAME")) return "psp";
        if (Has(b, "MICROSOFT*XBOX*MEDIA")) return "xbox";
        if (Has(b, "PC Engine CD-ROM SYSTEM")) return "pce";
        if (Has(b, "BOOT2")) return "ps2";
        if (Has(b, "cdrom:") || Has(b, "BOOT =") || Has(b, "BOOT=")) return "ps1";
        if (Has(b, "PLAYSTATION")) return "ps1";
        if (b.Length > 8 && b[0] == 0x01 && b[1] == 0x5A && b[2] == 0x5A && b[3] == 0x5A && b[4] == 0x5A && b[5] == 0x5A) return "3do";
        return null;
    }

    static string? SniffCart(string path)
    {
        var b = ReadHead(path, 0x200);
        if (b.Length < 0x110) return null;
        var head = Encoding.ASCII.GetString(b, 0x100, 16);
        if (head.StartsWith("SEGA 32X")) return "32x";
        if (head.StartsWith("SEGA")) return "megadrive";
        return null;
    }

    static string? SniffCue(string path)
    {
        var dir = Path.GetDirectoryName(path)!;
        foreach (var r in ReferencedFiles(path))
        {
            var track = Path.Combine(dir, r);
            if (!File.Exists(track)) continue;
            var ext = Path.GetExtension(track).ToLowerInvariant();
            if (ext is ".wav" or ".mp3" or ".flac" or ".ogg") continue;
            return SniffDisc(track);
        }
        return null;
    }

    static string? SniffWia(string path)
    {
        var b = ReadHead(path, 0x60);
        if (b.Length < 0x4C) return null;
        bool ok = (b[0] == 'W' && b[1] == 'I' && b[2] == 'A') || (b[0] == 'R' && b[1] == 'V' && b[2] == 'Z');
        if (!ok) return null;
        return BigEndian(b, 0x48) switch { 1 => "gamecube", 2 => "wii", _ => null };
    }

    static string? SniffZip(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        foreach (var e in zip.Entries.Take(200))
        {
            var ext = Path.GetExtension(e.Name).TrimStart('.');
            if (ext.Length == 0 || ext.Equals("zip", StringComparison.OrdinalIgnoreCase)) continue;
            if (ExtMap.TryGetValue(ext, out var l) && l.Count == 1) return l[0];
        }
        return null;
    }
}
