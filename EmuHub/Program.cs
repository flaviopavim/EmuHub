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
        bool silent = args.Contains("--silent");

        if (args.Contains("--uninstall"))
            Mode = RunMode.Uninstall;
        else if (Installer.PayloadLength() > 0)
        {
            // Instalação sem janela:  EmuHub-Setup.exe --silent [--dir "pasta"] [--no-desktop] [--no-startmenu]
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
