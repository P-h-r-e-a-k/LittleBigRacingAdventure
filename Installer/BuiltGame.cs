using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LBAAssembler.Terrain;

namespace LBRAInstaller;

// The race tracks as the last install built them, so that an install over it whose build would come out the same doesn't build them again
// (the user, 2026-12-29: "work out how we can optimise the updater so it doesn't remake islands that aren't changed, currently updating
// is very slow"). The build takes minutes and many updates change nothing it is made from: the engine, the setup, a voice.
//
// Update\built.json says what the build was made from and what it made:
//   - Stamp: the build's own code -- every method of LBA Assembler's in this setup, read from the program itself (BuildMemo.Code), with
//     the environment variables it asks for -- the files the setup carries for it (the tracks' plans, the sounds, the films, the 1996
//     demo's rooms), the editor's settings where there are any, the player's shared tracks, the islands built. Nobody keeps a list of
//     what changed: a build made from the same things has the same stamp;
//   - Given: the SHA-256 of every file in the game's folder when the build began -- LBA2's and LBA1's, as the install copied them in;
//   - Files: every file the build wrote or changed, with its length and SHA-256, and Gone, those it took away;
//   - Later: the files the rest of the install wrote after it (the engine, the race files, the voices): no part of what the build is given;
//   - what the build said: its log, its summary, the problems its check left.
// An install over it first moves the built files out of the way, to Update\built (MoveAside), and copies the games' files in as ever:
// the folder is then as a new install's is at that point. If the stamp is the same, the files there are the ones written down and every
// built file is still whole -- its SHA-256 the one written down -- the built files are moved back and the build is left out (PutBack).
// Anything else -- a setup whose build changed, another LBA2, a file of the game's gone or changed by hand or by a disk fault, a record
// that can't be read -- and the build runs as it always has, from the copies.
internal static class BuiltGame
{
    private const string RecordFile = "built.json";
    private const string AsideFolder = "built";
    private const string KeptFolder = "built-kept";
    private const int Format = 1;
    // (a file this long is a disc image: told by its length and its date, not read through)
    private const long Big = 100_000_000;

    public sealed record Entry(string Path, long Length, string Sha);
    public sealed class Record
    {
        public int Format { get; set; }
        public string Stamp { get; set; } = "";
        public Dictionary<string, string> Given { get; set; } = new();
        public List<string> Later { get; set; } = new();
        public List<Entry> Files { get; set; } = new();
        public List<string> Gone { get; set; } = new();
        public string Summary { get; set; } = "";
        public int ProblemsLeft { get; set; }
        public List<string> Log { get; set; } = new();
        public double Seconds { get; set; }
        // why the next install can't use it (a built file the rest of the install changed: its built form is gone), or null
        public string? NotAgain { get; set; }
    }

    private static string RecordPath(string target) => Path.Combine(target, Updater.Folder, RecordFile);
    private static string Aside(string target) => Path.Combine(target, Updater.Folder, AsideFolder);

    private static string Kept(string target) => Path.Combine(target, Updater.Folder, KeptFolder);

    // A file the build made that the rest of the install is about to change: a copy of it as the build left it, in Update\built-kept,
    // for an install that leaves the build out to start from. Called by whatever of the install writes to such a file; one that isn't
    // (a new change to a built file, this call forgotten) is found at the install's end, and the next install builds -- Save.
    public static void Keep(string target, string file)
    {
        var kept = Path.Combine(Kept(target), Path.GetRelativePath(target, file));
        Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
        File.Copy(file, kept, true);
    }

    public static Record? Load(string target)
    {
        try
        {
            if (!File.Exists(RecordPath(target))) return null;
            var record = JsonSerializer.Deserialize<Record>(File.ReadAllText(RecordPath(target)));
            return record is { Format: Format } ? record : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { return null; }
    }

    // Before the install copies anything in: the files the earlier build made, moved out of the way -- to be put back should the build be
    // left out. (One already there from an install that stopped half way stays: the file in the game's folder is a copy by now.)
    public static void MoveAside(string target, Record? record)
    {
        if (record is null) return;
        foreach (var entry in record.Files)
        {
            var from = Path.Combine(target, entry.Path);
            var aside = Path.Combine(Aside(target), entry.Path);
            if (!File.Exists(from) || File.Exists(aside)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(aside)!);
            File.Move(from, aside);
        }
    }

    private static IEnumerable<string> GameFiles(string target)
    {
        var skip = new[] { Path.Combine(target, "User") + Path.DirectorySeparatorChar, Path.Combine(target, Updater.Folder) + Path.DirectorySeparatorChar };
        // (nor the setup's own log, written all the while)
        return Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories).Where(f => !skip.Any(s => f.StartsWith(s, StringComparison.OrdinalIgnoreCase)))
            .Where(f => !string.Equals(f, Path.Combine(target, "setup.log"), StringComparison.OrdinalIgnoreCase));
    }

    // (each file's length and date when Snapshot last read it through: one with both still the same hasn't been written to since)
    private static readonly Dictionary<string, (long Length, long Ticks)> read = new(StringComparer.OrdinalIgnoreCase);

    // Every file of the game -- not the player's (User\) nor the updater's (Update\) -- with its length and SHA-256
    public static Dictionary<string, (long Length, string Sha)> Snapshot(string target)
    {
        var files = GameFiles(target).ToList();
        var found = new (long, string)[files.Count];
        var dates = new (long, long)[files.Count];
        Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Environment.ProcessorCount) }, i =>
        {
            // (the date first: a file written to while it is read keeps a date older than its last change, and counts as changed)
            var info = new FileInfo(files[i]);
            dates[i] = (info.Length, info.LastWriteTimeUtc.Ticks);
            found[i] = Sum(files[i]);
        });
        var snapshot = new Dictionary<string, (long, string)>(StringComparer.OrdinalIgnoreCase);
        lock (read)
            for (var i = 0; i < files.Count; i++)
            {
                snapshot[Path.GetRelativePath(target, files[i])] = found[i];
                read[files[i]] = dates[i];
            }
        return snapshot;
    }

    // The files written, made or taken away since the folder was as `then` says: told by their lengths and dates, and one of `then`'s
    // whose date changed read through to see whether what is in it did
    private static HashSet<string> Since(string target, Dictionary<string, (long Length, string Sha)> then)
    {
        var changed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var there = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in GameFiles(target))
        {
            var path = Path.GetRelativePath(target, file);
            there.Add(path);
            var info = new FileInfo(file);
            bool asRead;
            lock (read) asRead = read.TryGetValue(file, out var was) && was == (info.Length, info.LastWriteTimeUtc.Ticks);
            if (!then.TryGetValue(path, out var sum)) changed.Add(path);
            else if (!asRead && Sum(file) != sum) changed.Add(path);
        }
        changed.UnionWith(then.Keys.Where(k => !there.Contains(k)));
        return changed;
    }

    private static (long Length, string Sha) Sum(string file)
    {
        var info = new FileInfo(file);
        if (info.Length >= Big) return (info.Length, $"big {info.Length} {info.LastWriteTimeUtc.Ticks}");
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);
        return (stream.Length, Convert.ToHexString(SHA256.HashData(stream)));
    }

    // What the build is asked for besides: the islands, the player's shared tracks, and the folder LBA1's music is looked for in
    // (outside the game's folder: by its files' names, lengths and dates)
    private static string Asked(string target, IEnumerable<string> islands)
    {
        var text = new StringBuilder();
        foreach (var island in islands) text.Append("island|").Append(island).Append('\n');
        var shared = SharedTracks.Folder(target);
        if (Directory.Exists(shared))
            foreach (var file in Directory.GetFiles(shared, "*", SearchOption.AllDirectories).OrderBy(f => f.ToUpperInvariant(), StringComparer.Ordinal))
                text.Append("shared|").Append(Path.GetRelativePath(shared, file).ToUpperInvariant()).Append('|').Append(Sum(file).Sha).Append('\n');
        if (Environment.GetEnvironmentVariable(LBAAssembler.Terrain.Temple.TempleMusic.EnvDirectory) is { Length: > 0 } music && Directory.Exists(music))
            foreach (var file in Directory.GetFiles(music).OrderBy(f => f.ToUpperInvariant(), StringComparer.Ordinal))
                text.Append("music|").Append(file.ToUpperInvariant()).Append('|').Append(new FileInfo(file).Length).Append('|').Append(File.GetLastWriteTimeUtc(file).Ticks).Append('\n');
        return text.ToString();
    }

    // The editor's settings as the build could read them: all but what only its windows go by -- where they stood last is written each
    // time one is closed, and every update after the editor was used would have built all the tracks again. One not named here counts.
    private static readonly string[] WindowsOnly =
    {
        nameof(LBAAssembler.EditorSettings.WindowPositions), nameof(LBAAssembler.EditorSettings.Theme), nameof(LBAAssembler.EditorSettings.HighlightSelection),
        nameof(LBAAssembler.EditorSettings.CheckForUpdates), nameof(LBAAssembler.EditorSettings.SkippedUpdate), nameof(LBAAssembler.EditorSettings.Lba1Audio),
        nameof(LBAAssembler.EditorSettings.Lba2Audio), nameof(LBAAssembler.EditorSettings.UndoMaxSteps), nameof(LBAAssembler.EditorSettings.UndoMaxMegabytes),
    };
    private static string EditorsSettings()
    {
        var settings = JsonSerializer.SerializeToNode(LBAAssembler.EditorSettings.Current)!.AsObject();
        foreach (var name in WindowsOnly) settings.Remove(name);
        return settings.ToJsonString();
    }

    // What the build is: its code and what the setup carries for it. Null where that can't be told (the build then runs).
    public static string? Stamp(string target, IEnumerable<string> islands, Action<string> log)
    {
        try
        {
            // (each part its own sum, so that the log can say which of them is another one: Another. LBRA_BUILD_STAMP names a file for
            // every single thing counted, to compare two setups by)
            var told = Environment.GetEnvironmentVariable("LBRA_BUILD_STAMP") is { Length: > 0 } ? new List<string>() : null;
            static string Part(string name, byte[] sum) => $"{name} {Convert.ToHexString(sum)[..32]}";
            // (every namespace of the program's but the setup's own: the setup's code is the windows, the copying, the updates -- what it
            // asks of the build is counted below)
            var code = BuildMemo.Code.Everything(space => !space.StartsWith("LBRAInstaller", StringComparison.Ordinal) && !space.StartsWith("XamlGeneratedNamespace", StringComparison.Ordinal), told);
            // (what the setup carries: every file built into it and into the films' library but the game's own -- the engine, the pictures,
            // the ghosts, the arcade games, the voices' list, the setup's words: the install puts those in whether the build runs or not)
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var assembly in new[] { typeof(BuiltGame).Assembly, typeof(LBRAFilms.FilmLibrary).Assembly })
                foreach (var name in assembly.GetManifestResourceNames().OrderBy(n => n, StringComparer.Ordinal))
                {
                    if (name == "engine.exe" || name == "voices.json" || name == "SETUPTX.TXT" || name.StartsWith("game/", StringComparison.Ordinal) || name.StartsWith("art/", StringComparison.Ordinal)
                        || name.EndsWith(".g.resources", StringComparison.Ordinal) || name.EndsWith(".baml", StringComparison.Ordinal)) continue;
                    using var stream = assembly.GetManifestResourceStream(name);
                    if (stream is null) continue;
                    hash.AppendData(Encoding.UTF8.GetBytes(name + "\n"));
                    var sum = SHA256.HashData(stream);
                    hash.AppendData(sum);
                    told?.Add($"carried {name} = {Convert.ToHexString(sum)}");
                }
            var carried = hash.GetHashAndReset();
            // (the editor's settings, on a PC that has LBA Assembler too: the build reads the racing suit's name from them)
            var settings = EditorsSettings();
            var asked = $"private cars {RaceTrackService.PrivateCars}\n" + Asked(target, islands);
            told?.Add(settings); told?.Add(asked);
            if (told is not null) File.WriteAllLines(Environment.GetEnvironmentVariable("LBRA_BUILD_STAMP")!, told);
            return string.Join(", ", Part("the build's code", code), Part("what the setup carries", carried),
                Part("LBA Assembler's settings", SHA256.HashData(Encoding.UTF8.GetBytes(settings))), Part("the tracks or the music", SHA256.HashData(Encoding.UTF8.GetBytes(asked))));
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or NotSupportedException or JsonException)
        {
            log($"the race tracks: what the build is made of can't be told ({e.Message}): they are built");
            return null;
        }
    }

    // What the build is given: every file in the folder as the build begins (`now`) -- but not one that an earlier install's build or
    // the rest of it left there (`others`) and this install's copying didn't touch (as it was at `start`): the build makes those anew
    private static Dictionary<string, string> Given(Dictionary<string, (long Length, string Sha)> start, Dictionary<string, (long Length, string Sha)> now, IEnumerable<string> others)
    {
        var left = others.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, sum) in now)
            if (!left.Contains(path) || !start.TryGetValue(path, out var was) || was != sum) given[path] = sum.Sha;
        return given;
    }

    // Which parts of two stamps aren't the same
    private static string Another(string before, string now)
    {
        var had = before.Split(", ").ToHashSet(StringComparer.Ordinal);
        return string.Join(", ", now.Split(", ").Where(p => !had.Contains(p)).Select(p => p[..p.LastIndexOf(' ')]));
    }

    // The build left out: true when the record is of this very build and every file it made is there, whole -- those moved aside put
    // back. False, and the build is to run.
    // `asItWas`: in an update, the folder the game as it was is kept in (Updater.KeepGame): the built files are there, and are copied
    // from it -- it stays whole, for an update that fails later to put back.
    public static bool PutBack(string target, Record? record, string? stamp, Dictionary<string, (long Length, string Sha)> start, Dictionary<string, (long Length, string Sha)> now,
                               string? asItWas, Action<string> log)
    {
        if (record is null) { log("the race tracks: no record of an earlier build here: they are built"); return false; }
        if (stamp is null) return false;
        if (record.NotAgain is { } why) { log($"the race tracks: the earlier build can't be used again ({why}): they are built"); return false; }
        if (record.Stamp != stamp) { log($"the race tracks: not as they were for the build before: {Another(record.Stamp, stamp)}: they are built"); return false; }
        var given = Given(start, now, record.Files.Select(f => f.Path).Concat(record.Gone).Concat(record.Later));
        var other = given.Where(g => !record.Given.TryGetValue(g.Key, out var was) || was != g.Value).Select(g => g.Key)
            .Concat(record.Given.Keys.Where(k => !given.ContainsKey(k))).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        if (other.Count > 0)
        {
            log($"the race tracks: {other.Count} of the files they are built from aren't those of the earlier build ({string.Join(", ", other.Take(5))}{(other.Count > 5 ? ", ..." : "")}): they are built");
            return false;
        }
        var aside = Aside(target);
        var moves = new List<(string From, string To)>();
        var copies = new List<(string From, string To)>();
        foreach (var entry in record.Files)
        {
            var set = Path.Combine(aside, entry.Path);
            var was = asItWas is null ? null : Path.Combine(asItWas, entry.Path);
            // (one the rest of the install changed after the build: the copy kept of it as the build left it)
            var keptCopy = Path.Combine(Kept(target), entry.Path);
            (long Length, string Sha) sum;
            try
            {
                if (File.Exists(keptCopy)) { sum = Sum(keptCopy); copies.Add((keptCopy, Path.Combine(target, entry.Path))); }
                else if (File.Exists(set)) { sum = Sum(set); moves.Add((set, Path.Combine(target, entry.Path))); }
                else if (was is not null && File.Exists(was)) { sum = Sum(was); copies.Add((was, Path.Combine(target, entry.Path))); }
                else if (!now.TryGetValue(entry.Path, out sum)) { log($"the race tracks: {entry.Path} of the earlier build is gone: they are built"); return false; }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log($"the race tracks: {entry.Path} of the earlier build can't be read ({e.Message}): they are built"); return false; }
            if (sum.Length != entry.Length || sum.Sha != entry.Sha) { log($"the race tracks: {entry.Path} isn't as the earlier build made it: they are built"); return false; }
        }
        foreach (var (from, to) in moves)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Move(from, to, true);
        }
        foreach (var (from, to) in copies)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(from, to, true);
        }
        // (just read through, every one: Save has no need to read them again to know they are as the build made them)
        lock (read)
            foreach (var (_, to) in moves.Concat(copies))
            {
                var info = new FileInfo(to);
                read[to] = (info.Length, info.LastWriteTimeUtc.Ticks);
            }
        foreach (var gone in record.Gone)
            if (File.Exists(Path.Combine(target, gone))) File.Delete(Path.Combine(target, gone));
        Forget(target, recordToo: false);
        log($"the race tracks: as the earlier build made them -- the same build, from the same {given.Count} files, and its {record.Files.Count} files all there, whole: not built again (it took {record.Seconds:0} s)");
        return true;
    }

    // The folder as the build left it, from the folder it began with: for a build left out, without reading the files again
    public static Dictionary<string, (long Length, string Sha)> After(Record record, Dictionary<string, (long Length, string Sha)> now)
    {
        var after = new Dictionary<string, (long Length, string Sha)>(now, StringComparer.OrdinalIgnoreCase);
        foreach (var entry in record.Files) after[entry.Path] = (entry.Length, entry.Sha);
        foreach (var gone in record.Gone) after.Remove(gone);
        return after;
    }

    // The files set aside are of no more use (the build runs, or they are back): gone; and with `recordToo` the record of a build that
    // is about to be replaced
    public static void Forget(string target, bool recordToo)
    {
        try
        {
            if (Directory.Exists(Aside(target))) Directory.Delete(Aside(target), true);
            if (recordToo && Directory.Exists(Kept(target))) Directory.Delete(Kept(target), true);
            if (recordToo && File.Exists(RecordPath(target))) File.Delete(RecordPath(target));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    // A build done: what it made, from the folder before it and after it
    public static Record Made(Dictionary<string, (long Length, string Sha)> before, Dictionary<string, (long Length, string Sha)> after, string stamp,
                              string summary, int problemsLeft, List<string> buildLog, double seconds) => new()
    {
        Format = Format, Stamp = stamp, Summary = summary, ProblemsLeft = problemsLeft, Log = buildLog, Seconds = seconds,
        Files = after.Where(a => !before.TryGetValue(a.Key, out var was) || was != a.Value).Select(a => new Entry(a.Key, a.Value.Length, a.Value.Sha)).OrderBy(e => e.Path, StringComparer.OrdinalIgnoreCase).ToList(),
        Gone = before.Keys.Where(k => !after.ContainsKey(k)).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList(),
    };

    // The install done: the record written, with what the build was given (`start`: the folder before anything was copied in, `given`
    // as the build began, `after` as it ended) and what the rest of the install wrote since. A built file the rest of the install changed
    // can't be had again as the build made it: the next install builds.
    public static void Save(string target, Record record, Dictionary<string, (long Length, string Sha)> start, Dictionary<string, (long Length, string Sha)> given,
                            Dictionary<string, (long Length, string Sha)> after, Action<string> log)
    {
        try
        {
            var later = Since(target, after);
            record.NotAgain = null;
            var kept = new List<Entry>();
            foreach (var entry in record.Files)
            {
                // (taken away since -- the originals the build keeps beside its files while it works: no part of the game)
                if (!File.Exists(Path.Combine(target, entry.Path))) continue;
                if (later.Contains(entry.Path))
                {
                    var keptCopy = Path.Combine(Kept(target), entry.Path);
                    if (!File.Exists(keptCopy) || Sum(keptCopy) != (entry.Length, entry.Sha)) record.NotAgain ??= $"{entry.Path} was changed after the build, and not kept as the build left it";
                }
                kept.Add(entry);
            }
            record.Files = kept;
            record.Later = record.Later.Concat(later).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
            record.Given = Given(start, given, record.Files.Select(f => f.Path).Concat(record.Gone).Concat(record.Later));
            Directory.CreateDirectory(Path.GetDirectoryName(RecordPath(target))!);
            File.WriteAllText(RecordPath(target) + ".tmp", JsonSerializer.Serialize(record));
            File.Move(RecordPath(target) + ".tmp", RecordPath(target), true);
            log(record.NotAgain is { } why
                ? $"the race tracks: the next install builds them again whatever it is ({why})"
                : $"the race tracks: {kept.Count} built files written down ({kept.Sum(e => e.Length) / (1024 * 1024)} MB): an install over this one whose build is the same leaves them as they are");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Forget(target, recordToo: true);
            log($"the race tracks: not written down ({e.Message}): the next install builds them again");
        }
    }
}
