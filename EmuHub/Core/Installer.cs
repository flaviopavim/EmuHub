using System.Diagnostics;
using System.Text;
using Microsoft.Win32;

namespace EmuHub.Core;

/// <summary>
/// Built-in installer: EmuHub-Setup.exe is EmuHub.exe itself with a 24-byte footer
/// (original size + signature). When the program finds that footer in itself, it opens the setup wizard
/// and copies the original part to the chosen folder.
/// </summary>
public static class Installer
{
    public const string AppName = "EmuHub";
    public const string Version = "1.0.0";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\EmuHub";
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("EMUHUB-SETUP-V1\0"); // 16 bytes

    public static string ExePath => Environment.ProcessPath ?? "";

    // ------------------------------------------------------------------ footer
    /// <summary>Size of the original EmuHub.exe (without footer), or -1 if this exe is not an installer.</summary>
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

    /// <summary>Used by the build: appends the installer footer to a copy of the exe.</summary>
    public static void AppendFooter(string exePath)
    {
        long len = new FileInfo(exePath).Length;
        using var fs = new FileStream(exePath, FileMode.Append, FileAccess.Write);
        fs.Write(BitConverter.GetBytes(len));
        fs.Write(Magic);
    }

    // ------------------------------------------------------------------ folders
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

    // ------------------------------------------------------------------ install
    public sealed record Options(string Dir, bool DesktopShortcut, bool StartMenuShortcut);

    /// <summary>Copies the program, creates shortcuts and registers the uninstaller. Reports (percent, text).</summary>
    public static async Task InstallAsync(Options o, IProgress<(double Percent, string Text)>? progress, CancellationToken ct = default)
    {
        long payload = PayloadLength();
        if (payload <= 0) throw new InvalidOperationException(Loc.T("inst_no_payload"));

        Directory.CreateDirectory(o.Dir);
        var target = Path.Combine(o.Dir, AppName + ".exe");

        progress?.Report((2, Loc.T("inst_copying")));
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
                progress?.Report((2 + 83.0 * done / payload, Loc.T("inst_copying")));
            }
        }

        try { File.Move(tmp, target, true); }
        catch (IOException)
        {
            File.Delete(tmp);
            throw new IOException(Loc.T("inst_running"));
        }

        progress?.Report((88, Loc.T("inst_shortcuts")));
        if (o.StartMenuShortcut) CreateShortcut(StartMenuLink, target, o.Dir);
        else TryDelete(StartMenuLink);
        if (o.DesktopShortcut) CreateShortcut(DesktopLink, target, o.Dir);
        else TryDelete(DesktopLink);

        progress?.Report((95, Loc.T("inst_registering")));
        Register(o.Dir, target);
        progress?.Report((100, Loc.T("inst_done")));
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
            lnk.Description = Loc.T("inst_description");
            lnk.Save();
        }
        catch { /* shortcut is optional */ }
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

    // ------------------------------------------------------------------ uninstall
    /// <summary>Removes shortcuts, registry entries and the program folder. The folder is deleted by a cmd after this process exits.</summary>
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
