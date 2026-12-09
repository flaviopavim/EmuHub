using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using EmuHub.Core;

namespace EmuHub.Views;

/// <summary>ROM folder selection and library scan.</summary>
public sealed class LibraryWindow : Window
{
    readonly AppConfig _cfg;
    readonly ObservableCollection<string> _folders = new();
    readonly ListBox _list = new() { MinHeight = 120, MaxHeight = 200 };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.9 };
    readonly ProgressBar _bar = new() { IsIndeterminate = true, IsVisible = false, Height = 6 };
    readonly TextBox _log = new() { IsReadOnly = true, AcceptsReturn = true, MinHeight = 160, MaxHeight = 220, FontSize = 12 };
    readonly Button _scan = new() { Content = Loc.T("lib_scan"), Classes = { "accent" } };
    readonly Button _close = new() { Content = Loc.T("close"), MinWidth = 100 };
    CancellationTokenSource? _cts;

    /// <summary>True if a scan finished while the window was open.</summary>
    public bool Scanned { get; private set; }

    public LibraryWindow(AppConfig cfg)
    {
        _cfg = cfg;
        Title = Loc.T("lib_title");
        Width = 780;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.Parse("#141824"));

        foreach (var f in cfg.LibraryFolders) _folders.Add(f);
        _list.ItemsSource = _folders;

        var add = new Button { Content = Loc.T("lib_add") };
        add.Click += async (_, _) =>
        {
            var r = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = Loc.T("lib_pick"),
                AllowMultiple = true,
            });
            foreach (var f in r)
                if (f.TryGetLocalPath() is { } p && !_folders.Contains(p, StringComparer.OrdinalIgnoreCase))
                    _folders.Add(p);
            Persist();
            if (r.Count > 0) await RunScanAsync();
        };

        var remove = new Button { Content = Loc.T("lib_remove") };
        remove.Click += (_, _) =>
        {
            if (_list.SelectedItem is string s) _folders.Remove(s);
            Persist();
        };

        var openDefault = new Button { Content = Loc.T("lib_open_default") };
        openDefault.Click += (_, _) => EmulatorLauncher.OpenFolder(_cfg.RomsRootDir);

        var art = new CheckBox
        {
            Content = Loc.T("lib_art"),
            IsChecked = cfg.DownloadArt,
        };
        art.IsCheckedChanged += (_, _) => { _cfg.DownloadArt = art.IsChecked == true; _cfg.Save(); };

        var auto = new CheckBox { Content = Loc.T("lib_auto"), IsChecked = cfg.AutoScan };
        auto.IsCheckedChanged += (_, _) => { _cfg.AutoScan = auto.IsChecked == true; _cfg.Save(); };

        // language picker: "" = follow the system language
        var langBox = new ComboBox { MinWidth = 200 };
        langBox.Items.Add(Loc.T("lib_language_auto"));
        foreach (var (_, name) in Loc.Languages) langBox.Items.Add(name);
        var curIdx = Array.FindIndex(Loc.Languages, l => l.Code == _cfg.Language);
        langBox.SelectedIndex = curIdx < 0 ? 0 : curIdx + 1;
        var langNote = new TextBlock { Opacity = 0.6, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        langBox.SelectionChanged += (_, _) =>
        {
            _cfg.Language = langBox.SelectedIndex <= 0 ? "" : Loc.Languages[langBox.SelectedIndex - 1].Code;
            _cfg.Save();
            langNote.Text = Loc.T("lib_language_note");
        };
        var langRow = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 12,
            Children = { new TextBlock { Text = Loc.T("lib_language"), VerticalAlignment = VerticalAlignment.Center }, langBox, langNote },
        };

        _scan.Click += async (_, _) => await RunScanAsync();
        _close.Click += (_, _) => Close();
        Closing += (_, _) => _cts?.Cancel();

        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = Loc.T("lib_heading"), FontSize = 22, FontWeight = FontWeight.Bold },
                new TextBlock
                {
                    Text = Loc.T("lib_help"),
                    TextWrapping = TextWrapping.Wrap, Opacity = 0.7,
                },
                _list,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { add, remove, openDefault } },
                new TextBlock { Text = Loc.T("lib_default", _cfg.RomsRootDir), Opacity = 0.5, FontSize = 12 },
                art,
                auto,
                langRow,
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

        _status.Text = Loc.T("lib_indexed", LibraryService.Load().Count);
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
            _status.Text = Loc.T("lib_done", r.Games.Count, r.FilesSeen, r.Reused);

            var lines = r.Games.GroupBy(g => g.SystemId)
                .Select(g => (Sys: Catalog.ById(g.Key)?.Name ?? g.Key, N: g.Count()))
                .OrderBy(x => x.Sys)
                .Select(x => $"{x.Sys}: {x.N}")
                .ToList();
            if (lines.Count == 0) lines.Add(Loc.T("lib_none"));
            if (r.Unidentified.Count > 0)
            {
                lines.Add("");
                lines.Add(Loc.T("lib_unid", r.Unidentified.Count));
                lines.AddRange(r.Unidentified.Take(25).Select(p => "  · " + p));
                if (r.Unidentified.Count > 25) lines.Add(Loc.T("lib_more", r.Unidentified.Count - 25));
            }
            _log.Text = string.Join("\n", lines);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _status.Text = Loc.T("lib_err", ex.Message); }
        finally
        {
            _bar.IsVisible = false;
            _scan.IsEnabled = true;
        }
    }

    static string Shorten(string p) => p.Length <= 90 ? p : "…" + p[^88..];
}
