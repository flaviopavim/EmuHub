using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>Configuração de um console: pasta de ROMs, emulador e caminho do executável.</summary>
public sealed class SettingsWindow : Window
{
    readonly AppConfig _cfg;
    readonly SystemDef _sys;
    readonly TextBox _exeBox = new();
    readonly ComboBox _emuBox = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    readonly CheckBox _fullscreen = new() { Content = "Iniciar jogos em tela cheia (quando o emulador aceitar)" };

    EmulatorDef CurrentEmu => _sys.Emulators[Math.Max(_emuBox.SelectedIndex, 0)];

    public SettingsWindow(AppConfig cfg, SystemDef sys)
    {
        _cfg = cfg;
        _sys = sys;

        Title = $"Configurar · {sys.Name}";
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


        var browseExe = new Button { Content = "Procurar…" };
        browseExe.Click += async (_, _) =>
        {
            var r = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Executável do emulador",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("Executável") { Patterns = ["*.exe"] }],
            });
            if (r.Count > 0 && r[0].TryGetLocalPath() is { } p) { _exeBox.Text = p; RefreshStatus(); }
        };
        var site = new Button { Content = "Baixar emulador (abre o site)" };
        site.Click += (_, _) => EmulatorLauncher.OpenUrl(CurrentEmu.Url);

        var save = new Button { Content = "Salvar", MinWidth = 100, Classes = { "accent" } };
        save.Click += (_, _) => { Save(); Close(); };
        var cancel = new Button { Content = "Cancelar", MinWidth = 100 };
        cancel.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = sys.Name, FontSize = 22, FontWeight = FontWeight.Bold },
                Label("Emulador"),
                _emuBox,
                Label("Executável do emulador (deixe vazio para procurar em emulators\\)"),
                Row(_exeBox, browseExe),
                _status,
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
            _status.Text = "✖ Executável não encontrado.";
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
                _status.Text += $"\n⚠ Falta o núcleo \"{emu.Core}\": no RetroArch use Carregar Núcleo › Baixar um Núcleo.";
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
