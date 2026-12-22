using System.IO;
using System.Windows;

namespace LBRAInstaller;

public partial class App : Application
{
    // LBRA-Setup.exe --install <LBA1 folder> <LBA2 folder> <install folder> [--languages EN,SP] [--game-language SP] [--lba1-files <file;file>]
    // [--lba2-files <file;file>]: the install without
    // the window (tests, scripts), its log in <install folder>\setup.log; exit code 0 when installed.
    // LBRA-Setup.exe --check-update <install folder> [--wait-pid <pid>] [--manual] [--update-url <http://localhost/...>]: the game's update
    // check, no window (the question "Install it now?" only); LBRA-Setup.exe --update <install folder>: this setup installed over the game,
    // a small progress window (Updater.cs).
    protected override async void OnStartup(StartupEventArgs e)
    {
        // (the setup's language: the game's when the game started it, else the one the install in the folder given plays in, else Windows'
        // own -- Tx; the track maker's checks and a shared track's problems in it too)
        Tx.Start(e.Args is [var verb, var folder, ..] && verb.StartsWith("--") ? folder : null);
        LBAAssembler.Terrain.TrackWords.Translate = Tx.T;
        // (--install <LBA1> <LBA2> <folder> [<LBA1 music folder> [<LBA2 menu music folder>]]: as the setup window's questions choose them;
        // "" for none. [--languages EN,SP] the voices to get (none: "--languages none"), [--game-language SP] the one the game starts in, any of
        // the six: by default as installed before, else Windows' own language -- VoicePacks)
        var options = new List<string>(e.Args);
        string? Option(string name)
        {
            var i = options.IndexOf(name);
            if (i < 0 || i + 1 >= options.Count) return null;
            var value = options[i + 1];
            options.RemoveRange(i, 2);
            return value;
        }
        var languageList = Option("--languages");
        var gameLanguage = Option("--game-language");
        // ([--lba1-files <file;file>] [--lba2-files <file;file>]: files for those of the game's not found, a file or its CD image -- as the
        // setup window's file dialog chooses them: GameInstall.Files)
        IReadOnlyList<string>? Files(string? list) => list?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var lba1Files = Files(Option("--lba1-files"));
        var lba2Files = Files(Option("--lba2-files"));
        if (options is ["--install", var lba1, var lba2, var target, ..] && options.Count <= 6)
        {
            Directory.CreateDirectory(target);
            using var log = new StreamWriter(Path.Combine(target, "setup.log")) { AutoFlush = true };
            var code = 0;
            try
            {
                var problems = GameInstall.Run(lba1, lba2, target, (f, what) => log.WriteLine($"[{f:P0}] {what}"), log.WriteLine, null, options.Count >= 5 && options[4].Length > 0 ? options[4] : null,
                    options.Count == 6 && options[5].Length > 0 ? options[5] : null, languageList is null ? null : VoicePacks.Parse(languageList), gameLanguage,
                    lba1Files, lba2Files);
                log.WriteLine(problems == 0 ? "INSTALLED" : $"INSTALLED with {problems} problems left (the {LBAAssembler.Terrain.BuildCheck.Tag} lines)");
            }
            catch (Exception error)
            {
                log.WriteLine("FAILED: " + error);
                code = 1;
            }
            Shutdown(code);
            return;
        }
        // (--send-report <install folder>: the game's bug report, Update\\report_note.txt saying what: BugReport)
        if (e.Args is ["--send-report", var reporting, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(await BugReport.Send(reporting));
            return;
        }
        if (e.Args is ["--check-update", var game, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            int? pid = null;
            string? url = null;
            for (var i = 2; i < e.Args.Length; i++)
            {
                if (e.Args[i] == "--wait-pid" && i + 1 < e.Args.Length && int.TryParse(e.Args[i + 1], out var p)) pid = p;
                if (e.Args[i] == "--update-url" && i + 1 < e.Args.Length) url = e.Args[i + 1];
            }
            var code = await Updater.Check(game, pid, e.Args.Contains("--manual"), url);
            Shutdown(code);
            return;
        }
        // (--export-ghosts / --import-ghosts <the user's GHOSTS folder>: the game's "Share my ghosts..." and "Import ghosts...", GhostShare.cs)
        if (e.Args is ["--export-ghosts", var mine, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(GhostShare.Export(mine));
            return;
        }
        if (e.Args is ["--import-ghosts", var theirs, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(GhostShare.Import(theirs, e.Args.Skip(2).ToArray()));
            return;
        }
        // (--shared-tracks <install folder>: the game's Racing > Shared tracks > "Add or remove tracks...", SharedTracks.cs)
        // (--build-shared-tracks <install folder>: the game's "Build in the folder's tracks", no window)
        if (e.Args is ["--build-shared-tracks", var building, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var code = await SharedTracks.Manage(building, buildNow: true);
            if (code >= 0) Shutdown(code);
            return;
        }
        // (--open-track <file> [<install folder>]: a .lbrtrack double-clicked -- SharedTracks.RegisterFileType; the install, without one, the
        // folder this setup's Update\ is in)
        if (e.Args is ["--open-track", var track, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var install = e.Args.Length > 2 ? e.Args[2] : Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath ?? "")) ?? "";
            var code = await SharedTracks.Open(track, install);
            if (code >= 0) Shutdown(code);
            return;
        }
        // (--make-track <install folder>: the track maker alone, for tests -- the player opens it from the shared tracks window)
        if (e.Args is ["--make-track", var making, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var maker = new TrackMakerWindow(Path.GetFullPath(making));
            var made = maker.ShowDialog() == true ? maker.Saved : null;
            Console.WriteLine(made is null ? "no track saved" : $"saved {made}");
            Shutdown(made is null ? 1 : 0);
            return;
        }
        if (e.Args is ["--shared-tracks", var sharing, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var code = await SharedTracks.Manage(sharing, e.Args.Contains("--build"));
            if (code >= 0) Shutdown(code);
            return;
        }
        if (e.Args is ["--update", var into, ..])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var (code, window) = await Updater.Update(into);
            if (window is null) { Shutdown(code); return; }
            // (the update handed to the setup window: the folders to choose again)
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow = window;
            TestPlace(window);
            window.Show();
            return;
        }
        base.OnStartup(e);
        var main = new MainWindow();
        TestPlace(main);
        main.Show();
    }

    // (tests: LBRA_SETUP_WINDOW_POS=<x>,<y> opens the setup window there and doesn't take the focus -- another screen, while a game is played
    // on the first one; as the engine's LBA2_WINDOW_POS. The other windows: UpdateLook.Dress)
    private static void TestPlace(Window window)
    {
        if (Environment.GetEnvironmentVariable("LBRA_SETUP_WINDOW_POS") is { } pos && pos.Split(',') is [var x, var y]
            && int.TryParse(x, out var left) && int.TryParse(y, out var top))
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = left;
            window.Top = top;
            window.ShowActivated = false;
        }
    }
}
