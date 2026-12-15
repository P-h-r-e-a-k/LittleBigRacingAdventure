using System.IO;
using LBAAssembler.Lba1.Runtime;

namespace LBRAInstaller;

// The games' files the install takes, found before it starts: in the folder chosen, where the game's releases keep the rest, on the game's
// CD image there -- and those found nowhere, in files the player chooses (the user, 2026-12-15: "When we next update the installer we should
// have it manually ask for the location of any files that it can't find and allow the user to select them with a file dialogue"). The setup
// window asks for them before it installs (MainWindow.AskForFiles: a file dialog, the files beside the one chosen found too); a windowless
// install takes them as --lba1-files and --lba2-files; install.json keeps them for the updates (Updater.InstallInfo.Lba1Files, Lba2Files).
// A player's Steam LBA1 (2026-12-15, setup 2026.11.20) gave the five files an LBA1 folder must have (IsLba1Folder) and no BODY.HQR: no
// digger on Polar Island (Twinsen's own car there), nor the Desert race's LBA1 drivers, and nothing said.
internal static partial class GameInstall
{
    // LBA1's files the build reads beyond the five (all taken when found); those it is asked for when found nowhere, what is made from each
    // (Lba1Use): the build's LBA1 readers -- RaceTrackCharacterCars' digger, hovercraft and entrants, HairDryerSalesman, the Temple of Bú's
    // skeletons (TempleHalloween) and creatures (TempleActors, Lba1RuntimeData), the Sendell seal (CitadelLba1Rooms). TEXT, SAMPLES and
    // FLASAMP aren't read by the build; MIDI_MI only stands in for LBA1's CD music (the window asks for that).
    internal static readonly string[] Lba1Wanted =
        { "ANIM.HQR", "BODY.HQR", "FILE3D.HQR", "INVOBJ.HQR", "SAMPLES.HQR", "SPRITES.HQR", "TEXT.HQR", "MIDI_MI.HQR", "FLASAMP.HQR" };
    internal static readonly string[] Lba1Asked = { "BODY.HQR", "ANIM.HQR", "FILE3D.HQR", "INVOBJ.HQR", "SPRITES.HQR" };
    public static string Lba1Use(string file) => file.ToUpperInvariant() switch
    {
        "BODY.HQR" => Tx.T("Polar Island's digger (Twinsen drives his own car there), the hovercraft for hire, the Desert race's drivers from LBA1's islands, the hair dryer salesman, and the Temple of Bú's skeletons and creatures from LBA1"),
        "ANIM.HQR" => Tx.T("the hair dryer salesman, and the Temple of Bú's skeletons and creatures from LBA1"),
        "FILE3D.HQR" => Tx.T("the Temple of Bú's creatures from LBA1"),
        "INVOBJ.HQR" => Tx.T("the hair dryer's model (a tin of bait in its place)"),
        "SPRITES.HQR" => Tx.T("the Sendell seal in Citadel Island's room from LBA1, and the Temple of Bú's pictures from LBA1"),
        _ => "",
    };

    // LBA2's: every data file of its releases (GOG's, the CD's LBA2 folder, Twinsen's Odyssey's -- all the same 42), each needed to play
    internal static readonly string[] Lba2Wanted = new[] { "ANIM.HQR", "ANIM3DS.HQR", "BODY.HQR", "HOLOMAP.HQR", "LBA2.HQR", "LBA_BKG.HQR", "OBJFIX.HQR",
                                                           "RESS.HQR", "SAMPLES.HQR", "SCENE.HQR", "SCREEN.HQR", "SPRIRAW.HQR", "SPRITES.HQR", "TEXT.HQR" }
        .Concat(Islands.SelectMany(i => new[] { i + ".ILE", i + ".OBL" })).ToArray();

    // The two games' files of one name told apart by their entries: LBA1's fewer than this, LBA2's this many or more (retail LBA1's BODY 132,
    // ANIM 516, SPRITES 118, SAMPLES 243, TEXT 140, SCENE 120; LBA2's 469, 2083, 425, 895, 180, 223) -- so LBA2's BODY.HQR chosen for
    // LBA1's, or found under its folder, isn't taken
    private static readonly Dictionary<string, int> Lba2Entries = new(StringComparer.OrdinalIgnoreCase)
        { ["BODY.HQR"] = 300, ["ANIM.HQR"] = 1200, ["SPRITES.HQR"] = 250, ["SAMPLES.HQR"] = 500, ["TEXT.HQR"] = 160, ["SCENE.HQR"] = 170 };
    private static readonly string[] DiscImages = { ".GOG", ".DOT", ".ISO", ".BIN", ".IMG" };

    public sealed class FileSearch
    {
        public readonly Dictionary<string, string> From = new(StringComparer.OrdinalIgnoreCase);    // a file: where it is
        public readonly List<string> Elsewhere = new();                                              // for the log: "X, Y from <folder>"
        public readonly Dictionary<string, string> OnDisc = new(StringComparer.OrdinalIgnoreCase);  // a file: the CD image it is read off
        public readonly List<string> Missing = new();                                                // found nowhere
        public readonly List<string> Refused = new();                                                // for the log: files chosen not taken, why
        public int Own;                                                                              // of From, the folder's own
    }

    // `chosen`: files the player chose (a file, or a CD image), their folders searched too; `kept`: the install's own copy from the last
    // install (LBA1's lba1\ -- the build never writes into it), the last place looked in
    public static FileSearch FindLba1(string lba1, IReadOnlyList<string>? chosen = null, string? kept = null) =>
        Find(lba1, true, Lba1Wanted, chosen, kept);
    public static FileSearch FindLba2(string lba2, IReadOnlyList<string>? chosen = null) => Find(lba2, false, Lba2Wanted, chosen, null);

    private static FileSearch Find(string folder, bool lba1, string[] wanted, IReadOnlyList<string>? chosen, string? kept)
    {
        var found = new FileSearch();
        var own = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try { foreach (var f in Directory.GetFiles(folder)) own.Add(Path.GetFileName(f)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        foreach (var name in wanted.Where(own.Contains)) found.From[name] = Path.Combine(folder, name);
        found.Own = found.From.Count;
        bool Done() => wanted.All(found.From.ContainsKey);
        // (the files chosen, by name, then the folders they're in -- each with its release's folders)
        var chosenFiles = (chosen ?? Array.Empty<string>()).Where(File.Exists).ToList();
        foreach (var f in (chosen ?? Array.Empty<string>()).Where(f => !File.Exists(f))) found.Refused.Add($"{f}: not there");
        var named = chosenFiles.Where(f => !IsDiscImage(f) && wanted.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)
                                           && !found.From.ContainsKey(Path.GetFileName(f))).ToList();
        foreach (var f in named.Where(f => !Ours(f, lba1)))
            found.Refused.Add($"{f}: " + (Entries(f) <= 0 ? "not an HQR file" : $"{(lba1 ? "LBA2's" : "LBA1's")} ({Entries(f)} entries)"));
        var got = named.Where(f => Ours(f, lba1)).ToList();
        foreach (var f in got) found.From[Path.GetFileName(f).ToUpperInvariant()] = f;
        if (got.Count > 0) found.Elsewhere.Add($"{string.Join(", ", got.Select(Path.GetFileName))} chosen ({string.Join("; ", got.Select(Path.GetDirectoryName).Distinct())})");
        if (Done()) return found;
        var places = chosenFiles.Select(f => Path.GetDirectoryName(Path.GetFullPath(f))!).Distinct(StringComparer.OrdinalIgnoreCase)
            .SelectMany(d => new[] { d }.Concat(Places(d, lba1, deep: false))).Concat(Places(folder, lba1, deep: true)).ToList();
        if (kept is not null && Directory.Exists(kept)) places.Add(kept);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(folder).TrimEnd('\\', '/') };
        foreach (var dir in places)
        {
            if (Done()) break;
            if (!seen.Add(Path.GetFullPath(dir).TrimEnd('\\', '/'))) continue;
            var here = wanted.Where(n => !found.From.ContainsKey(n) && File.Exists(Path.Combine(dir, n)) && Ours(Path.Combine(dir, n), lba1)).ToList();
            foreach (var n in here) found.From[n] = Path.Combine(dir, n);
            if (here.Count > 0) found.Elsewhere.Add($"{string.Join(", ", here)} from {(kept is not null && Same(dir, kept) ? "the last install's copy" : dir)}");
        }
        // (the rest off a CD image: one chosen, then those in the folder and its release's)
        var images = chosenFiles.Where(IsDiscImage).Concat(new[] { folder }.Concat(places).SelectMany(ImagesIn)).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var image in images)
        {
            var left = wanted.Where(n => !found.From.ContainsKey(n) && !found.OnDisc.ContainsKey(n)).ToList();
            if (left.Count == 0) break;
            foreach (var n in OnImage(image, left, lba1)) found.OnDisc[n] = image;
        }
        found.Missing.AddRange(wanted.Where(n => !found.From.ContainsKey(n) && !found.OnDisc.ContainsKey(n)));
        return found;
    }

    // Where else a release keeps its files: its folder (the one chosen, or the one it is in when one of its data folders was chosen), those
    // data folders -- LBA1's Classic (Steam's and GOG's) its game in Common\, TEXT.HQR in CommonClassic\, the DOS game whole in
    // Speedrun\Windows\; LBA2's CD copy in LBA2\ -- then (`deep`: not for a file the player chose, which may be anywhere) every folder
    // under it with an HQR, three deep
    private static IEnumerable<string> Places(string folder, bool lba1, bool deep)
    {
        var dir = Path.GetFullPath(folder).TrimEnd('\\', '/');
        var subs = lba1 ? new[] { "Common", "CommonClassic", Path.Combine("Common", "Fla"), Path.Combine("Speedrun", "Windows") }
                        : new[] { "Common", "CommonClassic", "LBA2" };
        var root = dir;
        foreach (var sub in subs)
            if (dir.EndsWith(Path.DirectorySeparatorChar + sub, StringComparison.OrdinalIgnoreCase)) { root = dir[..^(sub.Length + 1)]; break; }
        foreach (var sub in new[] { "" }.Concat(subs))
        {
            var d = sub.Length == 0 ? root : Path.Combine(root, sub);
            if (Directory.Exists(d)) yield return d;
        }
        var level = new List<string> { root };
        for (var depth = 0; deep && depth < 3 && level.Count > 0; depth++)
        {
            var next = new List<string>();
            foreach (var d in level)
            {
                try { next.AddRange(Directory.GetDirectories(d)); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            foreach (var d in next)
            {
                bool any;
                try { any = Directory.EnumerateFiles(d, "*.HQR").Any(); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
                if (any) yield return d;
            }
            level = next;
        }
    }

    internal static bool IsDiscImage(string path)
    {
        try { return DiscImages.Contains(Path.GetExtension(path).ToUpperInvariant()) && new FileInfo(path).Length > 100_000_000; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private static IEnumerable<string> ImagesIn(string dir)
    {
        try { return Directory.GetFiles(dir).Where(IsDiscImage).ToList(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return Array.Empty<string>(); }
    }

    // Which of `names` a CD image has, the game's own (a raw MODE1 image: GOG's LBA.GOG and LBA2.GOG, the Classic's Speedrun\Windows\LBA.DOT,
    // a copy named .iso, a rip's .bin/.img): LBA2's in its LBA2 folder, LBA1's anywhere on it
    private static List<string> OnImage(string image, IReadOnlyCollection<string> names, bool lba1, string? writeTo = null)
    {
        var taken = new List<string>();
        try
        {
            using var disc = new Lba1Iso(image);
            var onDisc = disc.Files.Where(f => lba1 || f.Path.StartsWith("/LBA2/", StringComparison.OrdinalIgnoreCase) && f.Path.Count(c => c == '/') == 2)
                .GroupBy(f => Path.GetFileName(f.Path).ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
            foreach (var name in names)
            {
                if (!onDisc.TryGetValue(name.ToUpperInvariant(), out var entry)) continue;
                var bytes = disc.Read(entry);
                if (!Ours(name, Entries(bytes, bytes.Length), lba1)) continue;
                if (writeTo is not null) File.WriteAllBytes(Path.Combine(writeTo, name), bytes);
                taken.Add(name);
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or EndOfStreamException) { }
        return taken;
    }

    // The files a search found on CD images, written into `target`; those written
    private static List<string> FromDiscs(FileSearch found, string target, bool lba1) =>
        found.OnDisc.GroupBy(f => f.Value, StringComparer.OrdinalIgnoreCase)
            .SelectMany(g => OnImage(g.Key, g.Select(f => f.Key).ToList(), lba1, target)).ToList();

    // An HQR's entries (its first offset says how many), -1: not an HQR
    private static int Entries(ReadOnlySpan<byte> start, long length)
    {
        if (start.Length < 8) return -1;
        var first = BitConverter.ToUInt32(start[..4]);
        return first >= 8 && first % 4 == 0 && first <= length ? (int)(first / 4) - 1 : -1;
    }
    private static int Entries(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            var start = new byte[8];
            if (file.Read(start, 0, 8) < 8) return -1;
            return Entries(start, file.Length);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return -1; }
    }

    // Whether a file of that name is the game's, not the other one's (Lba2Entries); islands' .ILE and .OBL aren't HQRs
    private static bool Ours(string path, bool lba1)
    {
        var name = Path.GetFileName(path);
        return !name.EndsWith(".HQR", StringComparison.OrdinalIgnoreCase) || Ours(name, Entries(path), lba1);
    }
    private static bool Ours(string name, int entries, bool lba1)
    {
        if (!name.EndsWith(".HQR", StringComparison.OrdinalIgnoreCase)) return true;
        if (entries <= 0) return false;
        return !Lba2Entries.TryGetValue(name, out var most) || (lba1 ? entries < most : entries >= most);
    }

    // What's wrong with the files the player chose for those `missing` (the window says it), or null: some of them are good. A file not
    // missing is passed over (a whole folder's files chosen); a CD image must have one of them on it.
    public static string? ChosenProblem(IReadOnlyList<string> files, IReadOnlyCollection<string> missing, bool lba1)
    {
        var useful = 0;
        foreach (var file in files)
        {
            if (IsDiscImage(file))
            {
                if (OnImage(file, missing, lba1).Count == 0) return Tx.F("{0} has none of the files missing on it.", file);
                useful++;
                continue;
            }
            var name = Path.GetFileName(file);
            if (!missing.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
            if (name.EndsWith(".HQR", StringComparison.OrdinalIgnoreCase) && Entries(file) <= 0) return Tx.F("{0} can't be read as one of the game's files.", file);
            if (!Ours(file, lba1))
                return lba1 ? Tx.F("{0} is Little Big Adventure 2's, not Little Big Adventure's.", file) : Tx.F("{0} is Little Big Adventure's, not Little Big Adventure 2's.", file);
            useful++;
        }
        return useful > 0 ? null : Tx.F("None of the files chosen is one of those missing: {0}.", string.Join(", ", missing));
    }

    // LBA1's files into the install's lba1\ folder: the chosen folder's own *.HQR, then those of LBA1's the build reads that it hasn't
    // (FindLba1), what is still missing said -- the game's check tells the player what the build leaves out (LBA Assembler's
    // BuildCheck.Lba1Parts)
    private static void Lba1Files(string lba1, string target, IReadOnlyList<string>? chosen, Action<string> log)
    {
        var found = FindLba1(lba1, chosen, target);
        int copied = 0, own = 0;
        foreach (var path in Directory.GetFiles(lba1, "*.HQR"))
        {
            var stem = Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
            if (stem.StartsWith("ORIG") || stem.StartsWith('_') || found.From.ContainsKey(Path.GetFileName(path))) continue;
            CopyPlain(path, Path.Combine(target, Path.GetFileName(path).ToUpperInvariant()));
            copied++; own++;
        }
        foreach (var (name, path) in found.From)
        {
            var to = Path.Combine(target, name);
            if (Same(path, to)) continue;   // (the last install's copy, there already)
            CopyPlain(path, to);
            copied++;
            if (Same(Path.GetDirectoryName(path)!, lba1)) own++;
        }
        var disc = FromDiscs(found, target, true);
        if (disc.Count > 0) found.Elsewhere.Add($"{string.Join(", ", disc)} from its CD image {string.Join(", ", found.OnDisc.Values.Distinct())}");
        copied += disc.Count;
        var missing = found.Missing.Concat(found.OnDisc.Keys.Except(disc, StringComparer.OrdinalIgnoreCase)).ToList();
        log($"LBA1: {copied} files copied" + (found.Elsewhere.Count > 0 ? $" ({own} from its folder; {string.Join("; ", found.Elsewhere)})" : ""));
        if (found.Refused.Count > 0) log($"LBA1: files chosen not taken -- {string.Join("; ", found.Refused)}");
        var needed = missing.Where(n => Lba1Asked.Contains(n, StringComparer.OrdinalIgnoreCase)).ToList();
        if (needed.Count > 0)
            log($"LBA1: WARNING: not in its folder ({lba1}), nor in the folders of its release, nor on a CD image there, nor chosen: {string.Join(", ", needed)} -- " +
                "what the build makes from them is left out (the game's check says what)");
        if (missing.Count > needed.Count) log($"LBA1: not found, and not needed by the build: {string.Join(", ", missing.Except(needed))}");
    }
}
