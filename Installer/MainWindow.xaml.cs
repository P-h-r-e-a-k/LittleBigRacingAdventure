using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LBRAInstaller;

public partial class MainWindow : Window
{
    private bool busy, installed;
    // (opened by an update that couldn't install by itself -- the game's folders gone: the site's file it is, for install.json)
    private readonly Updater.Source? source;

    public MainWindow() : this(null, null, null, null) { }

    // The window filled in: the folders given (an update's), else guessed
    internal MainWindow(string? lba1, string? lba2, string? target, Updater.Source? source)
    {
        InitializeComponent();
        this.source = source;
        // (the usual places: GOG's, Steam's)
        Lba1Box.Text = lba1 ?? LBAAssembler.Terrain.Temple.TempleMusic.InstalledLba1Folders().FirstOrDefault(GameInstall.IsLba1Folder) ?? "";
        Lba2Box.Text = lba2 ?? LBAAssembler.Terrain.Temple.TempleMusic.InstalledLba2Folders().FirstOrDefault(GameInstall.IsLba2Folder) ?? "";
        // (the series' name, not the Halloween edition's: the user, 2026-10-20)
        TargetBox.Text = target ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", GameInstall.WindowTitle);
        BuildLanguages();
        BuildLanguagePicker();
        PresetLanguages(TargetBox.Text);
        // (another folder to install into: the languages a game there was installed with)
        TargetBox.LostFocus += (_, _) => { if (HasGame(TargetBox.Text)) PresetLanguages(TargetBox.Text); };
        Say(() => "");
        Words();
        Tx.Changed += LanguageChanged;
        Closed += (_, _) => Tx.Changed -= LanguageChanged;
    }

    // ---- the setup's own language (the user, 2026-12-10: "default to the users operating system selected language but give them the
    // choice to change language"): Windows' own at the start (Tx.Start), the globe at the top right to change it, every word put in again

    private readonly Dictionary<string, Button> languageChoices = new();

    private void BuildLanguagePicker()
    {
        foreach (var l in VoicePacks.All)
        {
            var code = l.Code;
            var choice = new Button
            {
                Content = l.Native, HorizontalContentAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent,
                Padding = new Thickness(10, 4, 18, 4), Margin = new Thickness(0, 1, 0, 1),
            };
            choice.Click += (_, _) => { LanguagePopup.IsOpen = false; Tx.Use(code); };
            LanguageList.Children.Add(choice);
            languageChoices[code] = choice;
        }
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e) { if (!busy) LanguagePopup.IsOpen = !LanguagePopup.IsOpen; }

    private void LanguageChanged()
    {
        // (the game's languages follow the setup's while the player hasn't chosen them, nor a game in the folder has its own)
        if (!languagesTouched && !HasGame(TargetBox.Text)) PresetLanguages(TargetBox.Text);
        Words();
    }

    // Every word of the window in the language in use
    private void Words()
    {
        Title = Tx.F("{0} - Setup", GameInstall.Title);
        Intro.Text = Tx.T("Kart races and a story across the islands of Little Big Adventure 2, on LBA2's engine. The game is made from your own copies of " +
                          "Little Big Adventure and Little Big Adventure 2: choose their folders and a folder to install into. Their files are copied, never changed.");
        LanguageShown.Text = VoicePacks.Find(Tx.Code)!.Native;
        LanguageButton.ToolTip = Tx.T("The setup's language");
        foreach (var (code, choice) in languageChoices)
        {
            var current = code == Tx.Code;
            choice.Foreground = current ? (Brush)FindResource("Gold") : Foreground;
            choice.FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal;
        }
        Lba1Box.ToolTip = Tx.T("The folder with LBA1's SCENE.HQR, LBA_GRI.HQR, LBA_BLL.HQR, LBA_BRK.HQR and RESS.HQR");
        Lba2Box.ToolTip = Tx.T("The folder with LBA2's RESS.HQR, SCENE.HQR and BODY.HQR");
        Browse1.Content = Browse2.Content = Browse3.Content = Tx.T("Browse…");
        TargetLabel.Text = Tx.T("Install into");
        LanguagesLabel.Text = Tx.T("Voices to install");
        PlayInLabel.Text = Tx.T("Game language");
        ShortcutBox.Content = Tx.T("Put a shortcut on the desktop");
        PlayButton.Content = Tx.T("Play");
        InstallButton.Content = Tx.T("Install");
        CloseButton.Content = Tx.T("Close");
        foreach (var l in VoicePacks.All)
        {
            var pack = VoicePacks.Packs.TryGetValue(l.Code, out var p) ? p : null;
            var box = languageBoxes[l.Code];
            box.Content = pack is null ? l.Native : $"{l.Native}  ({VoicePacks.ShownSize(pack.Bytes)})";
            box.ToolTip = pack is null ? Tx.F("{0}: no voices in this setup", Tx.Name(l))
                : Tx.F("{0}: its voices, {1:N0} lines, a {2} download", Tx.Name(l), pack.Clips, VoicePacks.ShownSize(pack.Bytes));
        }
        LanguagesChanged();
        if (!busy) Status.Text = status();
    }

    // The status line: what it says, said again in another language
    private Func<string> status = () => "";
    private void Say(Func<string> what) { status = what; Status.Text = what(); }

    // ---- the languages (2026-12-07): the one the game starts in, any of the six (every language's words are in the game), and a box for
    // each whose voices are got (VoicePacks, one download a language, its size shown) -- only those ticked, none if none is (the user,
    // 2026-12-22: "We should ask the user on install which audio languages they wish to install and only install the ones they select")
    private readonly Dictionary<string, CheckBox> languageBoxes = new();
    private readonly Dictionary<string, RadioButton> playInButtons = new();
    private bool presetting, languagesTouched;

    private void BuildLanguages()
    {
        foreach (var l in VoicePacks.All)
        {
            var box = new CheckBox { Content = l.Native, Foreground = Foreground, Margin = new Thickness(0, 2, 18, 4) };
            box.Checked += (_, _) => LanguagesChanged(touched: true);
            box.Unchecked += (_, _) => LanguagesChanged(touched: true);
            LanguageBoxes.Children.Add(box);
            languageBoxes[l.Code] = box;
            var radio = new RadioButton { Content = l.Native, GroupName = "PlayIn", Foreground = Foreground, Margin = new Thickness(0, 2, 18, 4) };
            radio.Checked += (_, _) => LanguagesChanged(touched: true);
            PlayInButtons.Children.Add(radio);
            playInButtons[l.Code] = radio;
        }
    }

    private static bool HasGame(string folder) => !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) && File.Exists(Path.Combine(folder, GameInstall.MenuFile));

    // A game in the folder: the languages it was installed with (or its players play in); else the setup's own language (Windows', till
    // the player picks another)
    private void PresetLanguages(string folder)
    {
        var info = HasGame(folder) ? Updater.Load(folder) : null;
        // (a game installed with no voices of its own keeps none; one installed before the choice: its players' languages)
        var codes = VoicePacks.Normalise(info?.Languages ?? (HasGame(folder) ? VoicePacks.FromSettings(folder) : null) ?? new[] { Tx.Code });
        presetting = true;
        foreach (var (code, box) in languageBoxes) box.IsChecked = codes.Contains(code);
        var play = VoicePacks.Find(info?.GameLanguage)?.Code ?? (codes.Length == 0 || codes.Contains(Tx.Code) ? Tx.Code : codes[0]);
        playInButtons[play].IsChecked = true;
        presetting = false;
        LanguagesChanged();
    }

    private string[] ChosenLanguages => VoicePacks.All.Where(l => languageBoxes[l.Code].IsChecked == true).Select(l => l.Code).ToArray();

    private string PlayIn => VoicePacks.All.FirstOrDefault(l => playInButtons[l.Code].IsChecked == true)?.Code ?? Tx.Code;

    private void LanguagesChanged(bool touched = false)
    {
        if (presetting) return;
        if (touched) languagesTouched = true;
        var chosen = ChosenLanguages;
        if (!playInButtons.Values.Any(r => r.IsChecked == true))
        {
            presetting = true;
            playInButtons[Tx.Code].IsChecked = true;
            presetting = false;
        }
        var bytes = chosen.Sum(c => VoicePacks.Packs.TryGetValue(c, out var p) ? p.Bytes : 0);
        LanguageNote.Text = VoicePacks.Packs.Count == 0 ? Tx.T("This setup has no voices of its own: the game speaks with Little Big Adventure 2's voices only.")
            : chosen.Length == 0 ? Tx.T("No voices ticked: the game speaks with Little Big Adventure 2's own voices only (English, French, German); its new lines are shown, not spoken.")
            : Tx.F("The voices of each language ticked are downloaded as the game installs: {0} in all.", VoicePacks.ShownSize(bytes)) + " " +
              Tx.T("The voices start in the game's language if it's ticked, else in the first one ticked; the game's Options, Language can change them, and shows a language not installed as (download required).");
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string boxName } || FindName(boxName) is not TextBox box) return;
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Tx.T("Choose the folder"), InitialDirectory = Directory.Exists(box.Text) ? box.Text : null };
        if (dialog.ShowDialog(this) == true)
        {
            box.Text = dialog.FolderName;
            if (box == TargetBox && HasGame(box.Text)) PresetLanguages(box.Text);
        }
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (busy) return;
        string lba1 = Lba1Box.Text.Trim(), lba2 = Lba2Box.Text.Trim(), target = TargetBox.Text.Trim();
        if (!GameInstall.IsLba1Folder(lba1)) { AskBox.Tell(this, Tx.T("That isn't Little Big Adventure's folder: it needs SCENE.HQR, LBA_GRI.HQR, LBA_BLL.HQR, LBA_BRK.HQR and RESS.HQR.")); return; }
        if (!GameInstall.IsLba2Folder(lba2)) { AskBox.Tell(this, Tx.T("That isn't Little Big Adventure 2's folder: it needs RESS.HQR, SCENE.HQR and BODY.HQR.")); return; }
        if (string.IsNullOrWhiteSpace(target)) { AskBox.Tell(this, Tx.T("Choose a folder to install into.")); return; }
        var languages = ChosenLanguages;
        var playIn = PlayIn;
        if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any() && !File.Exists(Path.Combine(target, GameInstall.MenuFile))
            && AskBox.Ask(this, Tx.F("{0} isn't empty. Install into it anyway?", target), Tx.T("Install"), Tx.T("Cancel")) != 0) return;
        // The games' files the install takes that aren't in their folders, nor where their releases keep the rest, nor on a CD image there:
        // the player is asked for them -- a file dialog -- or installs without them (the user, 2026-12-15: GameInstall.Files). Those chosen
        // for an install in the folder before (its install.json) are chosen again.
        var earlier = Updater.Load(target);
        var lba1Files = AskForFiles(lba1, true, earlier?.Lba1Files, Path.Combine(target, GameInstall.Lba1Folder));
        if (lba1Files is null) return;
        var lba2Files = AskForFiles(lba2, false, earlier?.Lba2Files, null);
        if (lba2Files is null) return;
        // LBA1's music: in the LBA1 folder or a GOG or Steam LBA1 on this PC -- else the player is asked where it is (the user, 2026-10-20:
        // players reporting no music), or installs without it (the race then plays LBA2's music)
        string? music = null;
        if (GameInstall.MusicFolderFor(lba1) is null)
            while (true)
            {
                // (without the CD music, LBA1's own MIDI score of it when its MIDI_MI.HQR is there: TempleMusicMidi)
                var midi = File.Exists(Path.Combine(lba1, LBAAssembler.Terrain.Temple.TempleMusic.MidiArchiveName));
                var answer = AskBox.Ask(this,
                    Tx.F("Little Big Adventure's CD music (the temple's track on its CD) wasn't found in {0}, nor in a GOG or Steam copy of the game on this PC.", lba1) + " " +
                    (midi ? Tx.T("Without it the Halloween race plays Little Big Adventure's own MIDI version of the temple's music instead -- the one the game itself plays without its CD -- through Windows' MIDI synth.")
                          : Tx.T("Without it the Halloween race plays Little Big Adventure 2's music instead.")) +
                    "\n\n" + Tx.T("The CD music can be in Little Big Adventure's GOG or Steam folder, or a folder with its CD image (LBA.GOG, LBA.iso, or a .cue and .bin) or its music tracks (Track_06.mp3)."),
                    Tx.T("Choose the folder..."), midi ? Tx.T("Install with the MIDI version") : Tx.T("Install without it"), Tx.T("Not yet"));
                if (answer == 2) return;
                if (answer == 1) break;
                var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Tx.T("The folder with Little Big Adventure's music") };
                if (dialog.ShowDialog(this) != true) continue;
                if (GameInstall.HasMusic(dialog.FolderName, lba1)) { music = dialog.FolderName; break; }
                AskBox.TellWarning(this, Tx.F("There's no Little Big Adventure CD music in {0} (nor in the two folders above it).", dialog.FolderName));
            }
        // LBA2's menu music (its title theme, an audio track on LBA2's CD): in the LBA2 folder or a GOG or Steam LBA2 on this PC -- else asked
        // for (the user, 2026-10-20: a copy of the CD's files installed with silent menus and no warning)
        string? music2 = null;
        if (GameInstall.MenuMusicFolderFor(lba2) is null)
            while (true)
            {
                var answer = AskBox.Ask(this,
                    Tx.F("Little Big Adventure 2's menu music wasn't found in {0}, nor in a GOG or Steam copy of the game on this PC.", lba2) + " " +
                    Tx.T("It's an audio track on LBA2's CD, so a copy of the CD's files hasn't got it, and without it the menus have no music.") + "\n\n" +
                    Tx.T("It can be in Little Big Adventure 2's GOG or Steam folder (LBA2.OGG and LBA2.DAT), or a folder with an image of its CD (a .cue and .bin)."),
                    Tx.T("Choose the folder..."), Tx.T("Install without it"), Tx.T("Not yet"));
                if (answer == 2) return;
                if (answer == 1) break;
                var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Tx.T("The folder with Little Big Adventure 2's music") };
                if (dialog.ShowDialog(this) != true) continue;
                if (GameInstall.HasMenuMusic(dialog.FolderName)) { music2 = dialog.FolderName; break; }
                AskBox.TellWarning(this, Tx.F("There's no Little Big Adventure 2 menu music in {0}.", dialog.FolderName));
            }
        busy = true; InstallButton.IsEnabled = false; PlayButton.IsEnabled = false; LanguageButton.IsEnabled = false;
        // (what the install did goes to <install folder>\setup.log, as a headless install's does -- the window shows only its progress)
        var lines = new List<string>();
        void Log(string line) { lock (lines) lines.Add(line); }
        void Report(double f, string what) => Dispatcher.Invoke(() => { Progress.Value = f; Status.Text = what; });
        var shortcut = ShortcutBox.IsChecked == true;
        try
        {
            var problems = 0;
            try { problems = await Task.Run(() => GameInstall.Run(lba1, lba2, target, Report, Log, source, music, music2, languages, playIn, lba1Files, lba2Files)); }
            finally { try { Directory.CreateDirectory(target); File.WriteAllLines(Path.Combine(target, "setup.log"), lines); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } }
            if (shortcut) { try { Shortcut.Desktop(Path.Combine(target, GameInstall.GameExe), GameInstall.Title, Path.Combine(target, GameInstall.IconFile)); Log("a shortcut on the desktop"); } catch (Exception error) { Log("no shortcut: " + error.Message); } }
            Say(() => Tx.T("Installed. Ready, steady, go!"));
            PlayButton.IsEnabled = true;
            // (what the build's check couldn't mend: said, setup.log naming it)
            if (problems > 0) AskBox.TellWarning(this, GameInstall.ProblemsLeft(problems, target));
            // (installed: Install stays greyed -- a second press installed it all again; a failed install can be tried again)
            installed = true;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            try { File.AppendAllText(Path.Combine(target, "setup.log"), "FAILED: " + error + "\n"); } catch (Exception again) when (again is IOException or UnauthorizedAccessException) { }
            Say(() => Tx.F("Not installed: {0}", error.Message));
            AskBox.TellWarning(this, Tx.F("Not installed: {0}", error.Message));
        }
        finally { busy = false; InstallButton.IsEnabled = !installed; LanguageButton.IsEnabled = true; }
    }

    // LBA1's (`lba1`) or LBA2's files the install takes that can't be found (GameInstall.FindLba1, FindLba2 -- `kept`: the install's own copy
    // of LBA1's from before): the player is asked for them -- a file dialog, as many at once as they like, or the game's CD image; what else
    // is missing is looked for beside each one chosen -- or to install without them. The files chosen (none: nothing missing, or installed
    // without them), null: "Not yet".
    private List<string>? AskForFiles(string folder, bool lba1, string[]? earlier, string? kept)
    {
        var chosen = (earlier ?? Array.Empty<string>()).Where(File.Exists).ToList();
        while (true)
        {
            GameInstall.FileSearch found;
            System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
            try { found = lba1 ? GameInstall.FindLba1(folder, chosen, kept) : GameInstall.FindLba2(folder, chosen); }
            finally { System.Windows.Input.Mouse.OverrideCursor = null; }
            // (LBA1's: those the build makes something from -- GameInstall.Lba1Asked; LBA2's: all, the game is made of them)
            var missing = lba1 ? found.Missing.Where(n => GameInstall.Lba1Asked.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList() : found.Missing;
            if (missing.Count == 0) return chosen;
            var names = string.Join(", ", missing);
            var one = missing.Count == 1;
            var text = lba1
                ? (one ? Tx.F("Little Big Adventure's {0} wasn't found in {1}, nor in the other folders of its release, nor on its CD image there.", names, folder)
                       : Tx.F("Little Big Adventure's {0} weren't found in {1}, nor in the other folders of its release, nor on its CD image there.", names, folder)) + "\n\n" +
                  (one ? Tx.T("Without it the game leaves out:") : Tx.T("Without them the game leaves out:")) + "\n" +
                  string.Join("\n", missing.Select(n => "\u2022 " + n + ": " + GameInstall.Lba1Use(n)))
                : (one ? Tx.F("Little Big Adventure 2's {0} wasn't found in {1}, nor in the other folders of its release, nor on its CD image there.", names, folder)
                       : Tx.F("Little Big Adventure 2's {0} weren't found in {1}, nor in the other folders of its release, nor on its CD image there.", names, folder)) + "\n\n" +
                  (one ? Tx.T("The game is made from it: it can't be installed without it.") : Tx.T("The game is made from them: it can't be installed without them."));
            text += "\n\n" + (one ? Tx.T("If you have it somewhere else (another copy of the game, or its CD image), choose it.")
                                   : Tx.T("If you have them somewhere else (another copy of the game, or its CD image), choose them: whatever else is missing is looked for beside each one chosen."));
            // (LBA2's: no installing without them -- the build stops without one)
            var answer = lba1 ? AskBox.Ask(this, text, Tx.T("Choose the files..."), one ? Tx.T("Install without this file") : Tx.T("Install without these files"), Tx.T("Not yet"))
                              : AskBox.Ask(this, text, Tx.T("Choose the files..."), Tx.T("Not yet")) is 0 ? 0 : 2;
            if (answer == 2) return null;
            if (answer == 1) return chosen;
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = lba1 ? Tx.F("Little Big Adventure's {0}", names) : Tx.F("Little Big Adventure 2's {0}", names),
                Multiselect = true,
                Filter = $"{Tx.T("The files missing")} ({names})|{string.Join(";", missing)}|" +
                         $"{Tx.T("The game's CD image")} (*.gog, *.dot, *.iso, *.bin, *.img)|*.gog;*.dot;*.iso;*.bin;*.img|{Tx.T("All files")} (*.*)|*.*",
                InitialDirectory = Directory.Exists(folder) ? Path.GetFullPath(folder) : null,
            };
            if (dialog.ShowDialog(this) != true) continue;
            if (GameInstall.ChosenProblem(dialog.FileNames, missing, lba1) is { } problem) { AskBox.TellWarning(this, problem); continue; }
            chosen.AddRange(dialog.FileNames.Where(f => (GameInstall.IsDiscImage(f) || missing.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
                                                        && !chosen.Contains(f, StringComparer.OrdinalIgnoreCase)));
        }
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        var exe = Path.Combine(TargetBox.Text.Trim(), GameInstall.GameExe);
        if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = true });
    }

    private void Close_Click(object sender, RoutedEventArgs e) { if (!busy) Close(); }
}
