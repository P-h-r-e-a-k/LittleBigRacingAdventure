using System.IO;
using System.Runtime.InteropServices;

namespace LBRAInstaller;

// A desktop shortcut to the game (Windows Script Host's WScript.Shell, late bound: no interop assembly needed).
internal static class Shortcut
{
    // (the desktop; for tests another folder: LBRA_DESKTOP_DIR)
    private static string DesktopFolder() =>
        Environment.GetEnvironmentVariable("LBRA_DESKTOP_DIR") is { Length: > 0 } dir ? dir : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    // The desktop's shortcut `name` to `from` (the game's exe of before) made to start `to` instead. True: it was.
    public static bool Repoint(string from, string to, string name)
    {
        var path = Path.Combine(DesktopFolder(), name + ".lnk");
        if (!File.Exists(path)) return false;
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host isn't there.");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic link = shell.CreateShortcut(path);
            var changed = false;
            if (string.Equals(Path.GetFullPath((string)link.TargetPath), Path.GetFullPath(from), StringComparison.OrdinalIgnoreCase))
            {
                link.TargetPath = to;
                link.WorkingDirectory = Path.GetDirectoryName(to);
                link.Save();
                changed = true;
            }
            Marshal.FinalReleaseComObject(link);
            return changed;
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }

    // The desktop's shortcut `from` renamed `to` (the game's name changed: Little Big Halloween Racing Adventure became Little Big Racing
    // Adventure, 2026-11-25), its description with it -- only one that starts a game in `installDir` (another install's, a test's, left as
    // it is: a sandbox install renamed the player's own shortcut, 2026-11-25). True: it was. Not when there's one by the new name already.
    public static bool Rename(string from, string to, string installDir)
    {
        var old = Path.Combine(DesktopFolder(), from + ".lnk");
        var now = Path.Combine(DesktopFolder(), to + ".lnk");
        if (!File.Exists(old) || File.Exists(now)) return false;
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host isn't there.");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic link = shell.CreateShortcut(old);
            var target = (string)link.TargetPath;
            Marshal.FinalReleaseComObject(link);
            var dir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installDir)) + Path.DirectorySeparatorChar;
            if (string.IsNullOrEmpty(target) || !Path.GetFullPath(target).StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return false;
            File.Move(old, now);
            link = shell.CreateShortcut(now);
            link.Description = to;
            link.Save();
            Marshal.FinalReleaseComObject(link);
        }
        finally { Marshal.FinalReleaseComObject(shell); }
        return true;
    }

    // The shortcuts to the game of `installDir` given the icon it has now, `icon`, where they still name another icon file of that folder:
    // one made before 2026-11-25 names pumpkin.ico, the game's icon until then, and an update never touched it -- so the exe, its window
    // and the taskbar had Twinsen, the desktop and Task Manager the pumpkin (the user, 2026-12-28: "in taskmgr still shows as our old
    // pumpkin icon"). The desktop's, and the ones made from it: the taskbar's pins and the Start menu's. An icon from anywhere else is the
    // player's own choice and stays; another install's shortcut isn't touched. Returns how many were changed.
    public static int Reicon(string installDir, string icon)
    {
        if (!File.Exists(icon)) return 0;
        var folders = new List<string> { DesktopFolder() };
        if (Environment.GetEnvironmentVariable("LBRA_DESKTOP_DIR") is not { Length: > 0 })
        {
            folders.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"));
            folders.Add(Environment.GetFolderPath(Environment.SpecialFolder.Programs));
        }
        var dir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installDir)) + Path.DirectorySeparatorChar;
        bool Ours(string file) => file.Length > 0 && Path.IsPathFullyQualified(file) && Path.GetFullPath(file).StartsWith(dir, StringComparison.OrdinalIgnoreCase);
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host isn't there.");
        dynamic shell = Activator.CreateInstance(type)!;
        var changed = 0;
        try
        {
            foreach (var path in folders.Where(Directory.Exists).SelectMany(f => Directory.EnumerateFiles(f, "*.lnk")).ToList())
            {
                dynamic link = shell.CreateShortcut(path);
                try
                {
                    var now = (string)link.IconLocation;
                    var file = now.LastIndexOf(',') is var comma and >= 0 ? now[..comma] : now;
                    if (!Ours((string)link.TargetPath) || !Ours(file) || !file.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(Path.GetFullPath(file), Path.GetFullPath(icon), StringComparison.OrdinalIgnoreCase)) continue;
                    link.IconLocation = icon + ",0";
                    link.Save();
                    GameIcon.Refresh(path);
                    changed++;
                }
                finally { Marshal.FinalReleaseComObject(link); }
            }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
        return changed;
    }

    public static void Desktop(string target, string name, string? icon = null)
    {
        var path = Path.Combine(DesktopFolder(), name + ".lnk");
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host isn't there.");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic link = shell.CreateShortcut(path);
            link.TargetPath = target;
            link.WorkingDirectory = Path.GetDirectoryName(target);
            link.IconLocation = (icon is not null && File.Exists(icon) ? icon : target) + ",0";
            link.Description = name;
            link.Save();
            Marshal.FinalReleaseComObject(link);
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }
}
