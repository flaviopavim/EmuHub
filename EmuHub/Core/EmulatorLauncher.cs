using System.Collections.Concurrent;
using System.Diagnostics;

namespace EmuHub.Core;

public static class EmulatorLauncher
{
    static readonly ConcurrentDictionary<string, string?> Cache = new();

    public static void ClearCache() => Cache.Clear();

    /// <summary>Caminho do .exe do emulador: o configurado pelo usuário ou o achado em emulators\.</summary>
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

    public static (Process? Process, string? Error) Launch(AppConfig cfg, SystemDef sys, EmulatorDef emu, Game game)
    {
        var exe = FindExe(cfg, emu);
        if (exe == null)
            return (null, $"Emulador \"{emu.Name}\" não encontrado.\n\nBaixe em:\n{emu.Url}\n\nDescompacte dentro de:\n{cfg.EmulatorsRootDir}\n(ou aponte o .exe em Configurar).");

        if (!File.Exists(game.Path))
            return (null, "O arquivo do jogo não existe mais:\n" + game.Path);

        var coreArg = "";
        if (emu.Core != null)
        {
            var core = Path.Combine(Path.GetDirectoryName(exe)!, "cores", emu.Core + "_libretro.dll");
            if (!File.Exists(core))
                return (null, $"Núcleo \"{emu.Core}\" não encontrado no RetroArch.\n\nAbra o RetroArch › Menu Principal › Carregar Núcleo › Baixar um Núcleo, e instale \"{emu.Core}\".\n\nEsperado em:\n{core}");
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
            return p == null ? (null, "Não foi possível iniciar o emulador.") : (p, null);
        }
        catch (Exception ex)
        {
            return (null, "Erro ao iniciar o emulador:\n" + ex.Message);
        }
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
