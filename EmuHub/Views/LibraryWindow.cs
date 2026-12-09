using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>Escolha das pastas de ROMs e varredura da biblioteca.</summary>
public sealed class LibraryWindow : Window
{
    readonly AppConfig _cfg;
    readonly ObservableCollection<string> _folders = new();
    readonly ListBox _list = new() { MinHeight = 120, MaxHeight = 200 };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.9 };
    readonly ProgressBar _bar = new() { IsIndeterminate = true, IsVisible = false, Height = 6 };
    readonly TextBox _log = new() { IsReadOnly = true, AcceptsReturn = true, MinHeight = 160, MaxHeight = 220, FontSize = 12 };
    readonly Button _scan = new() { Content = "🔍  Varrer agora", Classes = { "accent" } };
    readonly Button _close = new() { Content = "Fechar", MinWidth = 100 };
    CancellationTokenSource? _cts;

    /// <summary>Verdadeiro se uma varredura terminou enquanto a janela esteve aberta.</summary>
    public bool Scanned { get; private set; }

    public LibraryWindow(AppConfig cfg)
    {
        _cfg = cfg;
        Title = "Biblioteca de ROMs";
        Width = 780;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#141824"));

        foreach (var f in cfg.LibraryFolders) _folders.Add(f);
        _list.ItemsSource = _folders;

        var add = new Button { Content = "＋  Adicionar pasta…" };
        add.Click += async (_, _) =>
        {
            var r = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Escolha uma pasta com ROMs (as subpastas também serão varridas)",
                AllowMultiple = true,
            });
            foreach (var f in r)
                if (f.TryGetLocalPath() is { } p && !_folders.Contains(p, StringComparer.OrdinalIgnoreCase))
                    _folders.Add(p);
            Persist();
            if (r.Count > 0) await RunScanAsync();
        };

        var remove = new Button { Content = "Remover selecionada" };
        remove.Click += (_, _) =>
        {
            if (_list.SelectedItem is string s) _folders.Remove(s);
            Persist();
        };

        var openDefault = new Button { Content = "Abrir pasta padrão" };
        openDefault.Click += (_, _) => EmulatorLauncher.OpenFolder(_cfg.RomsRootDir);

        var art = new CheckBox
        {
            Content = "Baixar capas e imagens dos jogos da internet (libretro-thumbnails, só o nome do arquivo é enviado)",
            IsChecked = cfg.DownloadArt,
        };
        art.IsCheckedChanged += (_, _) => { _cfg.DownloadArt = art.IsChecked == true; _cfg.Save(); };

        var auto = new CheckBox { Content = "Atualizar a biblioteca ao abrir o programa", IsChecked = cfg.AutoScan };
        auto.IsCheckedChanged += (_, _) => { _cfg.AutoScan = auto.IsChecked == true; _cfg.Save(); };

        _scan.Click += async (_, _) => await RunScanAsync();
        _close.Click += (_, _) => Close();
        Closing += (_, _) => _cts?.Cancel();

        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "📚  Biblioteca", FontSize = 22, FontWeight = FontWeight.Bold },
                new TextBlock
                {
                    Text = "Aponte pastas com suas ROMs. O programa varre todas as subpastas e descobre o console de cada arquivo pelo conteúdo, pela extensão ou pelo nome da pasta.",
                    TextWrapping = TextWrapping.Wrap, Opacity = 0.7,
                },
                _list,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { add, remove, openDefault } },
                new TextBlock { Text = $"Pasta padrão (sempre varrida):  {_cfg.RomsRootDir}", Opacity = 0.5, FontSize = 12 },
                art,
                auto,
                _bar,
                _status,
                _log,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 10, 0, 0), Children = { _close, _scan },
                },
            },
        };

        _status.Text = $"{LibraryService.Load().Count} jogos no índice.";
    }

    void Persist()
    {
        _cfg.LibraryFolders = _folders.ToList();
        _cfg.Save();
    }

    async Task RunScanAsync()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        _scan.IsEnabled = false;
        _bar.IsVisible = true;
        _log.Text = "";
        var progress = new Progress<ScanProgress>(p =>
            _status.Text = $"Varrendo…  {p.Files} arquivos verificados · {p.Found} jogos encontrados\n{Shorten(p.Current)}");

        try
        {
            var r = await LibraryService.ScanAsync(_cfg, progress, ct);
            Scanned = true;
            _status.Text = $"✔ {r.Games.Count} jogos indexados ({r.FilesSeen} arquivos verificados, {r.Reused} já conhecidos).";

            var lines = r.Games.GroupBy(g => g.SystemId)
                .Select(g => (Sys: Catalog.ById(g.Key)?.Name ?? g.Key, N: g.Count()))
                .OrderBy(x => x.Sys)
                .Select(x => $"{x.Sys}: {x.N}")
                .ToList();
            if (lines.Count == 0) lines.Add("Nenhum jogo encontrado nas pastas.");
            if (r.Unidentified.Count > 0)
            {
                lines.Add("");
                lines.Add($"{r.Unidentified.Count} arquivo(s) sem console identificado (dica: ponha em uma pasta com o nome do console, ex.: \"PS2\" ou \"Saturn\"):");
                lines.AddRange(r.Unidentified.Take(25).Select(p => "  · " + p));
                if (r.Unidentified.Count > 25) lines.Add($"  … e mais {r.Unidentified.Count - 25}");
            }
            _log.Text = string.Join("\n", lines);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _status.Text = "Erro na varredura: " + ex.Message; }
        finally
        {
            _bar.IsVisible = false;
            _scan.IsEnabled = true;
        }
    }

    static string Shorten(string p) => p.Length <= 90 ? p : "…" + p[^88..];
}
