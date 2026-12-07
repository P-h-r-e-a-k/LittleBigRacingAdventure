using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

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
        PresetLanguages(TargetBox.Text);
        // (another folder to install into: the languages a game there was installed with)
        TargetBox.LostFocus += (_, _) => { if (HasGame(TargetBox.Text)) PresetLanguages(TargetBox.Text); };
    }

    // ---- the languages (2026-12-07): a box for each whose voices are got (VoicePacks, one download a language, its size shown), and the
    // one the game starts in among those ticked
    private readonly Dictionary<string, CheckBox> languageBoxes = new();
    private readonly Dictionary<string, RadioButton> playInButtons = new();
    private bool presetting;

    private void BuildLanguages()
    {
        foreach (var l in VoicePacks.All)
        {
            var pack = VoicePacks.Packs.TryGetValue(l.Code, out var p) ? p : null;
            var box = new CheckBox
            {
                Content = pack is null ? l.Native : $"{l.Native}  ({VoicePacks.Size(pack.Bytes)})", Foreground = Foreground, Margin = new Thickness(0, 2, 18, 4),
                ToolTip = pack is null ? $"{l.English}: no voices in this setup" : $"{l.English}: its voices, {pack.Clips:N0} lines, a {VoicePacks.Size(pack.Bytes)} download",
            };
            box.Checked += (_, _) => LanguagesChanged();
            box.Unchecked += (_, _) => LanguagesChanged();
            LanguageBoxes.Children.Add(box);
            languageBoxes[l.Code] = box;
            var radio = new RadioButton { Content = l.Native, GroupName = "PlayIn", Foreground = Foreground, Margin = new Thickness(0, 2, 18, 4), Visibility = Visibility.Collapsed };
            radio.Checked += (_, _) => LanguagesChanged();
            PlayInButtons.Children.Add(radio);
            playInButtons[l.Code] = radio;
        }
    }

    private static bool HasGame(string folder) => !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) && File.Exists(Path.Combine(folder, GameInstall.MenuFile));

    // A game in the folder: the languages it was installed with (or its players play in); else Windows' own language
    private void PresetLanguages(string folder)
    {
        var info = HasGame(folder) ? Updater.Load(folder) : null;
        var codes = VoicePacks.Normalise(info?.Languages ?? (HasGame(folder) ? VoicePacks.FromSettings(folder) : null) ?? new[] { VoicePacks.Default() });
        if (codes.Length == 0) codes = new[] { VoicePacks.Default() };
        presetting = true;
        foreach (var (code, box) in languageBoxes) box.IsChecked = codes.Contains(code);
        var play = info?.GameLanguage is { } g && codes.Contains(g) ? g : codes.Contains(VoicePacks.Default()) ? VoicePacks.Default() : codes[0];
        playInButtons[play].IsChecked = true;
        presetting = false;
        LanguagesChanged();
    }

    private string[] ChosenLanguages => VoicePacks.All.Where(l => languageBoxes[l.Code].IsChecked == true).Select(l => l.Code).ToArray();

    private string PlayIn => ChosenLanguages.FirstOrDefault(c => playInButtons[c].IsChecked == true) ?? ChosenLanguages.FirstOrDefault() ?? VoicePacks.Default();

    private void LanguagesChanged()
    {
        if (presetting) return;
        var chosen = ChosenLanguages;
        foreach (var (code, radio) in playInButtons) radio.Visibility = chosen.Contains(code) ? Visibility.Visible : Visibility.Collapsed;
        // (the language played in unticked: another ticked one)
        if (chosen.Length > 0 && !chosen.Any(c => playInButtons[c].IsChecked == true))
        {
            presetting = true;
            playInButtons[chosen.Contains(VoicePacks.Default()) ? VoicePacks.Default() : chosen[0]].IsChecked = true;
            presetting = false;
        }
        var bytes = chosen.Sum(c => VoicePacks.Packs.TryGetValue(c, out var p) ? p.Bytes : 0);
        LanguageNote.Text = chosen.Length == 0 ? "Choose at least one language."
            : VoicePacks.Packs.Count == 0 ? "This setup has no voices of its own: the game speaks with Little Big Adventure 2's voices only."
            : $"The voices of each language ticked are downloaded as the game installs: {VoicePacks.Size(bytes)} in all. " +
              "Every language's words are always in the game (its Options, Language).";
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string boxName } || FindName(boxName) is not TextBox box) return;
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Choose the folder", InitialDirectory = Directory.Exists(box.Text) ? box.Text : null };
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
        if (!GameInstall.IsLba1Folder(lba1)) { MessageBox.Show(this, "That isn't Little Big Adventure's folder: it needs SCENE.HQR, LBA_GRI.HQR, LBA_BLL.HQR, LBA_BRK.HQR and RESS.HQR.", Title); return; }
        if (!GameInstall.IsLba2Folder(lba2)) { MessageBox.Show(this, "That isn't Little Big Adventure 2's folder: it needs RESS.HQR, SCENE.HQR and BODY.HQR.", Title); return; }
        if (string.IsNullOrWhiteSpace(target)) { MessageBox.Show(this, "Choose a folder to install into.", Title); return; }
        var languages = ChosenLanguages;
        var playIn = PlayIn;
        if (languages.Length == 0) { MessageBox.Show(this, "Choose at least one language.", Title); return; }
        if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any() && !File.Exists(Path.Combine(target, GameInstall.MenuFile))
            && MessageBox.Show(this, $"{target} isn't empty. Install into it anyway?", Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        // LBA1's music: in the LBA1 folder or a GOG or Steam LBA1 on this PC -- else the player is asked where it is (the user, 2026-10-20:
        // players reporting no music), or installs without it (the race then plays LBA2's music)
        string? music = null;
        if (GameInstall.MusicFolderFor(lba1) is null)
            while (true)
            {
                // (without the CD music, LBA1's own MIDI score of it when its MIDI_MI.HQR is there: TempleMusicMidi)
                var midi = File.Exists(Path.Combine(lba1, LBAAssembler.Terrain.Temple.TempleMusic.MidiArchiveName));
                var answer = MessageBox.Show(this,
                    $"Little Big Adventure's CD music (the temple's track on its CD) wasn't found in {lba1}, nor in a GOG or Steam copy of the game on this PC. " +
                    (midi ? "Without it the Halloween race plays Little Big Adventure's own MIDI version of the temple's music instead -- the one the game itself plays without its CD -- through Windows' MIDI synth."
                          : "Without it the Halloween race plays Little Big Adventure 2's music instead.") +
                    "\n\nYes: choose the folder the CD music is in -- Little Big Adventure's GOG or Steam folder, or a folder with its CD image (LBA.GOG, LBA.iso, or a .cue and .bin) " +
                    "or its music tracks (Track_06.mp3).\nNo: install " + (midi ? "with the MIDI version." : "without it.") + "\nCancel: don't install yet.",
                    Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (answer == MessageBoxResult.Cancel) return;
                if (answer == MessageBoxResult.No) break;
                var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "The folder with Little Big Adventure's music" };
                if (dialog.ShowDialog(this) != true) continue;
                if (GameInstall.HasMusic(dialog.FolderName, lba1)) { music = dialog.FolderName; break; }
                MessageBox.Show(this, $"There's no Little Big Adventure CD music in {dialog.FolderName} (nor in the two folders above it).", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        // LBA2's menu music (its title theme, an audio track on LBA2's CD): in the LBA2 folder or a GOG or Steam LBA2 on this PC -- else asked
        // for (the user, 2026-10-20: a copy of the CD's files installed with silent menus and no warning)
        string? music2 = null;
        if (GameInstall.MenuMusicFolderFor(lba2) is null)
            while (true)
            {
                var answer = MessageBox.Show(this,
                    $"Little Big Adventure 2's menu music wasn't found in {lba2}, nor in a GOG or Steam copy of the game on this PC. It's an audio track on LBA2's CD, " +
                    "so a copy of the CD's files hasn't got it, and without it the menus have no music.\n\n" +
                    "Yes: choose the folder it's in -- Little Big Adventure 2's GOG or Steam folder (LBA2.OGG and LBA2.DAT), or a folder with an image of its CD (a .cue and .bin).\n" +
                    "No: install without it.\nCancel: don't install yet.",
                    Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (answer == MessageBoxResult.Cancel) return;
                if (answer == MessageBoxResult.No) break;
                var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "The folder with Little Big Adventure 2's music" };
                if (dialog.ShowDialog(this) != true) continue;
                if (GameInstall.HasMenuMusic(dialog.FolderName)) { music2 = dialog.FolderName; break; }
                MessageBox.Show(this, $"There's no Little Big Adventure 2 menu music in {dialog.FolderName}.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        busy = true; InstallButton.IsEnabled = false; PlayButton.IsEnabled = false;
        // (what the install did goes to <install folder>\setup.log, as a headless install's does -- the window shows only its progress)
        var lines = new List<string>();
        void Log(string line) { lock (lines) lines.Add(line); }
        void Report(double f, string what) => Dispatcher.Invoke(() => { Progress.Value = f; Status.Text = what; });
        var shortcut = ShortcutBox.IsChecked == true;
        try
        {
            try { await Task.Run(() => GameInstall.Run(lba1, lba2, target, Report, Log, source, music, music2, languages, playIn)); }
            finally { try { Directory.CreateDirectory(target); File.WriteAllLines(Path.Combine(target, "setup.log"), lines); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } }
            if (shortcut) { try { Shortcut.Desktop(Path.Combine(target, GameInstall.GameExe), GameInstall.Title, Path.Combine(target, GameInstall.IconFile)); Log("a shortcut on the desktop"); } catch (Exception error) { Log("no shortcut: " + error.Message); } }
            Status.Text = "Installed. Ready, steady, go!";
            PlayButton.IsEnabled = true;
            // (installed: Install stays greyed -- a second press installed it all again; a failed install can be tried again)
            installed = true;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            try { File.AppendAllText(Path.Combine(target, "setup.log"), "FAILED: " + error + "\n"); } catch (Exception again) when (again is IOException or UnauthorizedAccessException) { }
            Status.Text = "Not installed: " + error.Message;
            MessageBox.Show(this, "Not installed: " + error.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { busy = false; InstallButton.IsEnabled = !installed; }
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        var exe = Path.Combine(TargetBox.Text.Trim(), GameInstall.GameExe);
        if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = true });
    }

    private void Close_Click(object sender, RoutedEventArgs e) { if (!busy) Close(); }
}
