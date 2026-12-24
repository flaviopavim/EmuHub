using System.Collections.Concurrent;
using System.Diagnostics;

namespace EmuHub.Core;

public static class EmulatorLauncher
{
    static readonly ConcurrentDictionary<string, string?> Cache = new();

    public static void ClearCache() => Cache.Clear();

    /// <summary>Path of the emulator .exe: the one set by the user or the one found in emulators\.</summary>
    public static string? FindExe(AppConfig cfg, EmulatorDef emu)
    {
        if (cfg.EmulatorPaths.TryGetValue(emu.PathKey, out var configured) && File.Exists(configured))
            return configured;

        return Cache.GetOrAdd(emu.PathKey, _ =>
        {
            var roots = new List<string> { cfg.EmulatorsRootDir };
            roots.AddRange(cfg.LibraryFolders);
            var opts = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true };
            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (var name in emu.ExeNames)
                {
                    try
                    {
                        var hit = Directory.EnumerateFiles(root, name, opts).FirstOrDefault();
                        if (hit != null) return hit;
                    }
                    catch { }
                }
            }
            return null;
        });
    }

    /// <summary>Installed and, for RetroArch emulators, with its core present.</summary>
    public static bool IsReady(AppConfig cfg, EmulatorDef emu)
    {
        var exe = FindExe(cfg, emu);
        return exe != null && (emu.Core == null ||
            File.Exists(Path.Combine(Path.GetDirectoryName(exe)!, "cores", emu.Core + "_libretro.dll")));
    }

    public static (Process? Process, string? Error) Launch(AppConfig cfg, SystemDef sys, EmulatorDef emu, Game game)
    {
        var exe = FindExe(cfg, emu);
        if (exe == null)
            return (null, Loc.T("err_emu_missing", emu.Name, emu.Url, cfg.EmulatorsRootDir));

        if (!File.Exists(game.Path))
            return (null, Loc.T("err_game_gone", game.Path));

        var coreArg = "";
        if (emu.Core != null)
        {
            var core = Path.Combine(Path.GetDirectoryName(exe)!, "cores", emu.Core + "_libretro.dll");
            if (!File.Exists(core))
                return (null, Loc.T("err_core_missing", emu.Core, core));
            coreArg = core;
        }

        var args = emu.Args
            .Replace("{fs}", cfg.Fullscreen ? emu.Fullscreen : "")
            .Replace("{core}", coreArg)
            .Replace("{rom}", game.Path)
            .Trim();

        try
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = false,
            };
            var p = Process.Start(psi);
            return p == null ? (null, Loc.T("err_start_fail")) : (p, null);
        }
        catch (Exception ex)
        {
            return (null, "Erro ao iniciar o emulador:\n" + ex.Message);
        }
    }

    /// <summary>
    /// Asks the emulator to close, so it can flush its saves. If it is still open after a few seconds
    /// (for instance, showing a confirmation the controller cannot answer), it is terminated.
    /// </summary>
    public static async Task CloseAsync(Process p)
    {
        try
        {
            if (p.HasExited) return;
            p.Refresh();
            p.CloseMainWindow();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await p.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { p.Kill(true); }
        }
        catch (Exception) { /* it closed by itself in the meantime */ }
    }

    public static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    public static void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        catch { }
    }
}
