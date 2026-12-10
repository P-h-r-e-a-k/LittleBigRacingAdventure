using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LBRAInstaller;

// The updater's two small windows, in the setup window's look (App.xaml's brushes and button style): the question asked when a new
// version is ready and the player chose "Ask first", and an update's progress.
internal static class UpdateLook
{
    public static Brush Brush(string key) => (Brush)Application.Current.FindResource(key);

    public static void Dress(Window window, string title)
    {
        window.Title = title;
        window.SizeToContent = SizeToContent.WidthAndHeight;
        window.ResizeMode = ResizeMode.NoResize;
        window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        window.Background = new SolidColorBrush(Color.FromRgb(0x0E, 0x14, 0x24));
        window.Foreground = new SolidColorBrush(Color.FromRgb(0xEE, 0xF1, 0xF7));
        window.FontFamily = new FontFamily("Segoe UI");
        window.FontSize = 13;
        window.ShowInTaskbar = true;
        // (tests: on the screen they are watched on, LBRA_SETUP_WINDOW_POS="x,y" -- as the game's LBA2_WINDOW_POS -- not the player's)
        if (Environment.GetEnvironmentVariable("LBRA_SETUP_WINDOW_POS") is { } at && at.Split(',') is [var x, var y]
            && double.TryParse(x, System.Globalization.CultureInfo.InvariantCulture, out var left) && double.TryParse(y, System.Globalization.CultureInfo.InvariantCulture, out var top))
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = left; window.Top = top;
        }
    }

    public static StackPanel Header()
    {
        // (the setup window's title, MainWindow.xaml: one line, Racing alone gold and italic)
        var lilac = new SolidColorBrush(Color.FromRgb(0xC8, 0xD2, 0xE6));
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(new TextBlock { Text = "Little Big ", FontSize = 22, FontWeight = FontWeights.Black, Foreground = lilac });
        panel.Children.Add(new TextBlock
        {
            Text = "Racing", FontSize = 22, FontWeight = FontWeights.Black, FontStyle = FontStyles.Italic, Foreground = Brush("Gold"),
            Effect = new DropShadowEffect { Color = Color.FromRgb(0xFF, 0x5A, 0x1A), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.7 },
        });
        panel.Children.Add(new TextBlock { Text = " Adventure", FontSize = 22, FontWeight = FontWeights.Black, Foreground = lilac });
        return panel;
    }
}

// "A new version of Little Big Racing Adventure is ready. Install it now?" -- Install, or Later (the download kept)
internal sealed class AskWindow : Window
{
    public bool Install { get; private set; }

    public AskWindow(string? version)
    {
        UpdateLook.Dress(this, GameInstall.Title);
        Topmost = true;
        var root = new StackPanel { Margin = new Thickness(22, 16, 22, 18), Width = 540 };
        root.Children.Add(UpdateLook.Header());
        root.Children.Add(new TextBlock { Text = Tx.F("A new version of {0} is ready. Install it now?", GameInstall.Title), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0), FontSize = 14 });
        root.Children.Add(new TextBlock
        {
            Text = (version is not null ? Tx.F("Version {0}.", version) + " " : "") + Tx.T("Your saves, best laps and settings are kept. The game starts again when it is done."),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Foreground = new SolidColorBrush(Color.FromRgb(0xB4, 0xBE, 0xD2)),
        });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var install = new Button { Content = Tx.T("Install"), Background = UpdateLook.Brush("AccentDark"), IsDefault = true, MinWidth = 90 };
        install.Click += (_, _) => { Install = true; Close(); };
        var later = new Button { Content = Tx.T("Later"), Margin = new Thickness(10, 0, 0, 0), IsCancel = true, MinWidth = 90 };
        later.Click += (_, _) => Close();
        buttons.Children.Add(install);
        buttons.Children.Add(later);
        root.Children.Add(buttons);
        Content = root;
        Loaded += (_, _) => { Activate(); install.Focus(); };
    }
}

// An update's progress: the install's steps, as the setup window shows them
internal sealed class UpdateProgressWindow : Window
{
    private readonly ProgressBar bar;
    private readonly TextBlock status;
    private bool done;

    // (`sharedTracks`: the game built again with the player's shared tracks -- SharedTracks -- not a new version)
    public UpdateProgressWindow(bool sharedTracks = false)
    {
        UpdateLook.Dress(this, $"{GameInstall.Title} - {(sharedTracks ? Tx.T("Shared tracks") : Tx.T("Update"))}");
        var root = new StackPanel { Margin = new Thickness(22, 16, 22, 18), Width = 470 };
        root.Children.Add(UpdateLook.Header());
        root.Children.Add(new TextBlock { Text = sharedTracks ? Tx.T("Building the shared tracks into the game. Your saves, best laps and settings are kept.") : Tx.T("Updating the game. Your saves, best laps and settings are kept."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) });
        bar = new ProgressBar { Height = 10, Margin = new Thickness(0, 12, 0, 0), Minimum = 0, Maximum = 1, Foreground = UpdateLook.Brush("Accent"), Background = UpdateLook.Brush("Panel"), BorderBrush = UpdateLook.Brush("Edge") };
        status = new TextBlock { Margin = new Thickness(0, 6, 0, 0), Foreground = new SolidColorBrush(Color.FromRgb(0xB4, 0xBE, 0xD2)), TextTrimming = TextTrimming.CharacterEllipsis };
        root.Children.Add(bar);
        root.Children.Add(status);
        Content = root;
        // (not closed half-way through: the install finishes)
        Closing += (_, e) => e.Cancel = !done;
    }

    public void Report(double fraction, string what)
    {
        bar.Value = fraction;
        status.Text = what;
    }

    public void Done()
    {
        done = true;
        Close();
    }

    public new void Close()
    {
        done = true;
        base.Close();
    }
}

// A message or a question in the setup's look and language, its buttons saying what each does: MessageBox's are Windows' own, in Windows'
// language, which may not be the one the player chose
internal sealed class AskBox : Window
{
    private int chosen;

    private AskBox(string text, string[] buttons, bool warning)
    {
        UpdateLook.Dress(this, GameInstall.Title);
        // (the last button the one Esc and closing the window press)
        chosen = buttons.Length - 1;
        var root = new StackPanel { Margin = new Thickness(22, 16, 22, 18), Width = 540 };
        root.Children.Add(UpdateLook.Header());
        root.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0), FontSize = 14,
            Foreground = warning ? new SolidColorBrush(Color.FromRgb(0xFF, 0xD0, 0x90)) : Foreground,
        });
        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        for (var i = 0; i < buttons.Length; i++)
        {
            var index = i;
            var button = new Button { Content = buttons[i], MinWidth = 90, Margin = new Thickness(i == 0 ? 0 : 10, 4, 0, 0), IsDefault = i == 0, IsCancel = i == buttons.Length - 1 };
            if (i == 0) button.Background = UpdateLook.Brush("AccentDark");
            button.Click += (_, _) => { chosen = index; Close(); };
            row.Children.Add(button);
        }
        root.Children.Add(row);
        Content = root;
        Loaded += (_, _) => { Activate(); if (row.Children[0] is Button first) first.Focus(); };
    }

    // The button pressed, 0 the first; closed without one: the last. `owner`: the window it belongs to, else it stays in front (the game
    // may be full screen behind it).
    public static int Ask(Window? owner, string text, params string[] buttons) => Show(owner, text, false, buttons);

    public static int Warn(Window? owner, string text, params string[] buttons) => Show(owner, text, true, buttons);

    // A message and OK
    public static void Tell(Window? owner, string text) => Show(owner, text, false, new[] { Tx.T("OK") });

    public static void TellWarning(Window? owner, string text) => Show(owner, text, true, new[] { Tx.T("OK") });

    private static int Show(Window? owner, string text, bool warning, string[] buttons)
    {
        var box = new AskBox(text, buttons.Length > 0 ? buttons : new[] { Tx.T("OK") }, warning);
        // (an owner of no size -- the one a window the game opens hangs its dialogs on, off the screen: GhostShare.Owner -- keeps it in front,
        // the box centred on the screen)
        if (owner is { IsVisible: true })
        {
            box.Owner = owner;
            if (owner.ActualWidth > 50 && box.WindowStartupLocation == WindowStartupLocation.CenterScreen)
            {
                box.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                box.ShowInTaskbar = false;
            }
        }
        if (owner is not { IsVisible: true } || owner.ActualWidth <= 50) box.Topmost = true;
        box.ShowDialog();
        return box.chosen;
    }
}
