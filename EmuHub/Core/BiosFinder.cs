using System.Security.Cryptography;
using System.Text;

namespace EmuHub.Core;

/// <summary>A BIOS / firmware file found on the user's disks.</summary>
public sealed record BiosFile(string SystemId, string Path, string CanonicalName);

/// <summary>
/// Looks for BIOS files the user already owns (ROM folders, emulators folder, EmuHub\bios).
/// EmuHub never downloads BIOS files: they are copyrighted.
/// </summary>
public static class BiosFinder
{
    /// <summary>Folder where the user can drop BIOS files by hand.</summary>
    public static string DropDir => Path.Combine(AppConfig.HomeDir, "bios");

    // MD5 of known good dumps -> (console, name the emulators expect). Source: libretro System.dat
    static readonly Dictionary<string, (string System, string Name)> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["924e392ed05558ffdb115408c263dccf"] = ("ps1", "scph1001.bin"),
        ["8dd7d5296a650fac7319bce665a6a53c"] = ("ps1", "scph5500.bin"),
        ["490f666e1afb15b7362b406ed1cea246"] = ("ps1", "scph5501.bin"),
        ["32736f17079d0b2b7024407c39bd3050"] = ("ps1", "scph5502.bin"),
        ["1e68c231d0896b7eadcad1d7d8e76129"] = ("ps1", "scph7001.bin"),
        ["b9d9a0286c33dc6b7237bb13cd46fdee"] = ("ps1", "scph7502.bin"),
        ["e66fa1dc5820d254611fdcdba0662372"] = ("segacd", "bios_CD_E.bin"),
        ["278a9397d192149e84e820ac621a8edd"] = ("segacd", "bios_CD_J.bin"),
        ["2efd74e3232ff260e371b99f84024f7f"] = ("segacd", "bios_CD_U.bin"),
        ["3240872c70984b6cbfda1586cab68dbe"] = ("saturn", "mpr-17933.bin"),
        ["85ec9ca47d8f6807718151cbcca8b964"] = ("saturn", "sega_101.bin"),
        ["af5828fdff51384f99b3c4926be27762"] = ("saturn", "saturn_bios.bin"),
        ["e10c53c2f8b90bab96ead2d368858623"] = ("dreamcast", "dc_boot.bin"),
    };

    const int Kb = 1024, Mb = 1024 * 1024;

    public static List<BiosFile> Find(AppConfig cfg, CancellationToken ct = default)
    {
        var roots = new List<string> { DropDir, cfg.EmulatorsRootDir };
        roots.AddRange(cfg.LibraryFolders);
        var opts = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 6, IgnoreInaccessible = true };

        var found = new List<BiosFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // console + name
        foreach (var root in roots.Where(Directory.Exists))
        {
            IEnumerable<FileInfo> files;
            try { files = new DirectoryInfo(root).EnumerateFiles("*", opts); }
            catch { continue; }

            foreach (var f in files)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if (Identify(f) is { } b && seen.Add(b.SystemId + "/" + b.CanonicalName)) found.Add(b);
                }
                catch { /* unreadable file */ }
            }
        }
        return found;
    }

    static BiosFile? Identify(FileInfo f)
    {
        var name = f.Name.ToLowerInvariant();
        long len = f.Length;

        if (name == "ps3updat.pup") return new("ps3", f.FullName, "PS3UPDAT.PUP");

        // Cheap filters first, so ROMs are not hashed.
        var looksBios = name.Contains("bios") || name.StartsWith("scph") || name.StartsWith("ps-") ||
                        name.StartsWith("mpr-") || name.StartsWith("sega_") || name.StartsWith("dc_") ||
                        name.StartsWith("mcpx") || f.Directory?.Name.Equals("bios", StringComparison.OrdinalIgnoreCase) == true;
        if (!looksBios) return null;

        if (len is 128 * Kb or 512 * Kb or 2 * Mb)
        {
            using var s = f.OpenRead();
            if (Known.TryGetValue(Convert.ToHexString(MD5.HashData(s)), out var k)) return new(k.System, f.FullName, k.Name);
        }

        // PS2: 4 MB ROM with a ROMVER entry in its directory
        if (len == 4 * Mb && Contains(f.FullName, "ROMVER")) return new("ps2", f.FullName, f.Name);

        // PS1 dumps that are not in the table
        if (len == 512 * Kb && name.EndsWith(".bin") && (name.StartsWith("scph") || name.StartsWith("ps-")) && Contains(f.FullName, "Sony Computer Entertainment"))
            return new("ps1", f.FullName, name);

        if (len == 512 && name.StartsWith("mcpx")) return new("xbox", f.FullName, "mcpx_1.0.bin");
        return null;
    }

    static bool Contains(string path, string text) =>
        File.ReadAllBytes(path).AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;
}
