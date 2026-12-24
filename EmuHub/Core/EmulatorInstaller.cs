using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EmuHub.Core;

/// <summary>
/// Downloads and unpacks emulators from their official release pages into the emulators folder.
/// Only open source projects are listed. Where the release publishes a SHA-256 digest it is verified.
/// </summary>
public static class EmulatorInstaller
{
    /// <summary>Where an emulator comes from: a GitHub repo + asset name pattern, installed into <see cref="Folder"/>.</summary>
    sealed record Source(string Folder, string Repo, string AssetPattern);

    const string RetroArchUrl = "https://buildbot.libretro.com/nightly/windows/x86_64/RetroArch.7z";
    const string CoreUrl = "https://buildbot.libretro.com/nightly/windows/x86_64/latest/{0}_libretro.dll.zip";

    static readonly Dictionary<string, Source> Sources = new()
    {
        ["mesen"] = new("Mesen2", "SourMesen/Mesen2", @"Windows.*\.zip$"),
        ["bsnes"] = new("bsnes", "bsnes-emu/bsnes", @"windows\.zip$"),
        ["rmg"] = new("RMG", "Rosalie241/RMG", @"Portable-Windows64.*\.zip$"),
        ["mgba"] = new("mGBA", "mgba-emu/mgba", @"win64\.7z$"),
        ["sameboy"] = new("SameBoy", "LIJI32/SameBoy", @"winsdl.*\.zip$"),
        ["melonds"] = new("melonDS", "melonDS-emu/melonDS", @"windows-x86_64\.zip$"),
        ["cemu"] = new("Cemu", "cemu-project/Cemu", @"windows-x64\.zip$"),
        ["azahar"] = new("Azahar", "azahar-emu/azahar", @"^azahar-windows-msvc-[\d.]+\.zip$"),
        ["duckstation"] = new("duckstation", "stenzek/duckstation", @"windows-x64-release\.zip$"),
        ["pcsx2"] = new("PCSX2", "PCSX2/pcsx2", @"windows-x64-Qt\.7z$"),
        ["rpcs3"] = new("RPCS3", "RPCS3/rpcs3-binaries-win", @"win64_msvc\.7z$"),
        ["shadps4"] = new("shadPS4", "shadps4-emu/shadPS4", @"win64-sdl.*\.zip$"),
        ["ppsspp"] = new("PPSSPP", "hrydgard/ppsspp", @"Windows-x64\.zip$"),
        ["flycast"] = new("Flycast", "flyinghead/flycast", @"win64.*\.zip$"),
        ["xemu"] = new("xemu", "xemu-project/xemu", @"^xemu-[\d.]+-windows-x86_64\.zip$"),
        ["xenia"] = new("Xenia", "xenia-canary/xenia-canary-releases", @"windows.*\.zip$"),
        ["stella"] = new("Stella", "stella-emu/stella", @"windows\.zip$"),
    };

    static readonly Regex Unwanted = new(@"symbols|pdb|arm|linux|dbg|appimage|installer", RegexOptions.IgnoreCase);

    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(20) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("EmuHub");
        return c;
    }

    /// <summary>True if EmuHub knows an official download for this emulator (or its libretro core).</summary>
    public static bool CanInstall(EmulatorDef e) => e.Core != null || e.Id == "dolphin" || Sources.ContainsKey(e.Id);

    /// <summary>
    /// Downloads and installs the emulator. Returns null on success or a localized error message.
    /// <paramref name="progress"/> receives (percent 0..100 or -1 for unknown, status text).
    /// </summary>
    public static async Task<string?> InstallAsync(AppConfig cfg, EmulatorDef emu, IProgress<(double Percent, string Text)> progress, CancellationToken ct)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "emuhub-dl-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            if (emu.Core != null) return await InstallCoreAsync(cfg, emu, tmp, progress, ct);

            if (emu.Id == "dolphin") return await InstallDolphinAsync(cfg, emu, tmp, progress, ct);
            if (!Sources.TryGetValue(emu.Id, out var src)) return Loc.T("err_no_auto", emu.Name);
            var (url, name, digest) = await FindAssetAsync(src, ct);
            if (url == null) return Loc.T("err_no_asset", emu.Name);

            var file = Path.Combine(tmp, name!);
            await DownloadAsync(url, file, emu.Name, progress, ct);
            if (digest != null && !Sha256Matches(file, digest)) return Loc.T("err_checksum", emu.Name);

            progress.Report((-1, Loc.T("inst_extracting")));
            Extract(file, Path.Combine(cfg.EmulatorsRootDir, src.Folder));
            return Finish(cfg, emu);
        }
        catch (OperationCanceledException) { return Loc.T("err_cancelled"); }
        catch (Exception ex) { return Loc.T("err_download", emu.Name, ex.Message); }
        finally { try { Directory.Delete(tmp, true); } catch { } }
    }

    // ---- RetroArch cores: install RetroArch itself when missing, then fetch the core ----
    static async Task<string?> InstallCoreAsync(AppConfig cfg, EmulatorDef emu, string tmp, IProgress<(double, string)> progress, CancellationToken ct)
    {
        var exe = EmulatorLauncher.FindExe(cfg, emu);
        if (exe == null)
        {
            var file = Path.Combine(tmp, "RetroArch.7z");
            await DownloadAsync(RetroArchUrl, file, "RetroArch", progress, ct);
            progress.Report((-1, Loc.T("inst_extracting")));
            Extract(file, Path.Combine(cfg.EmulatorsRootDir, "RetroArch"));
            EmulatorLauncher.ClearCache();
            exe = EmulatorLauncher.FindExe(cfg, emu);
            if (exe == null) return Loc.T("err_download", "RetroArch", "retroarch.exe");
        }

        var cores = Path.Combine(Path.GetDirectoryName(exe)!, "cores");
        if (File.Exists(Path.Combine(cores, emu.Core + "_libretro.dll"))) return null;
        Directory.CreateDirectory(cores);
        var zip = Path.Combine(tmp, emu.Core + ".zip");
        await DownloadAsync(string.Format(CoreUrl, emu.Core), zip, emu.Core!, progress, ct);
        ZipFile.ExtractToDirectory(zip, cores, true);
        return File.Exists(Path.Combine(cores, emu.Core + "_libretro.dll")) ? null : Loc.T("err_download", emu.Core!, "core");
    }

    // ---- Dolphin publishes its builds on its own site, not on GitHub releases ----
    static async Task<string?> InstallDolphinAsync(AppConfig cfg, EmulatorDef emu, string tmp, IProgress<(double, string)> progress, CancellationToken ct)
    {
        var page = await Http.GetStringAsync("https://dolphin-emu.org/download/", ct);
        var url = Regex.Match(page, @"https://dl\.dolphin-emu\.org/releases/[^""]+x64\.7z").Value;
        if (url.Length == 0) return Loc.T("err_no_asset", emu.Name);
        var file = Path.Combine(tmp, "dolphin.7z");
        await DownloadAsync(url, file, emu.Name, progress, ct);
        progress.Report((-1, Loc.T("inst_extracting")));
        Extract(file, Path.Combine(cfg.EmulatorsRootDir, "Dolphin"));
        return Finish(cfg, emu);
    }

    static string? Finish(AppConfig cfg, EmulatorDef emu)
    {
        EmulatorLauncher.ClearCache();
        return EmulatorLauncher.FindExe(cfg, emu) != null ? null : Loc.T("err_download", emu.Name, "exe");
    }

    // ---- GitHub release lookup ----
    static async Task<(string? Url, string? Name, string? Digest)> FindAssetAsync(Source src, CancellationToken ct)
    {
        using var resp = await Http.GetAsync($"https://api.github.com/repos/{src.Repo}/releases/latest", ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var pattern = new Regex(src.AssetPattern, RegexOptions.IgnoreCase);
        foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            var name = a.GetProperty("name").GetString() ?? "";
            if (!pattern.IsMatch(name) || Unwanted.IsMatch(name)) continue;
            string? digest = a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
            return (a.GetProperty("browser_download_url").GetString(), name, digest);
        }
        return (null, null, null);
    }

    // ---- download / verify / extract ----
    static async Task DownloadAsync(string url, string path, string label, IProgress<(double, string)> progress, CancellationToken ct)
    {
        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? -1;
        await using var src = await resp.Content.ReadAsStreamAsync(ct);
        await using var dst = File.Create(path);
        var buf = new byte[81920];
        long done = 0;
        int n;
        var last = Environment.TickCount64;
        while ((n = await src.ReadAsync(buf, ct)) > 0)
        {
            await dst.WriteAsync(buf.AsMemory(0, n), ct);
            done += n;
            if (Environment.TickCount64 - last > 120)
            {
                last = Environment.TickCount64;
                progress.Report((total > 0 ? 100.0 * done / total : -1,
                    Loc.T("inst_downloading", label, (done / 1048576.0).ToString("0.0"), total > 0 ? (total / 1048576.0).ToString("0.0") : "?")));
            }
        }
    }

    static bool Sha256Matches(string file, string digest)
    {
        var want = digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : digest;
        using var s = File.OpenRead(file);
        var got = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s));
        return got.Equals(want, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>.zip with the framework; .7z with tar.exe (bsdtar), which ships with Windows 10 and later.</summary>
    static void Extract(string file, string dest)
    {
        Directory.CreateDirectory(dest);
        if (file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            ZipFile.ExtractToDirectory(file, dest, true);
            return;
        }
        var psi = new System.Diagnostics.ProcessStartInfo("tar.exe") { CreateNoWindow = true, UseShellExecute = false };
        psi.ArgumentList.Add("-xf");
        psi.ArgumentList.Add(file);
        psi.ArgumentList.Add("-C");
        psi.ArgumentList.Add(dest);
        using var p = System.Diagnostics.Process.Start(psi)!;
        p.WaitForExit();
    }
}
