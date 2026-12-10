using System.Globalization;
using System.IO;
using System.Text;

namespace LBRAInstaller;

// The setup's words in the game's six languages (the user, 2026-12-10: "update the LBRA Setup program and have it automatically default to
// the users operating system selected language but give them the choice to change language"). SETUPTX.TXT, built in: a row a line,
// "English | French | German | Spanish | Italian | Portuguese", {0} {1} the same in all six; a line is found by its English, and one with
// no row is shown as it is (tools\setup_tx.py check finds none in the sources). The logs write their own lines in English: they are
// read to mend things.
// The language: the setup window opens in Windows' own (one of the six, else English) and its picker changes it; a window the game opens
// (an update, shared tracks, ghosts, a report) is in the game's -- LBRA_LANGUAGE, which the game sets as it starts the setup
// (RACEUPDATE.CPP TellLanguage), else the language the game was installed to play in.
internal static class Tx
{
    public const string Variable = "LBRA_LANGUAGE";
    private static readonly Dictionary<string, string[]> rows = Load();
    private static int column;

    public static string Code => VoicePacks.All[column].Code;
    public static CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;
    // (the setup window's words put in again)
    public static event Action? Changed;

    private static Dictionary<string, string[]> Load()
    {
        var table = new Dictionary<string, string[]>(StringComparer.Ordinal);
        using var s = typeof(Tx).Assembly.GetManifestResourceStream("SETUPTX.TXT");
        if (s is null) return table;
        using var r = new StreamReader(s, Encoding.UTF8);
        while (r.ReadLine() is { } line)
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var cells = line.Split(" | ");
            if (cells.Length == 6) table[Unescape(cells[0])] = cells.Select(Unescape).ToArray();
        }
        return table;
    }

    // (\n in a cell: a new line)
    private static string Unescape(string cell) => cell.Trim().Replace("\\n", "\n");

    public static void Use(string? code)
    {
        var i = Array.FindIndex(VoicePacks.All, l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return;
        var was = column;
        column = i;
        Culture = CultureInfo.GetCultureInfo(VoicePacks.All[i].Culture);
        if (was != i) Changed?.Invoke();
    }

    // At the start: the game's language when the game started this (LBRA_LANGUAGE), else the one `installDir`'s game was installed to play
    // in, else Windows' own
    public static void Start(string? installDir)
    {
        var told = Environment.GetEnvironmentVariable(Variable);
        if (VoicePacks.Find(told) is { } l) { Use(l.Code); return; }
        string? installed = null;
        try { if (installDir is not null && Directory.Exists(installDir)) installed = Updater.Load(installDir)?.GameLanguage; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { }
        Use(VoicePacks.Find(installed)?.Code ?? VoicePacks.Default());
    }

    // The line in the language in use
    public static string T(string english) => rows.TryGetValue(english, out var row) && row[column].Length > 0 ? row[column] : english;

    // A line with {0} {1} ... filled in, numbers written the language's way
    public static string F(string english, params object?[] args) => string.Format(Culture, T(english), args);

    // A language's name in the language in use ("Anglais", "Englisch" ...)
    public static string Name(VoicePacks.Language language) => T(language.English);
}
