using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>Progress window shown while an emulator is downloaded and unpacked.</summary>
public sealed class InstallDialog : Window
{
    readonly TextBlock _text = new() { TextWrapping = TextWrapping.Wrap };
    readonly ProgressBar _bar = new() { Minimum = 0, Maximum = 100, Height = 8, IsIndeterminate = true };
    readonly CancellationTokenSource _cts = new();

    InstallDialog(string emuName)
    {
        Title = Loc.T("inst_dl_title");
        Width = 520;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#151821"));
        _text.Text = emuName + "…";

        var cancel = new Button { Content = Loc.T("cancel"), HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 100 };
        cancel.Click += (_, _) => _cts.Cancel();

        Content = new StackPanel { Margin = new Thickness(24), Spacing = 16, Children = { _text, _bar, cancel } };
        Closing += (_, _) => _cts.Cancel();
    }

    /// <summary>
    /// Offers to download and install <paramref name="emu"/>. Returns true if it is installed afterwards.
    /// When <paramref name="ask"/> is false the confirmation is skipped (the user already pressed a button for it).
    /// </summary>
    public static async Task<bool> RunAsync(Window owner, AppConfig cfg, EmulatorDef emu, bool ask = true)
    {
        if (ask)
        {
            var yes = await ConfirmBox.Ask(owner, "EmuHub", Loc.T("inst_ask", emu.Name, SizeHint(emu)),
                Loc.T("inst_yes"), Loc.T("inst_no"));
            if (!yes) return false;
        }

        var dlg = new InstallDialog(emu.Name);
        var progress = new Progress<(double Percent, string Text)>(p =>
        {
            dlg._text.Text = p.Text;
            dlg._bar.IsIndeterminate = p.Percent < 0;
            if (p.Percent >= 0) dlg._bar.Value = p.Percent;
        });

        string? error = null;
        var work = Task.Run(async () =>
        {
            error = await EmulatorInstaller.InstallAsync(cfg, emu, progress, dlg._cts.Token);
            Avalonia.Threading.Dispatcher.UIThread.Post(dlg.Close);
        });
        await dlg.ShowDialog(owner);
        await work;

        if (error != null)
        {
            await MessageBox.Show(owner, "EmuHub", error);
            return false;
        }
        return true;
    }

    /// <summary>Rough download size to show in the question (MB).</summary>
    static string SizeHint(EmulatorDef e) => e.Core != null ? (EmulatorLauncher.FindExe(AppConfig.Load(), e) == null ? "230" : "2")
        : e.Id switch
        {
            "bsnes" or "stella" or "sameboy" or "xenia" => "5",
            "flycast" or "xemu" => "10",
            "mgba" or "ppsspp" or "melonds" or "mesen" or "azahar" => "20-50",
            "duckstation" or "rmg" => "75-90",
            _ => "25-40",
        };
}
