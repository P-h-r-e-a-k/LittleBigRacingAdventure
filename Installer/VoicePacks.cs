using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LBRAInstaller;

// The game's languages and their voices (2026-12-07, the user: "an option for a user to select one or more languages to install at
// installation. We could potentially package these separately so a user only has to download the language(s) they're interested in").
// The voices aren't in the setup: each language's clips are a pack of their own, voices-<EN|FR|DE|SP|IT|PO>.zip (tools\pack_voices.py),
// released beside the setup. The setup knows each pack's size and SHA-256 (voices.json, built into it) and gets the ones the player chose:
//   1. Update\voices\ in the game's folder -- the ones an earlier install got, kept so an update downloads only a language whose clips changed;
//   2. beside the setup, or in a voices\ folder beside it (a setup built here: out\voices\; an offline copy);
//   3. this setup's own release on GitHub, v<its version> (LBRA_VOICES_URL: a test's http://localhost/... folder instead).
// A pack that can't be got: an older one of that language kept in Update\voices\ if there is one (its clips are matched by their words, so
// most still fit), else that language's new lines are shown, not spoken -- the install goes on either way.
// The game starts in the language the player chose to play in: lba2.cfg in the game's folder, the engine's defaults under the player's
// own settings (CONFIG_FILE.CPP RestackDataConfig), so a player who has chosen in the game's Options keeps their choice.
internal static class VoicePacks
{
    public sealed record Language(string Code, string English, string Native, string Culture, string Engine);

    // MESSAGE.CPP ListLanguage's order; Engine: its TabLanguage name, as lba2.cfg says it
    public static readonly Language[] All =
    {
        new("EN", "English", "English", "en", "English"),
        new("FR", "French", "Français", "fr", "Français"),
        new("DE", "German", "Deutsch", "de", "Deutsch"),
        new("SP", "Spanish", "Español", "es", "Español"),
        new("IT", "Italian", "Italiano", "it", "Italiano"),
        new("PO", "Portuguese", "Português", "pt", "Portugues"),
    };

    // LBA2 is voiced in these; the others' lines without a clip of their own are said in French, the nearest -- and the actors their
    // clips were made from (LBA Assembler's NewLinesCommand)
    private static readonly HashSet<string> Recorded = new() { "EN", "FR", "DE" };

    private const string Release = "https://github.com/P-h-r-e-a-k/LittleBigRacingAdventure/releases/download/";
    private const string UrlVariable = "LBRA_VOICES_URL";
    public const string Folder = "voices";                  // <game>\Update\voices, and beside the setup
    private const string ConfigFile = "lba2.cfg";           // COMMON.H CFG_NAME

    public sealed record Pack(string Code, string File, long Bytes, string Sha256, int Clips);

    // voices.json: { "EN": { "file": "voices-EN.zip", "bytes": ..., "sha256": "...", "clips": ... }, ... } -- none: a setup built without voices
    public static IReadOnlyDictionary<string, Pack> Packs { get; } = LoadPacks();

    private static Dictionary<string, Pack> LoadPacks()
    {
        var packs = new Dictionary<string, Pack>(StringComparer.OrdinalIgnoreCase);
        using var s = typeof(VoicePacks).Assembly.GetManifestResourceStream("voices.json");
        if (s is null) return packs;
        using var json = JsonDocument.Parse(s);
        foreach (var p in json.RootElement.EnumerateObject())
            packs[p.Name] = new Pack(p.Name, p.Value.GetProperty("file").GetString()!, p.Value.GetProperty("bytes").GetInt64(),
                p.Value.GetProperty("sha256").GetString()!, p.Value.GetProperty("clips").GetInt32());
        return packs;
    }

    public static Language? Find(string? code) => All.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));

    // Windows' own language, if it is one of the game's; else English
    public static string Default()
    {
        var mine = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return All.FirstOrDefault(l => l.Culture == mine)?.Code ?? "EN";
    }

    // Known codes only, each once, in the game's order
    public static string[] Normalise(IEnumerable<string>? codes)
    {
        var want = new HashSet<string>((codes ?? Array.Empty<string>()).Select(c => c.Trim()), StringComparer.OrdinalIgnoreCase);
        return All.Where(l => want.Contains(l.Code)).Select(l => l.Code).ToArray();
    }

    // "EN,SP" (--install's --languages) -> codes; the names too ("Spanish", "Español")
    public static string[] Parse(string list) => Normalise(list.Split(',', ';', ' ').Where(s => s.Length > 0)
        .Select(s => All.FirstOrDefault(l => s.Equals(l.Code, StringComparison.OrdinalIgnoreCase) || s.Equals(l.English, StringComparison.OrdinalIgnoreCase)
                                             || s.Equals(l.Native, StringComparison.OrdinalIgnoreCase))?.Code ?? s));

    // The languages a game installed before the choice (no Languages in its install.json) plays in: its players' lba2.cfg Language, each
    // player's (User\LBA2, User\Players\*). None found: null.
    public static string[]? FromSettings(string installDir)
    {
        var found = new List<string>();
        var user = Path.Combine(installDir, "User");
        if (!Directory.Exists(user)) return null;
        var configs = new List<string> { Path.Combine(user, "LBA2", ConfigFile) };
        var players = Path.Combine(user, "Players");
        if (Directory.Exists(players)) configs.AddRange(Directory.GetDirectories(players).Select(d => Path.Combine(d, ConfigFile)));
        foreach (var cfg in configs.Where(File.Exists))
            try
            {
                foreach (var line in File.ReadLines(cfg, Encoding.UTF8))
                    if (line.StartsWith("Language:", StringComparison.OrdinalIgnoreCase) && ByEngineName(line["Language:".Length..].Trim()) is { } l) found.Add(l.Code);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        var codes = Normalise(found);
        return codes.Length > 0 ? codes : null;
    }

    // MESSAGE.CPP FindLanguage: the name's ASCII letters, case and accents aside (a retail cfg says Français in CP850)
    private static Language? ByEngineName(string name)
    {
        static string Bare(string s) => new(s.Where(c => c < 128 && char.IsLetter(c)).Select(char.ToLowerInvariant).ToArray());
        var bare = Bare(name);
        return bare.Length == 0 ? null : All.FirstOrDefault(l => Bare(l.Engine) == bare || Bare(l.Native) == bare || Bare(l.English) == bare);
    }

    // The language the game starts in: <game>\lba2.cfg, under the players' own settings. Its voices (VoiceLanguage, the engine's Options,
    // Voices): its own language's where they're got, else the first language's got, else its own (LBA2's recordings, or French's where LBA2
    // has none -- the game says "download required" there). LanguageCD, the recorded voices a line with no clip is said in: the voices' own
    // language where LBA2 has one, else French. The music starts lower than the engine's 127 so the voices
    // stay clear over it (the user, 2026-12-21, from a friend's fresh install: "the music level seemed quite high compared to the voice
    // audio, we should make the default music level lower so voices are always clear"); a player's own slider still wins.
    private const int MusicVolume = 72;                     // MusicVolume: the island themes (MUSIC.CPP PlayJingle); VoiceVolume stays 112
    public static void WriteGameLanguage(string target, string code, IReadOnlyList<string> voiceCodes, Action<string> log)
    {
        var language = Find(code) ?? All[0];
        var voices = voiceCodes.Contains(language.Code, StringComparer.OrdinalIgnoreCase) ? language : Find(Normalise(voiceCodes).FirstOrDefault()) ?? language;
        var recorded = Recorded.Contains(voices.Code) ? voices : Find("FR")!;
        File.WriteAllText(Path.Combine(target, ConfigFile),
            $"Language: {language.Engine}\r\nLanguageCD: {recorded.Engine}\r\nVoiceLanguage: {voices.Engine}\r\nMusicVolume: {MusicVolume}\r\n", new UTF8Encoding(false));
        log($"languages: the game starts in {language.English} (its voices {voices.English}, LBA2's recordings in {recorded.English}, the music at {MusicVolume}); lba2.cfg in the game's folder (a player's own settings win)");
    }

    public static string Size(long bytes) => bytes >= 1 << 20 ? $"{bytes / (double)(1 << 20):0} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    // (as the window shows it: in the setup's language, "12 Mo" in French -- Size is the log's)
    public static string ShownSize(long bytes) => bytes >= 1 << 20 ? Tx.F("{0:0} MB", bytes / (double)(1 << 20)) : Tx.F("{0} KB", Math.Max(1, bytes / 1024));

    // The packs of `codes`, as files: got as the top of this file says. `progress` 0..1 over them all.
    public static List<string> Fetch(string installDir, IReadOnlyList<string> codes, Action<double, string> progress, Action<string> log)
    {
        var got = new List<string>();
        if (Packs.Count == 0) { log("voices: this setup has none (no voices.json): the new lines are shown, not spoken"); return got; }
        var cache = Path.Combine(installDir, Updater.Folder, Folder);
        Directory.CreateDirectory(cache);
        // (a language no longer chosen: its pack not kept)
        foreach (var old in Directory.GetFiles(cache, "voices-*.zip"))
        {
            var code = Path.GetFileNameWithoutExtension(old)["voices-".Length..];
            if (!codes.Contains(code, StringComparer.OrdinalIgnoreCase)) TryDelete(old);
        }
        foreach (var stale in Directory.GetFiles(cache, "*.part")) TryDelete(stale);

        var wanted = codes.Where(c => Packs.ContainsKey(c)).Select(c => Packs[c]).ToList();
        foreach (var c in codes.Where(c => !Packs.ContainsKey(c))) log($"voices: none in {Find(c)?.English ?? c} with this setup");
        var total = Math.Max(1, wanted.Sum(p => p.Bytes));
        long before = 0;
        var exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? "";
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"LBRA-Setup/{Updater.OwnVersion}");
        foreach (var pack in wanted)
        {
            var name = Find(pack.Code)?.English ?? pack.Code;
            var kept = Path.Combine(cache, pack.File);
            var native = Find(pack.Code)?.Native ?? pack.Code;
            void Report(long done) => progress((before + done) / (double)total, Tx.F("Voices ({0}): {1} of {2}", native, ShownSize(done), ShownSize(pack.Bytes)));
            Report(0);
            if (Matches(kept, pack)) { log($"voices: {name}: {pack.File} kept from before, the same"); got.Add(kept); before += pack.Bytes; continue; }
            // (beside the setup)
            var beside = new[] { Path.Combine(exeDir, pack.File), Path.Combine(exeDir, Folder, pack.File) }
                .FirstOrDefault(p => !string.Equals(Path.GetFullPath(p), Path.GetFullPath(kept), StringComparison.OrdinalIgnoreCase) && Matches(p, pack));
            if (beside is not null)
            {
                Replace(beside, kept, copy: true);
                log($"voices: {name}: {pack.File} from beside the setup ({beside})");
                got.Add(kept); before += pack.Bytes; continue;
            }
            // (downloaded)
            var url = Url(pack.File, log);
            var part = kept + ".part";
            string? why = null;
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                why = Download(http, url, part, pack, Report);
                if (why is null) break;
                TryDelete(part);
                log($"voices: {name}: {url}: {why}{(attempt < 3 ? " -- trying again" : "")}");
                if (attempt < 3) Thread.Sleep(3000 * attempt);
            }
            if (why is null)
            {
                Replace(part, kept, copy: false);
                log($"voices: {name}: {pack.File} downloaded ({Size(pack.Bytes)}, {pack.Clips} clips)");
                got.Add(kept);
            }
            else if (File.Exists(kept))
            {
                log($"voices: {name}: WARNING: the new pack couldn't be got; the one from before used (most of its lines still fit)");
                got.Add(kept);
            }
            else log($"voices: {name}: WARNING: not got -- its new lines are shown, not spoken. Install again later to get them.");
            before += pack.Bytes;
        }
        progress(1, Tx.T("Voices ready"));
        return got;
    }

    private static string Url(string file, Action<string> log)
    {
        var asked = Environment.GetEnvironmentVariable(UrlVariable);
        if (!string.IsNullOrWhiteSpace(asked))
        {
            if (Uri.TryCreate(asked.TrimEnd('/') + "/", UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && uri.IsLoopback)
                return new Uri(uri, file).ToString();
            log($"voices: the test address {asked} refused (http://localhost only): the site's taken");
        }
        return $"{Release}v{Updater.OwnVersion}/{file}";
    }

    // Null: downloaded to `part`, whole and the pack's own bytes. Else why not.
    private static string? Download(HttpClient http, string url, string part, Pack pack, Action<long> report)
    {
        try
        {
            using var response = http.Send(new HttpRequestMessage(HttpMethod.Get, url), HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode) return $"the server said {(int)response.StatusCode} {response.ReasonPhrase}";
            using (var from = response.Content.ReadAsStream())
            using (var to = File.Create(part))
            {
                var buffer = new byte[1 << 16];
                long done = 0, said = 0;
                int n;
                while ((n = from.Read(buffer, 0, buffer.Length)) > 0)
                {
                    to.Write(buffer, 0, n);
                    done += n;
                    if (done - said >= 1 << 20) { report(done); said = done; }
                    if (done > pack.Bytes) return $"longer than the {pack.Bytes:N0} bytes it should be";
                }
            }
            return Matches(part, pack) ? null : "not the pack this setup was built with (its size or SHA-256 differs)";
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            return e.Message;
        }
    }

    private static bool Matches(string path, Pack pack)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length != pack.Bytes) return false;
            using var f = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(f)).Equals(pack.Sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void Replace(string from, string to, bool copy)
    {
        if (copy)
        {
            File.Copy(from, to + ".part", true);
            File.Move(to + ".part", to, true);
        }
        else File.Move(from, to, true);
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
