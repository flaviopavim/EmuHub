using Avalonia;
using EmuHub.Core;

namespace EmuHub;

internal static class Program
{
    public enum RunMode { App, Setup, Uninstall }

    public static RunMode Mode { get; private set; } = RunMode.App;

    [STAThread]
    public static int Main(string[] args)
    {
        Loc.Init(AppConfig.Load().Language);
        // Headless install, handy for scripts:  EmuHub.exe --install-emulator <id>   (e.g. stella, mgba, duckstation)
        if (ArgValue(args, "--install-emulator") is { } emuId)
        {
            var cfg = AppConfig.Load();
            var emu = Catalog.Systems.SelectMany(s => s.Emulators).FirstOrDefault(e => e.Id == emuId);
            if (emu == null || !EmulatorInstaller.CanInstall(emu)) { Console.Error.WriteLine("Unknown or not installable: " + emuId); return 2; }
            var error = EmulatorInstaller.InstallAsync(cfg, emu, new Progress<(double, string)>(p => Console.WriteLine(p.Item2)), CancellationToken.None)
                .GetAwaiter().GetResult();
            Console.WriteLine(error ?? "OK");
            return error == null ? 0 : 1;
        }

        // Headless automatic setup for every console with games:  EmuHub.exe --auto-setup
        if (args.Contains("--auto-setup"))
        {
            var cfg = AppConfig.Load();
            var games = LibraryService.Load();
            var log = new Progress<(double, string)>(p => Console.WriteLine(p.Item2));
            int failed = 0;
            foreach (var emu in EmulatorSetup.Plan(cfg, games))
            {
                var error = EmulatorInstaller.InstallAsync(cfg, emu, log, CancellationToken.None).GetAwaiter().GetResult();
                Console.WriteLine(emu.Name + ": " + (error ?? "OK"));
                if (error != null) failed++;
            }
            var bios = BiosFinder.Find(cfg);
            EmulatorSetup.Configure(cfg, bios);
            foreach (var s in EmulatorSetup.MissingBios(games, bios)) Console.WriteLine("BIOS missing: " + s.Name);
            return failed == 0 ? 0 : 1;
        }

        bool silent = args.Contains("--silent");

        if (args.Contains("--uninstall"))
            Mode = RunMode.Uninstall;
        else if (Installer.PayloadLength() > 0)
        {
            // Windowless install:  EmuHub-Setup.exe --silent [--dir "folder"] [--no-desktop] [--no-startmenu]
            if (silent)
            {
                var dir = ArgValue(args, "--dir") ?? Installer.DefaultDir();
                var opts = new Installer.Options(dir, !args.Contains("--no-desktop"), !args.Contains("--no-startmenu"));
                try
                {
                    Installer.InstallAsync(opts, null).GetAwaiter().GetResult();
                    if (!args.Contains("--no-run")) Installer.Launch(dir);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.Message);
                    return 1;
                }
            }
            Mode = RunMode.Setup;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    static string? ArgValue(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect();
}
