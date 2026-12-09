using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EmuHub.Views;

namespace EmuHub;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = Program.Mode switch
            {
                Program.RunMode.Setup => new SetupWindow(),
                Program.RunMode.Uninstall => new UninstallWindow(),
                _ => new MainWindow(),
            };
        base.OnFrameworkInitializationCompleted();
    }
}
