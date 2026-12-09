using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>Layout comum: faixa lateral roxa com o ícone e conteúdo à direita.</summary>
public abstract class WizardWindow : Window
{
    protected readonly ContentControl Body = new() { Margin = new Thickness(34, 30) };

    protected WizardWindow(string title, string heading, string tagline)
    {
        Title = title;
        Width = 760;
        Height = 470;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.Parse("#0E1118"));
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://EmuHub/Assets/icon.ico")));

        var side = new Border
        {
            Width = 250,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse("#6366F1"), 0), new GradientStop(Color.Parse("#1E1B4B"), 1) },
            },
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 14,
                Margin = new Thickness(26),
                Children =
                {
                    new Image
                    {
                        Width = 120, Height = 120, HorizontalAlignment = HorizontalAlignment.Left,
                        Source = new Bitmap(AssetLoader.Open(new Uri("avares://EmuHub/Assets/icon.png"))),
                    },
                    new TextBlock { Text = heading, FontSize = 30, FontWeight = FontWeight.Bold },
                    new TextBlock { Text = tagline, TextWrapping = TextWrapping.Wrap, Opacity = 0.8, FontSize = 14 },
                    new TextBlock { Text = "versão " + Installer.Version, Opacity = 0.5, FontSize = 12, Margin = new Thickness(0, 14, 0, 0) },
                },
            },
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(side);
        Grid.SetColumn(Body, 1);
        grid.Children.Add(Body);
        Content = grid;
    }

    protected static TextBlock Title1(string t) => new() { Text = t, FontSize = 22, FontWeight = FontWeight.Bold };

    protected static TextBlock Muted(string t) =>
        new() { Text = t, Opacity = 0.65, FontSize = 13, TextWrapping = TextWrapping.Wrap };

    protected static Button Primary(string text) => new()
    {
        Content = text, MinWidth = 130, Padding = new Thickness(20, 10),
        Background = new SolidColorBrush(Color.Parse("#6366F1")), Foreground = Brushes.White,
        FontWeight = FontWeight.Bold, CornerRadius = new CornerRadius(12),
        HorizontalContentAlignment = HorizontalAlignment.Center,
    };

    protected static Button Secondary(string text) => new()
    {
        Content = text, MinWidth = 100, Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(12),
        HorizontalContentAlignment = HorizontalAlignment.Center,
    };
}

// =================================================================== instalador
public sealed class SetupWindow : WizardWindow
{
    readonly TextBox _dir = new() { Text = Installer.DefaultDir(), CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9) };
    readonly CheckBox _desktop = new() { Content = "Criar atalho na Área de Trabalho", IsChecked = true };
    readonly CheckBox _startMenu = new() { Content = "Criar atalho no Menu Iniciar", IsChecked = true };
    readonly CheckBox _run = new() { Content = "Abrir o EmuHub ao terminar", IsChecked = true };

    public SetupWindow() : base("Instalar EmuHub", "EmuHub", "Seus consoles e jogos num lugar só, com capas e controle.")
    {
        ShowOptions();
    }

    void ShowOptions()
    {
        var browse = Secondary("Procurar…");
        browse.Click += async (_, _) =>
        {
            var r = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Pasta de instalação" });
            if (r.Count > 0 && r[0].TryGetLocalPath() is { } p)
                _dir.Text = Path.GetFileName(p.TrimEnd('\\')).Equals("EmuHub", StringComparison.OrdinalIgnoreCase) ? p : Path.Combine(p, "EmuHub");
        };

        var install = Primary("Instalar");
        install.Click += async (_, _) => await RunInstallAsync();
        var cancel = Secondary("Cancelar");
        cancel.Click += (_, _) => Close();

        var dirRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        dirRow.Children.Add(_dir);
        Grid.SetColumn(browse, 1);
        dirRow.Children.Add(browse);

        Body.Content = new DockPanel
        {
            LastChildFill = true,
            Children =
            {
                Docked(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, install } }, Avalonia.Controls.Dock.Bottom),
                new StackPanel
                {
                    Spacing = 12,
                    Children =
                    {
                        Title1("Bem-vindo ao instalador"),
                        Muted("Não precisa de administrador. Os emuladores, a biblioteca e as capas ficam em sua pasta de usuário (EmuHub) e continuam ali se você atualizar o programa."),
                        new TextBlock { Text = "Instalar em", Opacity = 0.65, FontSize = 12, Margin = new Thickness(0, 12, 0, 0) },
                        dirRow,
                        new StackPanel { Spacing = 6, Margin = new Thickness(0, 10, 0, 0), Children = { _desktop, _startMenu, _run } },
                    },
                },
            },
        };
    }

    static Control Docked(Control c, Dock d)
    {
        DockPanel.SetDock(c, d);
        return c;
    }

    async Task RunInstallAsync()
    {
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 10, CornerRadius = new CornerRadius(5) };
        var status = Muted("Preparando…");
        Body.Content = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 16,
            Children = { Title1("Instalando…"), bar, status },
        };

        var dir = _dir.Text?.Trim() ?? Installer.DefaultDir();
        var opts = new Installer.Options(dir, _desktop.IsChecked == true, _startMenu.IsChecked == true);
        var progress = new Progress<(double Percent, string Text)>(p =>
        {
            bar.Value = p.Percent;
            status.Text = p.Text;
        });

        try
        {
            await Installer.InstallAsync(opts, progress);
            ShowDone(dir);
        }
        catch (Exception ex)
        {
            var back = Secondary("Voltar");
            back.Click += (_, _) => ShowOptions();
            Body.Content = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 16,
                Children = { Title1("Não foi possível instalar"), Muted(ex.Message), back },
            };
        }
    }

    void ShowDone(string dir)
    {
        var finish = Primary("Concluir");
        finish.Click += (_, _) =>
        {
            if (_run.IsChecked == true) Installer.Launch(dir);
            Close();
        };
        Body.Content = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = "✔", FontSize = 54, Foreground = new SolidColorBrush(Color.Parse("#86EFAC")) },
                Title1("EmuHub instalado!"),
                Muted($"Instalado em:\n{dir}\n\nAbra pelo atalho e use 📚 Biblioteca para apontar suas pastas de ROMs."),
                finish,
            },
        };
    }
}

// =================================================================== desinstalador
public sealed class UninstallWindow : WizardWindow
{
    public UninstallWindow() : base("Desinstalar EmuHub", "EmuHub", "Remover o programa deste computador.")
    {
        var wipe = new CheckBox
        {
            Content = $"Apagar também biblioteca, capas, configurações e emuladores\n({AppConfig.HomeDir})",
            IsChecked = false,
        };
        var ok = Primary("Desinstalar");
        var cancel = Secondary("Cancelar");
        cancel.Click += (_, _) => Close();
        ok.Click += (_, _) =>
        {
            try { Installer.Uninstall(wipe.IsChecked == true); } catch { }
            Close();
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right,
            Children = { cancel, ok },
        };
        DockPanel.SetDock(buttons, Dock.Bottom);

        Body.Content = new DockPanel
        {
            Children =
            {
                buttons,
                new StackPanel
                {
                    Spacing = 14,
                    Children =
                    {
                        Title1("Desinstalar o EmuHub?"),
                        Muted("O programa e os atalhos serão removidos. Por padrão, suas ROMs nunca são tocadas e a pasta de dados (biblioteca, capas e emuladores) é mantida."),
                        wipe,
                    },
                },
            },
        };
    }
}
