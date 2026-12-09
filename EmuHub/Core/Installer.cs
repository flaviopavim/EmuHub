using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace EmuHub.Core;

/// <summary>
/// Instalador embutido: o EmuHub-Setup.exe é o próprio EmuHub.exe com um rodapé de 24 bytes
/// (tamanho original + assinatura). Quando o programa acha esse rodapé em si mesmo, abre o assistente
/// de instalação e copia a parte original para a pasta escolhida.
/// </summary>
public static class Installer
{
    public const string AppName = "EmuHub";
    public const string Version = "1.0.0";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EmuHub";
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("EMUHUB-SETUP-V1\0"); // 16 bytes

    public static string ExePath => Environment.ProcessPath ?? "";

    // ------------------------------------------------------------------ rodapé
    /// <summary>Tamanho do EmuHub.exe original (sem rodapé), ou -1 se este exe não é um instalador.</summary>
    public static long PayloadLength()
    {
        try
        {
            using var fs = new FileStream(ExePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length < 24) return -1;
            fs.Seek(-24, SeekOrigin.End);
            var tail = new byte[24];
            fs.ReadExactly(tail);
            if (!tail.AsSpan(8).SequenceEqual(Magic)) return -1;
            long len = BitConverter.ToInt64(tail, 0);
            return len > 0 && len < fs.Length ? len : -1;
        }
        catch { return -1; }
    }

    /// <summary>Usado pelo build: anexa o rodapé de instalador a uma cópia do exe.</summary>
    public static void AppendFooter(string exePath)
    {
        long len = new FileInfo(exePath).Length;
        using var fs = new FileStream(exePath, FileMode.Append, FileAccess.Write);
        fs.Write(BitConverter.GetBytes(len));
        fs.Write(Magic);
    }

    // ------------------------------------------------------------------ pastas
    public static string DefaultDir()
    {
        try
        {
            if (Registry.CurrentUser.OpenSubKey(UninstallKey)?.GetValue("InstallLocation") is string p && p.Length > 0)
                return p;
        }
        catch { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
    }

    static string StartMenuLink => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");

    static string DesktopLink => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");

    // ------------------------------------------------------------------ instalar
    public sealed record Options(string Dir, bool DesktopShortcut, bool StartMenuShortcut);

    /// <summary>Copia o programa, cria atalhos e registra a desinstalação. Reporta (percentual, texto).</summary>
    public static async Task InstallAsync(Options o, IProgress<(double Percent, string Text)>? progress, CancellationToken ct = default)
    {
        long payload = PayloadLength();
        if (payload <= 0) throw new InvalidOperationException("Este arquivo não contém o instalador.");

        Directory.CreateDirectory(o.Dir);
        var target = Path.Combine(o.Dir, AppName + ".exe");

        progress?.Report((2, "Copiando arquivos…"));
        var tmp = target + ".new";
        await using (var src = new FileStream(ExePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        await using (var dst = new FileStream(tmp, FileMode.Create, FileAccess.Write))
        {
            var buf = new byte[1 << 20];
            long left = payload, done = 0;
            while (left > 0)
            {
                ct.ThrowIfCancellationRequested();
                int n = await src.ReadAsync(buf.AsMemory(0, (int)Math.Min(buf.Length, left)), ct);
                if (n <= 0) break;
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                left -= n;
                done += n;
                progress?.Report((2 + 83.0 * done / payload, "Copiando arquivos…"));
            }
        }

        try { File.Move(tmp, target, true); }
        catch (IOException)
        {
            File.Delete(tmp);
            throw new IOException("O EmuHub está aberto. Feche-o e tente de novo.");
        }

        progress?.Report((88, "Criando atalhos…"));
        if (o.StartMenuShortcut) CreateShortcut(StartMenuLink, target, o.Dir);
        else TryDelete(StartMenuLink);
        if (o.DesktopShortcut) CreateShortcut(DesktopLink, target, o.Dir);
        else TryDelete(DesktopLink);

        progress?.Report((95, "Registrando no Windows…"));
        Register(o.Dir, target);
        progress?.Report((100, "Pronto!"));
    }

    static void Register(string dir, string exe)
    {
        using var k = Registry.CurrentUser.CreateSubKey(UninstallKey);
        k.SetValue("DisplayName", AppName);
        k.SetValue("DisplayVersion", Version);
        k.SetValue("Publisher", AppName);
        k.SetValue("InstallLocation", dir);
        k.SetValue("DisplayIcon", exe + ",0");
        k.SetValue("UninstallString", $"\"{exe}\" --uninstall");
        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        try { k.SetValue("EstimatedSize", (int)(new FileInfo(exe).Length / 1024), RegistryValueKind.DWord); } catch { }
    }

    static void CreateShortcut(string lnkPath, string target, string workDir)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lnkPath)!);
            var t = Type.GetTypeFromProgID("WScript.Shell")!;
            dynamic sh = Activator.CreateInstance(t)!;
            dynamic lnk = sh.CreateShortcut(lnkPath);
            lnk.TargetPath = target;
            lnk.WorkingDirectory = workDir;
            lnk.IconLocation = target + ",0";
            lnk.Description = "EmuHub - launcher de emuladores";
            lnk.Save();
        }
        catch { /* atalho é opcional */ }
    }

    static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    public static void Launch(string dir)
    {
        try { Process.Start(new ProcessStartInfo(Path.Combine(dir, AppName + ".exe")) { UseShellExecute = true, WorkingDirectory = dir }); }
        catch { }
    }

    // ------------------------------------------------------------------ desinstalar
    /// <summary>Remove atalhos, registro e a pasta do programa. A pasta é apagada por um cmd depois que este processo sair.</summary>
    public static void Uninstall(bool wipeUserData)
    {
        TryDelete(StartMenuLink);
        TryDelete(DesktopLink);
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }

        var dir = Path.GetDirectoryName(ExePath)!;
        var sb = new StringBuilder($"/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"{dir}\"");
        if (wipeUserData) sb.Append($" & rmdir /s /q \"{AppConfig.HomeDir}\"");
        Process.Start(new ProcessStartInfo("cmd.exe", sb.ToString()) { CreateNoWindow = true, UseShellExecute = false });
    }
}
