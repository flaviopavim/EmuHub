using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using EmuHub.Core;

namespace EmuHub.Views;

public partial class MainWindow : Window
{
    enum Page { Systems, Games }

    // item sizes (must match the XAML)

    static readonly string[] Tints =
        ["#4F46E5", "#0891B2", "#DB2777", "#16A34A", "#D97706", "#7C3AED", "#DC2626", "#0D9488"];

    readonly AppConfig _cfg = AppConfig.Load();
    readonly Gamepad _pad = new();
    readonly ObservableCollection<SystemVM> _systems = new();
    readonly ObservableCollection<GameVM> _games = new();

    List<Game> _all = new();
    Dictionary<string, List<Game>> _bySystem = new();
    Page _page = Page.Systems;
    int _selSys = -1, _selGame = -1;
    bool _running, _suppressSearch, _prefetched;
    System.Diagnostics.Process? _game;
    readonly List<MontageColumn> _montage = new();
    readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    DispatcherTimer? _anim;
    double _lastT;
    ScaleTransform? _kenBurns;
    CancellationTokenSource? _heroCts, _scanCts;

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();

        SystemsRepeater.ItemsSource = _systems;
        GamesRepeater.ItemsSource = _games;
        OnlyWithGames.IsChecked = _cfg.OnlyWithGames;

        // ---- mouse ----
        SystemsRepeater.Tapped += (_, e) =>
        {
            if (FindVm<SystemVM>(e.Source) is { } vm)
            {
                SelectSystem(_systems.IndexOf(vm));
                OpenSystem();
            }
        };
        GamesRepeater.Tapped += (_, e) =>
        {
            if (FindVm<GameVM>(e.Source) is { } vm) SelectGame(_games.IndexOf(vm));
        };
        GamesRepeater.DoubleTapped += async (_, e) =>
        {
            if (FindVm<GameVM>(e.Source) is { } vm)
            {
                SelectGame(_games.IndexOf(vm));
                await LaunchSelectedAsync();
            }
        };
        PlayBtn.Click += async (_, _) => await LaunchSelectedAsync();
        BackBtn.Click += (_, _) => ShowPage(Page.Systems);
        LibraryBtn.Click += async (_, _) => await OpenLibraryAsync();
        OnboardAdd.Click += async (_, _) => await OpenLibraryAsync();
        SettingsBtn.Click += async (_, _) => await OpenSettingsAsync();
        SystemsScroll.SizeChanged += (_, _) => RelayoutSystems();
        SetupBtn.Click += async (_, _) => await AutoSetupAsync();
        SurpriseBtn.Click +=async (_, _) => await SurpriseAsync();
        FullBtn.Click += (_, _) => ToggleFullscreen();
        ExitBtn.Click += (_, _) => Close();
        OnlyWithGames.IsCheckedChanged += (_, _) =>
        {
            _cfg.OnlyWithGames = OnlyWithGames.IsChecked == true;
            _cfg.Save();
            RebuildSystems();
        };
        SearchBox.TextChanged += (_, _) =>
        {
            if (_suppressSearch) return;
            if (_page == Page.Systems) RebuildSystems(); else BuildGames();
        };

        // ---- keyboard and controller ----
        AddHandler(KeyDownEvent, OnKeyTunnel, RoutingStrategies.Tunnel);
        _pad.Action += a => Dispatcher.UIThread.Post(() => OnNav(a));
        _pad.QuitRequested += () => { if (_game is { } p) _ = EmulatorLauncher.CloseAsync(p); };
        _pad.ConnectedChanged += _ => Dispatcher.UIThread.Post(UpdateStatus);

        Opened += async (_, _) =>
        {
            _cfg.EnsureFolders();
            _all = LibraryService.Load();
            ShowPage(Page.Systems);
            StartAnimations();
            _ = BuildMontageAsync(); // uses the covers already in the cache

            // first run without an index, or automatic refresh: scans in the background
            if (_cfg.AutoScan || _all.Count == 0) await RescanAsync();
            _ = PrefetchCoversAsync();
            await OfferSetupAsync();
        };
        Closed += (_, _) => { _pad.Dispose(); _scanCts?.Cancel(); _anim?.Stop(); };
    }


    /// <summary>Sets the static texts of the main window in the current UI language.</summary>
    void ApplyLanguage()
    {
        SurpriseBtn.Content = Loc.T("btn_surprise");
        OnlyWithGames.Content = Loc.T("chk_only");
        LibraryBtn.Content = Loc.T("btn_library");
        SettingsBtn.Content = Loc.T("btn_console");
        SetupBtn.Content = Loc.T("btn_setup");
        ExitBtn.Content = Loc.T("btn_exit");
        ToolTip.SetTip(FullBtn, Loc.T("tip_fullscreen"));
        BackBtn.Content = Loc.T("btn_back");
        PlayBtn.Content = Loc.T("btn_play");
        SearchBox.Watermark = Loc.T("search_console");
        OnboardTitle.Text = Loc.T("onboard_title");
        OnboardText.Text = Loc.T("onboard_text");
        OnboardAdd.Content = Loc.T("onboard_add");
    }

    // =============================================================== animations
    sealed class MontageColumn
    {
        public required TranslateTransform Shift { get; init; }
        public required double Period { get; init; }
        public required double Speed { get; init; }   // px/s (negativo = desce)
        public double Offset { get; set; }
    }

    void StartAnimations()
    {
        Aurora.Background = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Colors.Magenta, 0), new GradientStop(Colors.Cyan, 0.5), new GradientStop(Colors.Orange, 1) },
        };
        _kenBurns = new ScaleTransform(1.08, 1.08);
        HeroBackdrop.RenderTransform = _kenBurns;

        _anim = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _anim.Tick += (_, _) =>
        {
            double t = _clock.Elapsed.TotalSeconds, dt = Math.Min(0.1, t - _lastT);
            _lastT = t;
            if (_running) return; // while playing, do not spend CPU on the background

            foreach (var c in _montage)
            {
                c.Offset = (c.Offset + c.Speed * dt) % c.Period;
                if (c.Offset < 0) c.Offset += c.Period;
                c.Shift.Y = -c.Offset;
            }

            // slow zoom on the banner ("Ken Burns" effect) and a light streak running along the top
            if (_kenBurns != null && GamesPage.IsVisible)
            {
                double s = 1.10 + 0.05 * Math.Sin(t * 0.22);
                _kenBurns.ScaleX = _kenBurns.ScaleY = s;
            }
            // aurora: three hues that slowly travel around the color wheel
            if (Aurora.Background is LinearGradientBrush aur)
            {
                aur.GradientStops[0].Color = new HsvColor(1, (t * 6) % 360, 0.85, 0.95).ToRgb();
                aur.GradientStops[1].Color = new HsvColor(1, (t * 6 + 120) % 360, 0.85, 0.9).ToRgb();
                aur.GradientStops[2].Color = new HsvColor(1, (t * 6 + 240) % 360, 0.85, 0.95).ToRgb();
            }
            if (GlowBar.Background is LinearGradientBrush glow && glow.GradientStops.Count > 1)
                glow.GradientStops[1].Offset = 0.5 + 0.45 * Math.Sin(t * 0.7);
        };
        _anim.Start();
    }

    /// <summary>Cascading entrance of the cards.</summary>
    static async Task StaggerAsync(List<SystemVM> items)
    {
        await Task.Delay(60);
        foreach (var vm in items)
        {
            vm.Entering = false;
            await Task.Delay(45);
        }
    }

    async void FadeIn(Control page)
    {
        page.Opacity = 0;
        page.IsVisible = true;
        await Task.Delay(30);
        page.Opacity = 1;
    }

    // =============================================================== background montage
    /// <summary>Builds the tilted cover mosaic that scrolls slowly behind the interface.</summary>
    async Task BuildMontageAsync()
    {
        var files = new List<string>();
        try
        {
            if (Directory.Exists(ArtService.CacheDir))
                files = Directory.EnumerateFiles(ArtService.CacheDir, "*.png", SearchOption.AllDirectories)
                    .Where(p => p.Contains(Path.DirectorySeparatorChar + "Boxart" + Path.DirectorySeparatorChar))
                    .ToList();
        }
        catch { }

        var rng = new Random();
        var pick = files.OrderBy(_ => rng.Next()).Take(44).ToList();
        var bitmaps = new List<Bitmap>();
        foreach (var chunk in pick.Chunk(8))
        {
            var loaded = await Task.WhenAll(chunk.Select(p => Img.LoadAsync(p, 210)));
            bitmaps.AddRange(loaded.Where(b => b != null)!);
        }

        // few covers: fill in with colored console cards
        var items = new List<Func<Control>>();
        foreach (var b in bitmaps) items.Add(() => CoverTile(b));
        var colors = Catalog.Systems.OrderBy(_ => rng.Next()).Take(14).ToList();
        if (bitmaps.Count < 14)
            foreach (var s in colors) items.Add(() => ColorTile(s));
        if (items.Count == 0) return;
        items = items.OrderBy(_ => rng.Next()).ToList();

        MontageCols.Children.Clear();
        _montage.Clear();

        const int cols = 12, perColumn = 7;
        const double pitch = 226; // item height + spacing
        for (int c = 0; c < cols; c++)
        {
            var shift = new TranslateTransform();
            var stack = new StackPanel { Spacing = 16, Margin = new Thickness(9, 0), RenderTransform = shift };
            var sequence = Enumerable.Range(0, perColumn).Select(i => items[(c * 3 + i * 5) % items.Count]).ToList();
            foreach (var make in sequence.Concat(sequence)) stack.Children.Add(make()); // 2x so the loop wraps seamlessly
            MontageCols.Children.Add(new Canvas { Width = 168, Height = 1500, ClipToBounds = false, Children = { stack } });

            _montage.Add(new MontageColumn
            {
                Shift = shift,
                Period = pitch * perColumn,
                Speed = (c % 2 == 0 ? 1 : -1) * (14 + (c * 7 % 13)),
                Offset = rng.NextDouble() * pitch * perColumn,
            });
        }
        MontageHost.Opacity = 0.5;
    }

    static Control CoverTile(Bitmap bmp) => new Border
    {
        Width = 150, Height = 210, CornerRadius = new CornerRadius(12), ClipToBounds = true,
        Background = new SolidColorBrush(Color.Parse("#151926")),
        Child = new Image { Source = bmp, Stretch = Stretch.UniformToFill },
    };

    static Control ColorTile(SystemDef s) => new Border
    {
        Width = 150, Height = 210, CornerRadius = new CornerRadius(12), ClipToBounds = true,
        Background = Img.Gradient(s.Color, 0.45),
        Child = new TextBlock
        {
            Text = s.Name, FontSize = 18, FontWeight = FontWeight.Bold, Opacity = 0.75, TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Margin = new Thickness(12),
        },
    };

    /// <summary>Downloads a few covers per console in the background for the montage and the card mosaics.</summary>
    async Task PrefetchCoversAsync()
    {
        if (_prefetched || !_cfg.DownloadArt || _all.Count == 0) return;
        _prefetched = true;

        var rng = new Random();
        var sample = _all.GroupBy(g => g.SystemId)
            .SelectMany(g => g.OrderBy(_ => rng.Next()).Take(5))
            .OrderBy(_ => rng.Next()).Take(60).ToList();

        await Task.WhenAll(sample.Select(g => ArtService.GetAsync(g, ArtKind.Boxart, true)));
        await BuildMontageAsync();
        RebuildSystems(); // refreshes the cover mosaics on the cards
    }

    // =============================================================== library
    async Task RescanAsync()
    {
        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();
        var ct = _scanCts.Token;

        Status(Loc.T("status_updating"));
        EmulatorLauncher.ClearCache();
        try
        {
            var progress = new Progress<ScanProgress>(p => Status(Loc.T("status_scanning", p.Files, p.Found)));
            var r = await LibraryService.ScanAsync(_cfg, progress, ct);
            _all = r.Games;
            RebuildSystems();
            if (_page == Page.Games) BuildGames();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Status(Loc.T("status_scan_fail", ex.Message)); return; }
        UpdateStatus();
    }

    void RebuildSystems(bool animate = false)
    {
        _bySystem = _all.GroupBy(g => g.SystemId).ToDictionary(g => g.Key, g => g.ToList());
        var keepId = _selSys >= 0 && _selSys < _systems.Count ? _systems[_selSys].Def.Id : null;
        bool only = OnlyWithGames.IsChecked == true && _all.Count > 0;
        var q = _page == Page.Systems ? SearchBox.Text?.Trim() ?? "" : "";

        _systems.Clear();
        foreach (var s in Catalog.Systems)
        {
            int n = _bySystem.TryGetValue(s.Id, out var l) ? l.Count : 0;
            if (only && n == 0) continue;
            if (q.Length > 0 && !s.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
            bool ready = EmulatorLauncher.IsReady(_cfg, _cfg.EmulatorFor(s));
            var vm = new SystemVM(s, n, ready, animate);
            _systems.Add(vm);
            _ = vm.LoadIconAsync(_cfg.DownloadArt);
            if (n > 0) _ = vm.LoadCollageAsync(l!, _cfg.DownloadArt);
        }

        _selSys = -1;
        int idx = keepId == null ? 0 : Math.Max(0, _systems.ToList().FindIndex(v => v.Def.Id == keepId));
        if (_systems.Count > 0) SelectSystem(idx);

        if (animate) _ = StaggerAsync(_systems.ToList());

        bool empty = _all.Count == 0;
        OnboardPanel.IsVisible = empty;
        SystemsScroll.IsVisible = !empty;
        if (_page == Page.Systems)
            Crumb.Text = empty ? Loc.T("crumb_welcome") : Loc.T("crumb_stats", _all.Count, _bySystem.Count);
        RelayoutSystems();
        UpdateStatus();
    }

    void BuildGames()
    {
        _games.Clear();
        _selGame = -1;
        if (_selSys < 0 || _selSys >= _systems.Count) return;

        var sys = _systems[_selSys];
        var all = _bySystem.TryGetValue(sys.Def.Id, out var l) ? l : new List<Game>();
        var q = SearchBox.Text?.Trim() ?? "";
        var shown = q.Length == 0 ? all : all.Where(g => g.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var g in shown)
            _games.Add(new GameVM(g, Tints[StableHash(g.Name) % Tints.Length], _cfg));

        EmptyPanel.IsVisible = _games.Count == 0;
        GamesScroll.IsVisible = _games.Count > 0;
        if (_games.Count == 0)
        {
            EmptyText.Text = all.Count == 0
                ? $"Nenhum jogo de {sys.Name} na biblioteca.\n\nUse 📚 Biblioteca para adicionar uma pasta com as ROMs."
                : Loc.T("empty_no_match");
            ClearHero(sys);
        }
        else
        {
            SelectGame(0);
            GamesScroll.Offset = default;
        }
        Crumb.Text = Loc.T("crumb_system", sys.Name, shown.Count);
    }

    static int StableHash(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (var c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }

    // =============================================================== selection
    void SelectSystem(int i)
    {
        if (_systems.Count == 0) return;
        i = Math.Clamp(i, 0, _systems.Count - 1);
        if (_selSys >= 0 && _selSys < _systems.Count) _systems[_selSys].IsSelected = false;
        _selSys = i;
        _systems[i].IsSelected = true;
        EnsureVisible(SystemsScroll, i / SystemCols(), _sysRowH, SystemsRepeater.Margin.Top, SystemsRepeater.Margin.Bottom);
    }

    // =============================================================== responsive layout
    int _sysCols = 1;
    double _sysRowH = 200;

    /// <summary>Picks columns/size so the consoles fill the whole screen, all the same size.</summary>
    void RelayoutSystems()
    {
        var m = SystemsRepeater.Margin;
        double w = SystemsScroll.Bounds.Width - m.Left - m.Right;
        double h = SystemsScroll.Bounds.Height - m.Top - m.Bottom;
        int n = _systems.Count;
        if (w <= 0 || h <= 0 || n == 0) return;

        // each cell already includes a 7px margin on each side of the card (14px between cards)
        const double minW = 210, minH = 190, target = 1.15;
        int best = 1;
        double bestScore = double.MaxValue;
        for (int cols = 1; cols <= n; cols++)
        {
            int rows = (n + cols - 1) / cols;
            double cw = w / cols, ch = h / rows;
            if (cw < minW) break;
            double score = Math.Abs(Math.Log(cw / Math.Max(ch, minH) / target)) + 0.15 * (cols * rows - n);
            if (ch < minH) score += 0.6; // does not fit without scrolling
            if (score < bestScore) { bestScore = score; best = cols; }
        }

        int r = (n + best - 1) / best;
        _sysCols = best;
        SystemsRepeater.Width = w;
        SystemsRepeater.Height = Math.Max(h, r * minH);
        _sysRowH = SystemsRepeater.Height / r;
        SystemsRepeater.ItemsPanel = new FuncTemplate<Panel?>(() => new UniformGrid { Columns = best, Rows = r });
    }


    // =============================================================== play directly
    /// <summary>Opens the game's console and selects it (and starts it if requested).</summary>
    async Task PlayGameAsync(Game g, bool launch)
    {
        if (_running) return;
        int idx = _systems.ToList().FindIndex(s => s.Def.Id == g.SystemId);
        if (idx < 0) { SearchBox.Text = ""; RebuildSystems(); idx = _systems.ToList().FindIndex(s => s.Def.Id == g.SystemId); }
        if (idx < 0) return;
        SelectSystem(idx);
        OpenSystem();
        int gi = _games.ToList().FindIndex(v => v.Game.Path == g.Path);
        if (gi >= 0) SelectGame(gi);
        if (launch) await LaunchSelectedAsync();
    }

    async Task SurpriseAsync()
    {
        if (_all.Count == 0) return;
        var rng = new Random();
        var ready = _all.Where(g => Catalog.Systems.FirstOrDefault(s => s.Id == g.SystemId) is { } s
                                    && EmulatorLauncher.IsReady(_cfg, _cfg.EmulatorFor(s))).ToList();
        if (ready.Count == 0) { await MessageBox.Show(this, "EmuHub", Loc.T("msg_none_ready")); return; }
        await PlayGameAsync(ready[rng.Next(ready.Count)], launch: true);
    }

    void ToggleFullscreen() =>
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;

    void SelectGame(int i)
    {
        if (_games.Count == 0) return;
        i = Math.Clamp(i, 0, _games.Count - 1);
        if (_selGame >= 0 && _selGame < _games.Count) _games[_selGame].IsSelected = false;
        _selGame = i;
        _games[i].IsSelected = true;
        EnsureVisible(GamesScroll, i / GameCols(), GameRowH(), GamesRepeater.Margin.Top, GamesRepeater.Margin.Bottom);
        _ = RefreshHeroAsync(_games[i]);
    }

    int SystemCols() => Math.Max(1, _sysCols);

    const double GapG = 14, MinTileW = 190, TileAspect = 262.0 / 190;
    double GameW() => GamesRepeater.Bounds.Width > 0 ? GamesRepeater.Bounds.Width : Bounds.Width - 40;
    int GameCols() => Math.Max(1, (int)((GameW() + GapG) / (MinTileW + GapG)));
    double GameRowH() { int c = GameCols(); return (GameW() - (c - 1) * GapG) / c * TileAspect + GapG; }

    static void EnsureVisible(ScrollViewer sv, int row, double rowH, double topPad = 0, double bottomPad = 0)
    {
        double top = topPad + row * rowH, bottom = top + rowH + bottomPad;
        double vh = sv.Viewport.Height;
        if (vh <= 0) return;
        var off = sv.Offset;
        if (top - 10 < off.Y) sv.Offset = new Vector(off.X, row == 0 ? 0 : Math.Max(0, top - 10));
        else if (bottom > off.Y + vh) sv.Offset = new Vector(off.X, bottom - vh);
    }

    // =============================================================== pages
    void ShowPage(Page p)
    {
        _page = p;
        var show = p == Page.Systems ? SystemsPage : GamesPage;
        var hide = p == Page.Systems ? GamesPage : SystemsPage;
        hide.IsVisible = false;
        hide.Opacity = 0;
        FadeIn(show);
        BackBtn.IsVisible = true;

        _suppressSearch = true;
        SearchBox.Text = "";
        _suppressSearch = false;

        if (p == Page.Systems)
        {
            Crumb.Text = Loc.T("crumb_home");
            SearchBox.Watermark = Loc.T("search_console");
            HintText.Text = Loc.T("hint_systems");
            RebuildSystems(animate: true);
        }
        else
        {
            SearchBox.Watermark = Loc.T("search_game");
            HintText.Text = Loc.T("hint_games");
        }
    }

    void OpenSystem()
    {
        if (_selSys < 0 || _selSys >= _systems.Count) return;
        ShowPage(Page.Games);
        BuildGames();
    }

    // =============================================================== banner
    void ClearHero(SystemVM sys)
    {
        _heroCts?.Cancel();
        HeroBackdrop.Source = null;
        HeroBackdrop.Opacity = 0;
        HeroColor.Background = Img.Gradient(sys.Def.Color, 0.28);
        HeroSystem.Text = sys.Name;
        HeroExt.Text = "";
        HeroTitle.Text = sys.Name;
        HeroSub.Text = "";
    }

    async Task RefreshHeroAsync(GameVM g)
    {
        if (_selSys < 0 || _selSys >= _systems.Count) return;
        var sys = _systems[_selSys];

        _heroCts?.Cancel();
        var cts = _heroCts = new CancellationTokenSource();
        var ct = cts.Token;

        HeroColor.Background = Img.Gradient(sys.Def.Color, 0.28);
        HeroSystem.Text = sys.Name;
        HeroExt.Text = g.Ext;
        HeroTitle.Text = g.Name;
        HeroSub.Text = g.Game.Path;
        HeroBackdrop.Source = null;
        HeroBackdrop.Opacity = 0;

        try
        {
            await Task.Delay(180, ct); // wait until the user stops navigating before downloading

            var path = await ArtService.GetAsync(g.Game, ArtKind.Snap, _cfg.DownloadArt)
                       ?? await ArtService.GetAsync(g.Game, ArtKind.Title, _cfg.DownloadArt);
            if (path == null || ct.IsCancellationRequested) return;
            var bmp = await Img.LoadAsync(path, 1000);
            if (!ct.IsCancellationRequested) { HeroBackdrop.Source = bmp; HeroBackdrop.Opacity = bmp == null ? 0 : 0.6; }
        }
        catch (OperationCanceledException) { }
    }

    // =============================================================== keyboard / controller
    void OnKeyTunnel(object? sender, KeyEventArgs e)
    {
        if (OwnedWindows.Count > 0) return;

        if (SearchBox.IsKeyboardFocusWithin)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    SearchBox.Text = "";
                    Focus();
                    e.Handled = true;
                    break;
                case Key.Enter:
                case Key.Down:
                    Focus();
                    e.Handled = true;
                    break;
            }
            return;
        }

        if (e.Key == Key.F11)
        {
            ToggleFullscreen();
            e.Handled = true;
            return;
        }

        if ((e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control)) || e.Key == Key.OemQuestion)
        {
            SearchBox.Focus();
            e.Handled = true;
            return;
        }

        NavAction? a = e.Key switch
        {
            Key.Up => NavAction.Up,
            Key.Down => NavAction.Down,
            Key.Left => NavAction.Left,
            Key.Right => NavAction.Right,
            Key.Enter => NavAction.Accept,
            Key.Escape or Key.Back => NavAction.Back,
            Key.F2 => NavAction.Menu,
            Key.F11 => null,
            Key.PageUp => NavAction.PageUp,
            Key.PageDown => NavAction.PageDown,
            _ => null,
        };
        if (a is { } act)
        {
            OnNav(act);
            e.Handled = true;
        }
    }

    void OnNav(NavAction a)
    {
        if (_running) return;

        if (OwnedWindows.Count > 0)
        {
            var w = OwnedWindows[0];
            if (a == NavAction.Back || (a == NavAction.Accept && w is MessageBox)) w.Close();
            return;
        }
        if (!IsActive) return;

        if (a == NavAction.Menu)
        {
            _ = OpenSettingsAsync();
            return;
        }

        if (_page == Page.Systems)
        {
            int cols = SystemCols();
            switch (a)
            {
                case NavAction.Left: SelectSystem(_selSys - 1); break;
                case NavAction.Right: SelectSystem(_selSys + 1); break;
                case NavAction.Up: if (_selSys - cols >= 0) SelectSystem(_selSys - cols); break;
                case NavAction.Down: SelectSystem(Math.Min(_selSys + cols, _systems.Count - 1)); break;
                case NavAction.PageUp: SelectSystem(_selSys - cols * 2); break;
                case NavAction.PageDown: SelectSystem(_selSys + cols * 2); break;
                case NavAction.Accept: OpenSystem(); break;
                case NavAction.Back:
                    if (!string.IsNullOrEmpty(SearchBox.Text)) SearchBox.Text = "";
                    break;
            }
        }
        else
        {
            int cols = GameCols();
            switch (a)
            {
                case NavAction.Left: SelectGame(_selGame - 1); break;
                case NavAction.Right: SelectGame(_selGame + 1); break;
                case NavAction.Up: if (_selGame - cols >= 0) SelectGame(_selGame - cols); break;
                case NavAction.Down: SelectGame(Math.Min(_selGame + cols, _games.Count - 1)); break;
                case NavAction.PageUp: SelectGame(_selGame - cols * 3); break;
                case NavAction.PageDown: SelectGame(_selGame + cols * 3); break;
                case NavAction.Accept: _ = LaunchSelectedAsync(); break;
                case NavAction.Back: ShowPage(Page.Systems); break;
            }
        }
    }

    static T? FindVm<T>(object? source) where T : class
    {
        var c = source as StyledElement;
        while (c != null)
        {
            if (c.DataContext is T t) return t;
            c = c.Parent;
        }
        return null;
    }

    // =============================================================== play
    async Task LaunchSelectedAsync()
    {
        if (_running) return;
        if (_selSys < 0 || _selGame < 0 || _selGame >= _games.Count) return;

        var sys = _systems[_selSys];
        var game = _games[_selGame];
        var emu = _cfg.EmulatorFor(sys.Def);

        // Emulator not installed: offer to download and install it automatically.
        if (!EmulatorLauncher.IsReady(_cfg, emu))
        {
            var installable = EmulatorInstaller.CanInstall(emu)
                ? emu
                : sys.Def.Emulators.FirstOrDefault(EmulatorInstaller.CanInstall);
            if (installable != null && await InstallDialog.RunAsync(this, _cfg, installable))
            {
                emu = installable;
                RebuildSystems(); // "emulator missing" badges
            }
        }

        var (proc, error) = EmulatorLauncher.Launch(_cfg, sys.Def, emu, game.Game);
        if (proc == null)
        {
            Status(Loc.T("status_cant_start"));
            await MessageBox.Show(this, "EmuHub", error ?? Loc.T("err_unknown"));
            return;
        }

        _running = true;
        _pad.Enabled = false; // the controller now belongs to the emulator
        Status(Loc.T("status_playing", game.Name, emu.Name) + "  ·  " + Loc.T("quit_hint"));
        _game = proc;
        try { await Task.Run(proc.WaitForExit); } catch { }
        _game = null;
        _running = false;
        _pad.Enabled = true;
        Activate();
        UpdateStatus();
    }

    // =============================================================== dialogs
    async Task OpenSettingsAsync()
    {
        if (_running || _selSys < 0 || _selSys >= _systems.Count) return;
        var sysId = _systems[_selSys].Def.Id;
        await new SettingsWindow(_cfg, _systems[_selSys].Def).ShowDialog(this);
        EmulatorLauncher.ClearCache();
        RebuildSystems();
        int i = _systems.ToList().FindIndex(s => s.Def.Id == sysId);
        if (i >= 0) SelectSystem(i);
        if (_page == Page.Games) BuildGames();
    }

    async Task OpenLibraryAsync()
    {
        if (_running) return;
        _scanCts?.Cancel();
        var win = new LibraryWindow(_cfg);
        await win.ShowDialog(this);
        _all = LibraryService.Load();
        RebuildSystems();
        if (_page == Page.Games) BuildGames();
        await OfferSetupAsync();
    }

    // =============================================================== automatic setup
    /// <summary>Offers the automatic setup once, the first time there are games that cannot be played.</summary>
    async Task OfferSetupAsync()
    {
        if (_cfg.SetupOffered || _running || OwnedWindows.Count > 0 || EmulatorSetup.Plan(_cfg, _all).Count == 0) return;
        _cfg.SetupOffered = true;
        _cfg.Save();
        await AutoSetupAsync();
    }

    /// <summary>Installs the missing emulators, places the BIOS files and configures everything.</summary>
    async Task AutoSetupAsync()
    {
        if (_running || OwnedWindows.Count > 0) return;
        if (_all.Count == 0) { await OpenLibraryAsync(); return; }

        var plan = EmulatorSetup.Plan(_cfg, _all);
        if (plan.Count > 0)
        {
            var names = string.Join("\n", plan.Select(e => "  •  " + e.Name));
            if (!await ConfirmBox.Ask(this, "EmuHub", Loc.T("setup_ask", names), Loc.T("inst_yes"), Loc.T("inst_no"))) return;
        }

        var (errors, missing) = await InstallDialog.SetupAsync(this, _cfg, plan, _all);
        RebuildSystems();
        if (_page == Page.Games) BuildGames();

        var report = new List<string> { Loc.T(errors.Count == 0 ? "setup_done" : "setup_partial") };
        report.AddRange(errors);
        if (missing.Count > 0)
        {
            Directory.CreateDirectory(BiosFinder.DropDir);
            report.Add(Loc.T("setup_bios", string.Join(", ", missing.Select(s => s.Name)), BiosFinder.DropDir));
        }
        await MessageBox.Show(this, "EmuHub", string.Join("\n\n", report));
    }

    // =============================================================== status
    void Status(string text) => StatusText.Text = text;

    void UpdateStatus()
    {
        if (_running) return;
        var pad = _pad.Connected switch
        {
            0 => Loc.T("pad_none"),
            1 => Loc.T("pad_one"),
            var n => Loc.T("pad_many", n),
        };
        Status(Loc.T("status_summary", _all.Count, _bySystem.Count, pad));
    }
}
