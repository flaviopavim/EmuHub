using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EmuHub.Core;

namespace EmuHub.Views;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }
}

public static class Img
{
    /// <summary>Decodifica já reduzida, para não gastar memória com imagens grandes.</summary>
    public static Task<Bitmap?> LoadAsync(string path, int width) => Task.Run<Bitmap?>(() =>
    {
        try
        {
            using var s = File.OpenRead(path);
            return Bitmap.DecodeToWidth(s, width, BitmapInterpolationMode.HighQuality);
        }
        catch { return null; }
    });

    public static Color Parse(string hex) => Color.Parse(hex);

    public static Color Scale(Color c, double f) =>
        Color.FromRgb((byte)Math.Clamp(c.R * f, 0, 255), (byte)Math.Clamp(c.G * f, 0, 255), (byte)Math.Clamp(c.B * f, 0, 255));

    public static LinearGradientBrush Gradient(string hex, double darken = 0.38)
    {
        var c = Color.Parse(hex);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Scale(c, 1.05), 0), new GradientStop(Scale(c, darken), 1) },
        };
    }
}

// =================================================================== console
public sealed class SystemVM : ObservableObject
{
    bool _selected, _entering;
    Bitmap? _icon, _c1, _c2, _c3;

    public SystemVM(SystemDef def, int count, bool ready, bool entering)
    {
        Def = def;
        Count = count;
        Ready = ready;
        _entering = entering;
        Background = Img.Gradient(def.Color, 0.55);
        var c = Color.Parse(def.Color);
        // véu: cor do console vindo de baixo, deixa o texto legível e o card bem colorido
        Scrim = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0x30, c.R, c.G, c.B), 0),
                new GradientStop(Color.FromArgb(0x55, c.R, c.G, c.B), 0.45),
                new GradientStop(Color.FromArgb(0xEE, Img.Scale(c, 0.55).R, Img.Scale(c, 0.55).G, Img.Scale(c, 0.55).B), 1),
            },
        };
    }

    public IBrush Scrim { get; }

    public SystemDef Def { get; }
    public int Count { get; }
    public bool Ready { get; }
    public IBrush Background { get; }

    public string Name => Def.Name;
    public string Maker => Def.Maker.ToUpperInvariant();
    public string CountText => Count switch { 0 => "sem jogos", 1 => "1 jogo", _ => $"{Count} jogos" };
    public string ReadyText => Ready ? "● Pronto" : "○ Falta emulador";
    public IBrush ReadyBrush => new SolidColorBrush(Color.Parse(Ready ? "#86EFAC" : "#FDBA74"));

    public bool IsSelected { get => _selected; set => Set(ref _selected, value); }
    public bool Entering { get => _entering; set => Set(ref _entering, value); }
    public Bitmap? Icon { get => _icon; private set => Set(ref _icon, value); }
    public Bitmap? Cover1 { get => _c1; private set => Set(ref _c1, value); }
    public Bitmap? Cover2 { get => _c2; private set => Set(ref _c2, value); }
    public Bitmap? Cover3 { get => _c3; private set => Set(ref _c3, value); }

    public async Task LoadIconAsync(bool download)
    {
        var path = await ArtService.GetSystemIconAsync(Def.Id, download);
        if (path == null) return;
        Icon = await Img.LoadAsync(path, 256);
    }

    /// <summary>Monta a "pilha" de 3 capas do console (usa as que já estão no cache ou baixa algumas).</summary>
    public async Task LoadCollageAsync(IReadOnlyList<Game> games, bool download)
    {
        if (games.Count == 0 || SystemInfo.ArtName(Def.Id) == null) return;
        var picks = games.OrderBy(g => StableHash(g.Name)).Take(10).ToList();
        var found = new List<Bitmap>();
        foreach (var g in picks)
        {
            var path = await ArtService.GetAsync(g, ArtKind.Boxart, download);
            if (path == null) continue;
            var bmp = await Img.LoadAsync(path, 380);
            if (bmp != null) found.Add(bmp);
            if (found.Count == 3) break;
        }
        if (found.Count > 0) Cover1 = found[0];
        if (found.Count > 1) Cover2 = found[1];
        if (found.Count > 2) Cover3 = found[2];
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
}
// =================================================================== jogo
public sealed class GameVM : ObservableObject
{
    // limita quantas capas ficam na memória
    const int MaxLoaded = 260;
    static readonly LinkedList<GameVM> Loaded = new();

    bool _selected, _requested;
    Bitmap? _cover;
    readonly AppConfig _cfg;

    public GameVM(Game game, string tint, AppConfig cfg)
    {
        Game = game;
        _cfg = cfg;
        Tint = Img.Gradient(tint, 0.55);
    }

    public Game Game { get; }
    public IBrush Tint { get; }
    public string Name => Game.Name;
    public string Initials => Game.Initials;
    public string Ext => Directory.Exists(Game.Path) ? "PASTA" : Path.GetExtension(Game.Path).TrimStart('.').ToUpperInvariant();
    public bool HasCover => _cover != null;
    public double CoverOpacity => _cover != null ? 1 : 0;

    public bool IsSelected { get => _selected; set => Set(ref _selected, value); }

    /// <summary>Lida pela interface quando o tile aparece; dispara o carregamento na primeira vez.</summary>
    public Bitmap? Cover
    {
        get
        {
            if (!_requested)
            {
                _requested = true;
                _ = LoadCoverAsync();
            }
            return _cover;
        }
    }

    public async Task<Bitmap?> EnsureCoverAsync(int width)
    {
        var path = await ArtService.GetAsync(Game, ArtKind.Boxart, _cfg.DownloadArt);
        return path == null ? null : await Img.LoadAsync(path, width);
    }

    async Task LoadCoverAsync()
    {
        var bmp = await EnsureCoverAsync(340);
        if (bmp == null) return;

        _cover = bmp;
        Raise(nameof(Cover));
        Raise(nameof(HasCover));
        Raise(nameof(CoverOpacity));

        lock (Loaded)
        {
            Loaded.AddLast(this);
            if (Loaded.Count > MaxLoaded)
            {
                var old = Loaded.First!.Value;
                Loaded.RemoveFirst();
                old.Release();
            }
        }
    }

    void Release()
    {
        _cover = null;
        _requested = false;
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            Raise(nameof(Cover));
            Raise(nameof(HasCover));
            Raise(nameof(CoverOpacity));
        });
    }
}
