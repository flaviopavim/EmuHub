using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>Settings for one console: ROM folder, emulator and executable path.</summary>
public sealed class SettingsWindow : Window
{
    readonly AppConfig _cfg;
    readonly SystemDef _sys;
    readonly TextBox _exeBox = new();
    readonly ComboBox _emuBox = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    readonly CheckBox _fullscreen = new() { Content = Loc.T("set_fullscreen") };

    EmulatorDef CurrentEmu => _sys.Emulators[Math.Max(_emuBox.SelectedIndex, 0)];

    public SettingsWindow(AppConfig cfg, SystemDef sys)
    {
        _cfg = cfg;
        _sys = sys;

        Title = Loc.T("set_title", sys.Name);
        Width = 720;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#151821"));

        _fullscreen.IsChecked = cfg.Fullscreen;
        _emuBox.ItemsSource = sys.Emulators.Select(e => e.Name).ToList();
        _emuBox.SelectedIndex = Array.IndexOf(sys.Emulators, cfg.EmulatorFor(sys));
        _emuBox.SelectionChanged += (_, _) => LoadExePath();
        LoadExePath();


        var browseExe = new Button { Content = Loc.T("set_browse") };
        browseExe.Click += async (_, _) =>
        {
            var r = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Loc.T("set_exe_title"),
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType(Loc.T("set_exe_type")) { Patterns = ["*.exe"] }],
            });
            if (r.Count > 0 && r[0].TryGetLocalPath() is { } p) { _exeBox.Text = p; RefreshStatus(); }
        };
        var auto = new Button { Content = Loc.T("set_auto"), Classes = { "accent" } };
        auto.Click += async (_, _) =>
        {
            var emu = CurrentEmu;
            if (!EmulatorInstaller.CanInstall(emu))
            {
                await MessageBox.Show(this, "EmuHub", Loc.T("err_no_auto", emu.Name));
                return;
            }
            // the click itself is the confirmation, so no extra question
            if (await InstallDialog.RunAsync(this, _cfg, emu, ask: false))
            {
                LoadExePath();
                RefreshStatus();
                _status.Text = Loc.T("inst_ok", emu.Name) + "\n" + _status.Text;
            }
        };
        var site = new Button { Content = Loc.T("set_site") };
        site.Click += (_, _) => EmulatorLauncher.OpenUrl(CurrentEmu.Url);

        var save = new Button { Content = Loc.T("save"), MinWidth = 100, Classes = { "accent" } };
        save.Click += (_, _) => { Save(); Close(); };
        var cancel = new Button { Content = Loc.T("cancel"), MinWidth = 100 };
        cancel.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = sys.Name, FontSize = 22, FontWeight = FontWeight.Bold },
                Label(Loc.T("set_emulator")),
                _emuBox,
                Label(Loc.T("set_exe_label")),
                Row(_exeBox, browseExe),
                _status,
                auto,
                site,
                _fullscreen,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 14, 0, 0),
                    Children = { cancel, save },
                },
            },
        };

        _exeBox.TextChanged += (_, _) => RefreshStatus();
        KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) Close(); };
    }

    static TextBlock Label(string t) =>
        new() { Text = t, Opacity = 0.65, FontSize = 12, Margin = new Thickness(0, 8, 0, 0) };

    static Grid Row(TextBox box, params Button[] buttons)
    {
        var g = new Grid { ColumnSpacing = 8 };
        g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        g.Children.Add(box);
        for (int i = 0; i < buttons.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Grid.SetColumn(buttons[i], i + 1);
            g.Children.Add(buttons[i]);
        }
        return g;
    }

    void LoadExePath()
    {
        _exeBox.Text = _cfg.EmulatorPaths.TryGetValue(CurrentEmu.PathKey, out var p) ? p : "";
        RefreshStatus();
    }

    void RefreshStatus()
    {
        var emu = CurrentEmu;
        string? exe = null;
        var typed = _exeBox.Text?.Trim();
        if (!string.IsNullOrEmpty(typed) && File.Exists(typed)) exe = typed;
        else if (string.IsNullOrEmpty(typed))
        {
            EmulatorLauncher.ClearCache();
            var saved = _cfg.EmulatorPaths.GetValueOrDefault(emu.PathKey);
            _cfg.EmulatorPaths.Remove(emu.PathKey);
            exe = EmulatorLauncher.FindExe(_cfg, emu);
            if (saved != null) _cfg.EmulatorPaths[emu.PathKey] = saved;
        }

        if (exe == null)
        {
            _status.Text = Loc.T("set_not_found");
            _status.Foreground = new SolidColorBrush(Color.Parse("#FB923C"));
            return;
        }

        _status.Text = "✔ " + exe;
        _status.Foreground = new SolidColorBrush(Color.Parse("#4ADE80"));
        if (emu.Core != null)
        {
            var core = Path.Combine(Path.GetDirectoryName(exe)!, "cores", emu.Core + "_libretro.dll");
            if (!File.Exists(core))
            {
                _status.Text += Loc.T("set_core_missing", emu.Core);
                _status.Foreground = new SolidColorBrush(Color.Parse("#FACC15"));
            }
        }
    }

    void Save()
    {

        var emu = CurrentEmu;
        _cfg.SelectedEmulator[_sys.Id] = emu.Id;

        var exe = _exeBox.Text?.Trim();
        if (!string.IsNullOrEmpty(exe) && File.Exists(exe)) _cfg.EmulatorPaths[emu.PathKey] = exe;
        else _cfg.EmulatorPaths.Remove(emu.PathKey);

        _cfg.Fullscreen = _fullscreen.IsChecked == true;
        _cfg.Save();
        _cfg.EnsureFolders();
    }
}
