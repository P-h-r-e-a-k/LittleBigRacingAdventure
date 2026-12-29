using System.Globalization;
using System.IO;
using System.Text;
using LBAAssembler;
using LBAAssembler.Terrain;

namespace LBRAInstaller;

// Installing the game into a folder of its own:
//   1. LBA2's data copied in: its HQRs, its islands, its disc image and music, its voices and videos -- each file as the retail game has it
//      (where the folder has a race track build's kept original, *.before-racetrack, that one);
//   2. LBA1's data copied in, to lba1\ (the Temple of Bú is made from its scenes);
//   3. the race tracks built into the copy (LBA Assembler's race track build: RaceTrackService.Build) -- Track select's fifteen tracks
//      (Tracks, since 2026-10-22) and the Temple of Bú's Halloween race;
//   4. the game: LBA Assembler's engine as the game's exe, its race files for each special track (specials\) and each of Track select's
//      (tracks\), the cars to choose from -- the specials' car page's (car=) and Track select's car grid's, every car (gridcar=) -- and the
//      menu (RACEGAME.TXT), and portable.txt (its saves and settings beside it);
//   5. the updater: this setup copied to Update\, what it installed from in Update\install.json (Updater.Record).
// What the build made from the player's own files is checked as the game will use it (LBA Assembler's BuildCheck: the build's own check,
// its "CHECK:" lines in setup.log, and here the race files' and the menu's bodies and animations); Run returns how many problems it
// couldn't mend, for the window to say so (the user, 2026-12-15: "I've had a report of the hairdryer salesman being invisible, but still
// responding if Twinsen talks to him. This is possibly related to the report we had a while ago of the tractor not appearing on Polar
// Island, we should update the installer to detect if something isn't correctly created from the source data to prevent these issues,
// unfortunately I don't have log files for either issue").
// The player's User\ folder (saves, settings, best laps) is never touched: an install over an install -- an update -- keeps it.
internal static partial class GameInstall
{
    // (LBRA.exe since 2026-10-19 -- the user: "this needs to be 'Little Big Racing Adventure.exe' or 'LBRA.exe'"; an install over one
    // made before takes the old exe away and moves the desktop shortcut to the new one)
    public const string GameExe = "LBRA.exe";
    public const string OldGameExe = "Little Big Halloween Racing Adventure.exe";
    // (the name since 2026-11-25 -- the user chose "Little Big Racing Adventure" for a year-round look; the Halloween edition's name before,
    // kept for its desktop shortcut: Updater renames it)
    public const string Title = "Little Big Racing Adventure";
    public const string OldTitle = "Little Big Halloween Racing Adventure";
    public const string WindowTitle = "Little Big Racing Adventure";
    public const string MenuFile = "RACEGAME.TXT";
    public const string Lba1Folder = "lba1";
    public const string SpecialsFolder = "specials";

    // LBA2's islands as the retail game has them (anything else of the folder's -- a user's copies -- left behind)
    private static readonly string[] Islands = { "ASCENCE", "CELEBRA2", "CELEBRAT", "CITABAU", "CITADEL", "DESERT", "EMERAUDE", "ILOTCX", "KNARTAS", "MOON", "MOSQUIBE", "OTRINGAL", "PLATFORM", "SOUSCELB" };
    // ... its disc image and music, and the folders of its voices, videos and music
    private static readonly string[] DiscExtensions = { ".ISO", ".GOG", ".OGG", ".CUE", ".BIN", ".DAT" };
    private static readonly string[] DataFolders = { "VOX", "VIDEO", "MUSIC" };
    private const string Kept = ".before-racetrack";

    // The LBA2 CD's movie bank in a drive now (LBA2\VIDEO\VIDEO.HQR, or VIDEO\VIDEO.HQR at its root), or null -- as the game looks for it
    private static string? CdVideos()
    {
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.CDRom && d.IsReady))
            foreach (var place in new[] { Path.Combine("LBA2", "VIDEO", "VIDEO.HQR"), Path.Combine("VIDEO", "VIDEO.HQR") })
                if (File.Exists(Path.Combine(drive.RootDirectory.FullName, place))) return Path.Combine(drive.RootDirectory.FullName, place);
        return null;
    }

    // The specials: the special tracks' islands, their names in the menu, their race files' names (specials\<file>.txt, <file>_trial.txt)
    public static readonly (RaceTrackIsland Island, string Name, string File)[] Specials =
    {
        (RaceTrackIsland.Temple, "Halloween Temple of Bu", "temple"),
        (RaceTrackIsland.Harvest, "Thanksgiving: The Long Table", "harvest"),
    };

    // Track select's tracks (2026-10-22 -- the user: "Pull all tracks into LBRA under Track select, but temporarily password gate them with
    // the password 1234", in this order): the island file each is raced on (RaceTrackService.RaceFor picks its track by it -- Citadel
    // Island's two files each carry one, built together: the storm track in CITADEL, the town circuit in CITABAU), the island built for it,
    // its name in the menu and its race files' names (tracks\<file>.txt, <file>_trial.txt). Not the old moon nor Sendell's Well; the Temple
    // of Bú stays a special.
    public const string TracksFolder = "tracks";
    public const string TracksCode = "1234";
    public static readonly (string IleFile, RaceTrackIsland Island, string Name, string File)[] Tracks =
    {
        ("POLAR.ILE", RaceTrackIsland.Polar, "Polar Island", "polar"),
        ("CITADEL.ILE", RaceTrackIsland.Citadel, "Citadel 1", "citadel"),
        ("CITABAU.ILE", RaceTrackIsland.Citadel, "Citadel 2", "citabau"),
        ("DESERT.ILE", RaceTrackIsland.Desert, "Desert Island", "desert"),
        ("EMERAUDE.ILE", RaceTrackIsland.Emerald, "Emerald Moon", "emeraude"),
        ("OTRINGAL.ILE", RaceTrackIsland.Otringal, "Otringal", "otringal"),
        ("CELEBRAT.ILE", RaceTrackIsland.CelebrationLava, "Celebration 1", "celebrat"),
        ("KNARTAS.ILE", RaceTrackIsland.Knartas, "Island of the Francos", "knartas"),
        ("ASCENCE.ILE", RaceTrackIsland.Elevator, "The Elevator Platform", "ascence"),
        ("PLATFORM.ILE", RaceTrackIsland.Wannies, "Wannies Island", "platform"),
        ("MOSQUIBE.ILE", RaceTrackIsland.Mosquibe, "Mosquibees Island", "mosquibe"),
        ("SOUSCELB.ILE", RaceTrackIsland.Volcano, "Volcano Island", "souscelb"),
        // (Island CX twice as big, the one kept -- the user, 2026-10-31: "remove the CX Tower track on LBRA, but keep it in LBAAssembler, then
        // rename CXTowerMk2 to just Island CX")
        ("CXTOWERMK2.ILE", RaceTrackIsland.CxTowerMk2, "Island CX", "cxtowermk2"),
        ("PALACE.ILE", RaceTrackIsland.Palace, "The Palace", "palace"),
        ("CELEBRA2.ILE", RaceTrackIsland.Celebration, "Celebration 2", "celebra2"),
    };

    // Tracks renamed (2026-10-26): the new name and the old, written as the track= line's was= -- the game moves a player's best laps,
    // ghosts beaten and ghost files over to the new name (RACEGAME.CPP RenamedTracks)
    public static readonly Dictionary<string, string> Renamed = new()
    {
        ["Citadel 1"] = "Citadel Island: the storm",
        ["Citadel 2"] = "Citadel Island: the town",
        ["Emerald Moon"] = "The Emerald Moon",
        ["Celebration 1"] = "Celebration Island: the lava lake",
        ["The Palace"] = "The Emperor's palace",
        ["Celebration 2"] = "Celebration Island: the statue",
        ["Island CX"] = "Island CX Mk2",
    };

    // A track gone whose name a renamed one has taken (2026-11-01): the new name's old times and ghosts, a different track's, set aside as
    // "<name> (old track)" once, before the renamed track's are moved over (RACEGAME.CPP RetiredTracks), written as the track= line's retire=1
    public static readonly HashSet<string> RetiresName = new() { "Island CX" };

    // A time trial's own start where the racing line gives no run-up (RACEMOD.CPP trial_start=: cube x, cube z, x, y, z, beta) -- a sprint's
    // line begins on its start line. Polar Island's (2026-10-26, the user: "set Polar as far back as we can do"): back down the dock's
    // straight to its last grid row, 20.5 cells behind the line, the road's rounded end and the sea just past it
    public static readonly Dictionary<string, string> TrialStarts = new()
    {
        ["Polar Island"] = "8 10 5888 1300 27136 2048",
    };

    // The tracks raced with no sky layer (RACEMOD.CPP sky=0): the island's flat sky sheet stands lower than the road climbs -- Wannies
    // Island's goes up to 25,000 (2026-10-26, the user: "Let's remove the sky layer for Wannies Island")
    public static readonly HashSet<string> NoSky = new() { "Wannies Island" };

    // The cars to choose from (RACECARS.JSON's numbers): Twinsen's Halloween buggy first -- his own buggy painted orange, with bats, the one
    // the car page opens on (HalloweenBuggy: not a RACECARS.JSON car) -- then Twinsen's pumpkin F1, the Temple's own car, held back until
    // the player wins a race (2026-10-20, the user: "Let's hold this car back until it's unlocked": PumpkinUnlock), then for time trials;
    // then the user's choice for the Temple (2026-10-20), in the user's order: the racer entity's cars 4, 3, 10, 16, 37, 25, 47, 49, then
    // the cast's 65, 90, 104. (The Halloween monsters' cars aren't offered any more: they are the Temple race's line-up, not the player's.)
    // Each car's stats, in stars from 0 to 5 in half stars -- acceleration, top speed, handling -- every car's adding up to the same
    // StarTotal: the car page shows them, and the race drives the car by them (RACEGAME.CPP, RACEMOD.CPP car_accel= car_top=
    // car_handling=: 2.5 stars the track's own setup; 5 stars +50 % pull, +8 % top speed, +20 % steering, and as much less at 0 -- on
    // the Temple a star of top speed is worth the most and one of pull the least, so the ranges differ: the cars' perfect laps within
    // 2.6 s of each other, the pull-heavy ones a little behind on a clean lap and back quicker after every hit that stops them).
    public const double StarTotal = 7.5;
    // Twinsen's Halloween buggy: his own buggy's bodies painted (RaceTrackCharacterCars.InstallHalloweenBuggy), raced as his buggy with them
    // on him (RACEMOD.CPP twinsen_body=: RaceTrackCharacterCars.HalloweenBuggyCar), not a RACECARS.JSON car drawn in its place
    public const int HalloweenBuggy = -100;
    // The pumpkin F1 locked until a race is won, then for time trials only (RACEGAME.CPP: car= unlock=<id> trial; the player's
    // RACEGAME_SETTINGS.TXT pumpkin_unlocked=1), and what the car page says of it until then
    public const string PumpkinUnlock = "pumpkin";
    public const string PumpkinHint = "Win the Halloween race to unlock";

    // Story Mode (2026-10-29, the user: "Let's temporarily passcode gate story mode with the code 4 3 2 1"): LBA2 played as a game, each
    // island's track raced where the story has it -- LBA Assembler's story set (RaceCarEngineFile.WriteStorySet) in story\, RACEGAME.TXT
    // story_file= and story_code=
    public const string StoryFolder = "story";
    public const string StoryCode = "4321";
    // The cars the story wins (the user, 2026-10-29: "beating Raph's time on citadel unlocks Raph's vehicle for time trials, winning the
    // citabau race unlocks all of the other citadel island related cars. Beating Desert island unlocks the desert island cars, defeating
    // Celebration 1 unlocks all the celebration island characters, defeating Celebration 2 unlocks Funfrock and all the characters based in
    // the inside of the statue"; and "All islands need story mode unlock": every other island's cars won by winning its race there): each
    // unlock's id (the cars' unlock=<id> story), the story track that wins it -- the island it is raced as in the set -- and how
    // (RACEMOD.CPP unlock_beat=: Raph's time beaten; unlock_win=: the race won), and what the padlock says. Island CX's cars are won on
    // either of its tracks (the first won unlocks them).
    private static readonly (string Id, string Island, string Key, string Hint)[] StoryUnlocks =
    {
        ("polar", RaceTrackIsland.Polar.Name, "unlock_win", "Win the Polar Island dream in Story Mode"),
        ("raph", RaceTrackIsland.CitadelStorm.Name, "unlock_beat", "Beat Raph's time in Story Mode"),
        ("citadel", RaceTrackIsland.Citadel.Name, "unlock_win", "Win Citadel 2 in Story Mode"),
        ("desert", RaceTrackIsland.Desert.Name, "unlock_win", "Win Desert Island in Story Mode"),
        ("moon", RaceTrackIsland.Emerald.Name, "unlock_win", "Win the Emerald Moon in Story Mode"),
        ("otringal", RaceTrackIsland.Otringal.Name, "unlock_win", "Win Otringal in Story Mode"),
        ("celebration", RaceTrackIsland.CelebrationLava.Name, "unlock_win", "Win Celebration 1 in Story Mode"),
        ("francos", RaceTrackIsland.Knartas.Name, "unlock_win", "Win the Island of the Francos in Story Mode"),
        ("elevator", RaceTrackIsland.Elevator.Name, "unlock_win", "Win the Elevator Platform in Story Mode"),
        ("wannies", RaceTrackIsland.Wannies.Name, "unlock_win", "Win Wannies Island in Story Mode"),
        ("mosquibees", RaceTrackIsland.Mosquibe.Name, "unlock_win", "Win Mosquibees Island in Story Mode"),
        ("volcano", RaceTrackIsland.Volcano.Name, "unlock_win", "Win Volcano Island in Story Mode"),
        ("cx", RaceTrackIsland.CxTowerMk2.Name, "unlock_win", "Win Island CX in Story Mode"),
        ("statue", RaceTrackIsland.Celebration.Name, "unlock_win", "Win Celebration 2 in Story Mode"),
    };
    // The unlock of each island's cars (their island in RACECARS.JSON), less Celebration Island's (StoryOptions: the statue's or the lava
    // lake's) and Raph's car; the Temple of Bú's are the Halloween special's, the story has no race there
    private static readonly Dictionary<string, string> IslandUnlock = new()
    {
        [RaceTrackIsland.Polar.Name] = "polar",
        [RaceTrackCharacterCars.Citadel] = "citadel",
        [RaceTrackCharacterCars.Desert] = "desert",
        [RaceTrackCharacterCars.Moon] = "moon",
        [RaceTrackCharacterCars.Otringal] = "otringal",
        [RaceTrackCharacterCars.Francos] = "francos",
        [RaceTrackCharacterCars.Elevator] = "elevator",
        [RaceTrackCharacterCars.Wannies] = "wannies",
        [RaceTrackCharacterCars.Mosquibees] = "mosquibees",
        [RaceTrackCharacterCars.UnderCelebration] = "volcano",
        [RaceTrackCharacterCars.IslandCX] = "cx",
    };
    // Raph's car (RACECARS.JSON 6), and the cars of the characters inside Celebration Island's statue -- FunFrock, the Dark Monk, the Sup
    // priest, and of the cast the Franco priest (body 310). The monster guarding the protection spell (body 456) is won with Desert
    // Island's cars (the user, 2026-10-29: "The monster guarding the protection spell needs to be with desert island")
    private const int RaphCar = 6;
    private static readonly int[] StatueCast = { 310 };
    private static readonly int[] DesertCast = { 456 };
    private static IEnumerable<int> CastCars(int[] bodies) =>
        RaceTrackCharacterCars.Cast.Select((c, i) => (c, i)).Where(x => bodies.Contains(x.c.Character)).Select(x => RaceTrackCharacterCars.CastFirst + x.i);
    private static HashSet<int> StatueCars() =>
        new HashSet<int> { RaceTrackCharacterCars.FunFrock.Generic, RaceTrackCharacterCars.DarkMonk.Generic, RaceTrackCharacterCars.Priest.Generic }
            .Concat(CastCars(StatueCast))
            .ToHashSet();
    // A car's story unlock (its unlock= and hint= options), by its island in RACECARS.JSON; "" for one the story doesn't hold back
    private static string StoryOptions(int number, string? island, HashSet<int> statue)
    {
        // (the Long Table's own cars open, as the track is since 2026-11-24)
        if (island == RaceTrackCharacterCars.LongTable) return "";
        // (the Little Big Postcards' reward, an easter egg: the gold black car, given by the souvenir seller in the final once all thirteen
        // are found -- the race-track mode's unlock_at=, LBA Assembler's RaceTrackStory.Eggs.Postcards.cs)
        if (island == RaceTrackCharacterCars.Postcards) return $"|unlock={RaceTrackStory.PostcardUnlock} story|hint=Find all 13 postcards in Story Mode";
        var id = number == RaphCar ? "raph" : CastCars(DesertCast).Contains(number) ? "desert"
            : island == RaceTrackCharacterCars.Celebration ? (statue.Contains(number) ? "statue" : "celebration")
            : island is not null ? IslandUnlock.GetValueOrDefault(island) : null;
        return id is null ? "" : $"|unlock={id} story|hint={StoryUnlocks.First(u => u.Id == id).Hint}";
    }
    public static readonly (int Number, string Name, double Accel, double Top, double Handling)[] Cars =
    {
        (HalloweenBuggy, RaceTrackCharacterCars.HalloweenBuggyName, 2.5, 2.5, 2.5),   // the all-rounder: the Temple's setup as it is
        (RaceTrackCharacterCars.PumpkinNumber, "Twinsen's pumpkin F1", 5, 2.5, 5),   // the prize, won, for time trials: the buggy's top speed with the most pull and steering there is, past StarTotal (the user, 2026-10-30)
        (RaceTrackCharacterCars.DiggerNumber, RaceTrackCharacterCars.DiggerName, 2, 2.5, 2.5),   // LBA1's Polar Island tractor: the buggy's, slower away (the user, 2026-10-27)
        (4, "Zoe's car", 3, 1.5, 3),                            // a nippy runabout: quick away and into the bends, not fast
        (3, "The Emperor's car", 2, 4.5, 1),                    // the fastest at the top, heavy in the bends
        (10, "The Dark Monk's car", 1.5, 4, 2),                 // fast once going, slow to get there
        (16, "The priest's car", 2, 2.5, 3),                    // calm and sure-footed: a little better in the bends, a little slower away
        (37, "The guitarist's guitar", 4, 2, 1.5),              // a rock-and-roll start, all over the road
        (25, "The trooper's tank", 1.5, 2.5, 3.5),              // a slow start, then tracks that turn it on the spot
        (47, "Dino-Fly", 3.5, 3.5, 0.5),                        // quick and fast, but a flyer: the hardest to steer
        (49, "The Tralu's cave", 1, 4, 2.5),                    // a rolling rock: slow away, fast and steady once rolling
        (65, "The skeleton's ghost car", 3, 3, 1.5),            // a lively ghost, floaty in the bends
        (90, "The little Tralu's monster truck", 4, 1.5, 2),    // big wheels, big pull, low top speed
        (104, "The third quetch child's kart", 3, 1, 3.5),      // quick and nimble, slow at the top
    };

    public static bool IsLba2Folder(string dir) => File.Exists(Path.Combine(dir, "RESS.HQR")) && File.Exists(Path.Combine(dir, "SCENE.HQR")) && File.Exists(Path.Combine(dir, "BODY.HQR"));
    public static bool IsLba1Folder(string dir) => LBAAssembler.Lba1.Lba1Game.IsInstalled(dir);

    // `source`: the site's file this setup is (an update's download), for install.json
    // `music`: a folder the player chose for LBA1's music when none was found (the setup window asks: MusicFolderFor), kept for updates;
    // `music2` the same for LBA2's menu music (MenuMusicFolderFor)
    // `languages`: the languages whose voices are got (VoicePacks; empty: none), `gameLanguage` the one the game starts in (any of the six)
    // -- null: as installed before (install.json, else the players' settings), else Windows' own language
    // `lba1Files`, `lba2Files`: files the player chose for those of the game's not found (a file, or a CD image: the setup window asks --
    // GameInstall.Files), kept for updates
    public static int Run(string lba1, string lba2, string target, Action<double, string> progress, Action<string> log, Updater.Source? source = null,
                           string? music = null, string? music2 = null, IReadOnlyList<string>? languages = null, string? gameLanguage = null,
                           IReadOnlyList<string>? lba1Files = null, IReadOnlyList<string>? lba2Files = null, string? asItWas = null)
    {
        // (an install over a folder an update was stopped half way in -- the setup window's, not an update's own, which has seen to it:
        // the game as it was back in the folder first, then installed over as any game is)
        if (asItWas is null)
            try { Updater.Recover(target, log); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log("the game an update stopped half way had kept not put back: " + e.Message); }
        var before = Updater.Load(target);
        // (how long each part took, for setup.log's "times:" lines -- the user, 2026-12-29: "currently updating is very slow")
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var times = new List<string>();
        void Took(string what) { times.Add($"{what} {clock.Elapsed.TotalSeconds:0.0} s"); clock.Restart(); }
        // (none chosen: no voices of the game's own, LBA2's recordings only; the game's language any of the six, whatever voices are got)
        var chosen = VoicePacks.Normalise(languages ?? before?.Languages ?? VoicePacks.FromSettings(target) ?? new[] { VoicePacks.Default() });
        var playIn = VoicePacks.Find(gameLanguage ?? before?.GameLanguage)?.Code
            ?? (chosen.Length == 0 || chosen.Contains(VoicePacks.Default()) ? VoicePacks.Default() : chosen[0]);
        log($"languages: {(chosen.Length == 0 ? "no voices" : "voices in " + string.Join(", ", chosen.Select(c => VoicePacks.Find(c)!.English)))}; the game in {VoicePacks.Find(playIn)!.English}");
        if (!IsLba1Folder(lba1)) throw new InvalidDataException(Tx.F("{0} isn't an LBA1 game folder (it needs SCENE.HQR, LBA_GRI.HQR, LBA_BLL.HQR, LBA_BRK.HQR and RESS.HQR).", lba1));
        if (!IsLba2Folder(lba2)) throw new InvalidDataException(Tx.F("{0} isn't an LBA2 game folder (it needs RESS.HQR, SCENE.HQR and BODY.HQR).", lba2));
        Directory.CreateDirectory(target);
        if (Same(target, lba2) || Same(target, lba1)) throw new InvalidDataException(Tx.T("Install into a folder of its own, not into a game's folder."));

        // (the race tracks as the install before this one built them, moved out of the way of the copying -- put back at step 3 if this
        // build would make the same: BuiltGame. LBRA_BUILD_SKIP=0: built whatever was built before, for a test)
        var earlier = Environment.GetEnvironmentVariable("LBRA_BUILD_SKIP") == "0" ? null : BuiltGame.Load(target);
        BuiltGame.MoveAside(target, earlier);
        var startFiles = BuiltGame.Snapshot(target);
        Took("looking at the game's folder");

        // ---- 1. LBA2
        progress(0.01, Tx.T("Copying LBA2's data"));
        var files = new List<(string From, string To)>();
        foreach (var path in Directory.GetFiles(lba2))
        {
            var name = Path.GetFileName(path);
            var ext = Path.GetExtension(name).ToUpperInvariant();
            var stem = Path.GetFileNameWithoutExtension(name).ToUpperInvariant();
            // (not the copies an editor kept beside its edits: OrigSCENE.HQR, _SCENE.HQR)
            var wanted = ext == ".HQR" && !stem.StartsWith("ORIG") && !stem.StartsWith('_') || (ext is ".ILE" or ".OBL") && Islands.Contains(stem)
                         || DiscExtensions.Contains(ext) && stem.StartsWith("LBA2");
            if (!wanted) continue;
            var original = path + Kept;
            files.Add((File.Exists(original) ? original : path, Path.Combine(target, name)));
        }
        // (one disc image: GOG's folder has the same image twice, LBA2.GOG and LBA2.iso, and the engine mounts whichever it finds)
        var images = files.Where(f => new FileInfo(f.From).Length > 100_000_000).ToList();
        foreach (var twin in images.Skip(1).Where(f => images.Take(images.IndexOf(f)).Any(g => SameFile(g.From, f.From))).ToList()) files.Remove(twin);
        foreach (var folder in Directory.GetDirectories(lba2).Where(d => DataFolders.Contains(Path.GetFileName(d).ToUpperInvariant())))
            foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                files.Add((path, Path.Combine(target, Path.GetRelativePath(lba2, path))));
        // (LBA2's data files not in its folder: from where its release keeps them, or the files the player chose -- FindLba2; those on a CD
        // image read off it after the copy)
        var lba2Found = FindLba2(lba2, lba2Files);
        if (lba2Found.Refused.Count > 0) log($"LBA2: files chosen not taken -- {string.Join("; ", lba2Found.Refused)}");
        // (the game is made from every one of them: none found, nothing is done -- the build would stop half way, "Could not find file
        // ...\SPRITES.HQR"; the setup window asks for them before it starts: MainWindow.AskForFiles)
        if (lba2Found.Missing.Count > 0)
            throw new InvalidDataException(Tx.F(lba2Found.Missing.Count == 1
                ? "Little Big Adventure 2's {0} wasn't found in {1}, nor in the other folders of its release, nor on its CD image there."
                : "Little Big Adventure 2's {0} weren't found in {1}, nor in the other folders of its release, nor on its CD image there.", string.Join(", ", lba2Found.Missing), lba2) +
                " " + Tx.T(lba2Found.Missing.Count == 1 ? "The game is made from it: it can't be installed without it." : "The game is made from them: it can't be installed without them."));
        foreach (var (name, path) in lba2Found.From.Where(f => !Same(Path.GetDirectoryName(f.Value)!, lba2)))
            files.Add((path, Path.Combine(target, name)));
        var total = Math.Max(1, files.Sum(f => new FileInfo(f.From).Length));
        long done = 0;
        foreach (var (from, to) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (!HaveAlready(from, to, target, asItWas)) CopyPlain(from, to);
            done += new FileInfo(from).Length;
            progress(0.01 + 0.44 * done / total, Tx.F("Copying LBA2's data: {0}", Path.GetFileName(to)));
        }
        var lba2Disc = FromDiscs(lba2Found, target, false);
        if (lba2Disc.Count > 0) lba2Found.Elsewhere.Add($"{string.Join(", ", lba2Disc)} from its CD image {string.Join(", ", lba2Found.OnDisc.Values.Distinct())}");
        log($"LBA2: {files.Count + lba2Disc.Count} files copied ({total / (1024 * 1024)} MB)" +
            (lba2Found.Elsewhere.Count > 0 ? $"; not in its folder: {string.Join("; ", lba2Found.Elsewhere)}" : ""));
        // (one its CD image was to give and didn't: the game can't be made)
        var lba2Missing = lba2Found.OnDisc.Keys.Except(lba2Disc, StringComparer.OrdinalIgnoreCase).ToList();
        if (lba2Missing.Count > 0)
            throw new InvalidDataException(Tx.F("{0} couldn't be read off the CD image {1}.", string.Join(", ", lba2Missing), string.Join(", ", lba2Found.OnDisc.Values.Distinct())));
        // (no cinematics in the LBA2 folder -- no VIDEO folder, no disc image to read them out of: the game plays them from the LBA2 CD
        // in a drive, looking for it as each one comes, and skips them without it -- PLAYACF.CPP Acf_FindOnDisc; the user, 2026-10-30)
        if (images.Count == 0 && !files.Any(f => string.Equals(Path.GetFileName(Path.GetDirectoryName(f.To)), "VIDEO", StringComparison.OrdinalIgnoreCase)))
            log(CdVideos() is { } cd
                ? $"LBA2's cinematics: not in {lba2} -- the game plays them from the LBA2 CD in a drive ({cd} now)"
                : $"LBA2's cinematics: not in {lba2}, and no LBA2 CD in a drive -- the game plays them from the LBA2 CD when it is in one, else skips them");
        // (music is a nicety: whatever a player's copy of it does, it doesn't stop the install)
        try { MenuMusicInto(lba2, target, log, music2); }
        catch (Exception e) { log($"LBA2's menu music: WARNING: left out: {e}"); }
        RetailFromDisc(images.Select(f => f.From).FirstOrDefault(), files.Select(f => f.To).ToList(), log);
        Took("LBA2's data");

        // ---- 2. LBA1
        progress(0.45, Tx.T("Copying LBA1's data"));
        var lba1Target = Path.Combine(target, Lba1Folder);
        Directory.CreateDirectory(lba1Target);
        Lba1Files(lba1, lba1Target, lba1Files, log);
        // (the voices of the languages chosen: got now, before the long build, so a slow download shows early -- put in at step 4)
        var packs = VoicePacks.Fetch(target, chosen, (f, what) => progress(0.46 + 0.04 * f, what), log);
        Took("LBA1's data and the voice packs");

        // ---- 3. the race tracks
        progress(0.5, Tx.T("Building the race tracks"));
        Environment.SetEnvironmentVariable("LBA1_DIR", lba1Target);
        // (LBA1's own temple music, CD track 6, from the player's LBA1 folder -- its CD image beside the HQRs copied above: TempleMusic)
        try { Environment.SetEnvironmentVariable("LBA1_MUSIC_DIR", MusicFolder(lba1, log, music)); }
        catch (Exception e) { log($"LBA1's music: WARNING: left out: {e}"); }
        // (Track select's tracks, then the specials: each island once -- Citadel Island's build carries both its tracks)
        var builds = Tracks.Select(t => t.Island).Concat(Specials.Select(s => s.Island)).Distinct()
            .Select(island => new RaceTrackService.TrackBuild(RaceTrackPlan.Built(island), RaceTrackOptions.For(island))).ToList();
        // (and the shared tracks the player keeps, User\LBA2\Tracks -- each on a copy of its island: SharedTracks)
        var shared = SharedTracks.Prepare(target, log);
        builds.AddRange(shared.Select(s => new RaceTrackService.TrackBuild(s.Track.Plan, RaceTrackOptions.For(s.Island))));
        var buildWatch = System.Diagnostics.Stopwatch.StartNew();
        // (none of the editor's private special cars in the game: LBA Assembler's RaceTrackService.PrivateCars)
        RaceTrackService.PrivateCars = false;
        // (the game's texts as the CD has them, before the build adds the mod's: which texts are the mod's, for their voices, step 4)
        var retailText = File.ReadAllBytes(Path.Combine(target, "TEXT.HQR"));
        var sharedProblems = new List<string>();
        // (the same build as the install before, from the same files, and what it made still whole: left as it is)
        progress(0.5, Tx.T("Checking the race tracks"));
        var givenFiles = BuiltGame.Snapshot(target);
        var stamp = BuiltGame.Stamp(target, builds.Select(b => b.Options.Island.Name), log);
        var asBuilt = BuiltGame.PutBack(target, earlier, stamp, startFiles, givenFiles, asItWas, log);
        Dictionary<string, (long Length, string Sha)> builtFiles;
        int checkLeft;
        Took("checking the race tracks");
        if (asBuilt)
        {
            foreach (var line in earlier!.Log) log("  " + line);
            log(earlier.Summary);
            checkLeft = earlier.ProblemsLeft;
            builtFiles = BuiltGame.After(earlier, givenFiles);
        }
        else
        {
            BuiltGame.Forget(target, recordToo: true);
            progress(0.5, Tx.T("Building the race tracks"));
            // (what the build worked out at length is kept in Update\cache for the next install over this one: LBA Assembler's BuildMemo, which
            // finds out for itself what each piece depends on. LBRA_BUILD_CACHE=0: nothing kept nor used, for a test)
            BuildMemo.Folder = Environment.GetEnvironmentVariable("LBRA_BUILD_CACHE") == "0" ? null : Path.Combine(target, Updater.Folder, "cache");
            var doing = "";
            // (the build's parts, by what its progress says it is doing: an island's steps begin with its name, "Desert island (3 of 16) -- ...";
            // what comes before the first island is the rooms and islands the build makes, what comes after the last its cars and its check)
            var parts = new List<(string Name, double Seconds)>();
            var partWatch = System.Diagnostics.Stopwatch.StartNew();
            var part = "before the islands";
            void Part(string said)
            {
                var dash = said.IndexOf(" \u2014 ", StringComparison.Ordinal);
                var name = dash > 0 ? said[..dash] : said == RaceTrackService.AfterTracks ? "after the islands" : part;
                if (name == part) return;
                parts.Add((part, partWatch.Elapsed.TotalSeconds));
                partWatch.Restart();
                part = name;
            }
            var result = RaceTrackService.Build(target, builds, new Direct<RaceTrackService.BuildProgress>(p => { doing = p.Doing; Part(p.Doing); progress(0.5 + 0.4 * p.Done, Tx.F("Building the race tracks: {0:0} %", 100 * p.Done)); }));
            // (a shared track the build can't make doesn't stop the game: the one it was building when it stopped -- its progress says which --
            // left out and the rest built again, or all of them where it wasn't one of theirs; the Shared tracks page says so)
            while (!result.Ok && shared.Count > 0)
            {
                var failed = shared.Where(s => doing.StartsWith(s.Island.Name + " (", StringComparison.Ordinal)).ToList();
                if (failed.Count == 0) failed = shared.ToList();
                log($"the build stopped at \"{doing}\" ({result.Summary}): built again without {string.Join(", ", failed.Select(f => f.Track.Name))}");
                foreach (var f in failed)
                {
                    sharedProblems.Add($"{f.Track.Name} couldn't be built into the game.");
                    shared.Remove(f);
                    RaceTrackIsland.SharedIslands.Remove(f.Island);
                    builds.RemoveAll(b => b.Options.Island == f.Island);
                }
                result = RaceTrackService.Build(target, builds, new Direct<RaceTrackService.BuildProgress>(p => { doing = p.Doing; progress(0.5 + 0.4 * p.Done, Tx.F("Building the race tracks: {0:0} %", 100 * p.Done)); }));
            }
            foreach (var line in result.Log) log("  " + line);
            if (!result.Ok) throw new InvalidDataException(result.Summary);
            log(result.Summary);
            foreach (var line in BuildMemo.Report()) log(line);
            BuildMemo.Finished(prune: true);
            log($"the race tracks: {builds.Count} islands built in {buildWatch.Elapsed.TotalSeconds:0} s");
            parts.Add((part, partWatch.Elapsed.TotalSeconds));
            log("times: the race tracks: " + string.Join("; ", parts.Select(p => $"{p.Name} {p.Seconds:0.0} s")));
            Took("the race tracks");
            checkLeft = result.Check?.Left ?? 0;
            builtFiles = BuiltGame.Snapshot(target);
            // (written down for the next install -- but not a build that left a shared track out: what it was made from isn't what was asked)
            earlier = stamp is null || sharedProblems.Count > 0 ? null
                : BuiltGame.Made(givenFiles, builtFiles, stamp, result.Summary, checkLeft, result.Log.ToList(), buildWatch.Elapsed.TotalSeconds);
            Took("writing down what was built");
        }

        // ---- 4. the game
        progress(0.9, Tx.T("Writing the game"));
        var specials = Path.Combine(target, SpecialsFolder);
        Directory.CreateDirectory(specials);
        var info = RaceTrackService.ReadInfo(target) ?? throw new InvalidDataException(Tx.T("The race track build wrote no RACETRACK.JSON."));
        var menu = new StringBuilder();
        menu.Append($"# {Title}: the race game's menu (LBA Assembler's engine reads it: RACEGAME.CPP). Made by the installer.\n");
        menu.Append($"title={Title}\n");
        // (the window's title bar: the series' name, not the engine's -- RACEGAME.CPP RaceGame_WindowTitle, read before the window is made)
        menu.Append($"window_title={WindowTitle}\n");
        // (Story Mode behind a code, its set written below -- "temporarily passcode gate story mode with the code 4 3 2 1", the user,
        // 2026-10-29; Track select open behind a code -- RACEGAME.CPP CodePage: "temporarily password gate them with the password 1234", the
        // user, 2026-10-22: no tracks_code= line and it asks none)
        menu.Append($"story=1\nstory_file={StoryFolder}/story.txt\nstory_code={StoryCode}\n");
        menu.Append($"tracks=1\ntracks_code={TracksCode}\nlaps={Laps}\nend_to_menu={EndToMenuMs}\n");
        foreach (var (island, name, file) in Specials)
        {
            var track = RaceTrackService.RaceFor(target, island.IleFile) ?? info;
            // the race (the line-up, the power-ups) and the time trial (Twinsen alone, no mushrooms: RACEMOD.CPP trial=, which the engine
            // adds), each its own file, its lines beside it
            var race = Path.Combine(specials, file + ".txt");
            var trial = Path.Combine(specials, file + "_trial.txt");
            Setup().WriteEngineFile(race, track, prefix: file + "_");
            TrialSetup().WriteEngineFile(trial, track, prefix: file + "_trial_");
            foreach (var written in new[] { race, trial }) Relative(written, target);
            menu.Append($"special={name}|{SpecialsFolder}/{Path.GetFileName(race)}|{SpecialsFolder}/{Path.GetFileName(trial)}|{track.StartScene}\n");
            // (the Long Table open to everyone -- the user, 2026-11-24, "we should have it unlocked without needing a code now"; from
            // 2026-11-02 it was greyed on the Specials page under an "Under development" banner until 0000 was typed there)
            log($"{name}: starts in scene {track.StartScene}; against {string.Join(", ", (track.Drivers ?? new()).Where(d => !d.Ghost).Select(d => d.Name))}" +
                (island.Levels is not null ? "; easy, medium and hard (the menu's difficulty page)" : ""));
        }
        // Track select's tracks, in the user's order: each its race and its time trial (tracks\), as the specials'
        var tracksDir = Path.Combine(target, TracksFolder);
        Directory.CreateDirectory(tracksDir);
        var trackCount = 0;
        foreach (var (ile, island, name, file) in Tracks)
        {
            var track = RaceTrackService.RaceFor(target, ile);
            var built = track is null ? null : RaceTrackIsland.All.FirstOrDefault(i => string.Equals(i.Name, track.Island, StringComparison.OrdinalIgnoreCase));
            if (track is null || built is null || !(string.Equals(built.IleFile, ile, StringComparison.OrdinalIgnoreCase) || string.Equals(built.TwinIleFile, ile, StringComparison.OrdinalIgnoreCase)))
            {
                log($"{name}: WARNING: no track on {ile} in this build: left out of Track select");
                continue;
            }
            var raced = RaceTrackService.Raced(track);
            var race = Path.Combine(tracksDir, file + ".txt");
            var trial = Path.Combine(tracksDir, file + "_trial.txt");
            Setup().WriteEngineFile(race, track, prefix: file + "_");
            TrialSetup().WriteEngineFile(trial, track, prefix: file + "_trial_");
            if (TrialStarts.TryGetValue(name, out var trialStart)) File.AppendAllText(trial, $"trial_start={trialStart}\n");
            // (no sky layer: Wannies Island's road climbs up through it -- RACEMOD.CPP sky=0; the user, 2026-10-26)
            if (NoSky.Contains(name)) foreach (var f in new[] { race, trial }) File.AppendAllText(f, "sky=0\n");
            foreach (var written in new[] { race, trial })
            {
                // (a sprint the story dreams or ends with -- Polar Island's dream, the palace's teleporter --: the race alone, start to
                // finish, then the menu; not its story's lines)
                if (raced.Dream is not null) WithoutStory(written);
                Relative(written, target);
            }
            menu.Append($"track={name}|{TracksFolder}/{Path.GetFileName(race)}|{TracksFolder}/{Path.GetFileName(trial)}|{raced.StartScene}" +
                        (Renamed.TryGetValue(name, out var was) ? $"|was={was}" + (RetiresName.Contains(name) ? "|retire=1" : "") : "") + "\n");
            trackCount++;
            var opponents = (raced.Drivers ?? new()).Where(d => !d.Ghost).Select(d => d.Name).ToList();
            var laps = raced.Dream is not null ? "a sprint, start to finish" : built.RaceLaps is int own ? $"{own} laps" : $"{Laps} laps";
            log($"Track select {trackCount}: {name} ({ile}, {built.Name}): starts in scene {raced.StartScene}, {laps}; " +
                (opponents.Count > 0 ? $"against {string.Join(", ", opponents)}" : "no opponents") +
                ((raced.Drivers ?? new()).Any(d => d.Ghost) ? ", a time to beat" : "") + (raced.Mushrooms is { Count: > 0 } m ? $", {m.Count} power-up spots" : ""));
        }
        // The shared tracks, after Track select's (the game's Racing > Shared tracks): each its race and its time trial, as Track select's,
        // under its own name -- one a track of the game's has already, or another shared one, told apart
        var sharedCount = 0;
        var names = Tracks.Select(t => t.Name).Concat(Specials.Select(s => s.Name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (shareTrack, island, file) in shared)
        {
            var track = RaceTrackService.RaceFor(target, island.IleFile);
            if (track is null || !string.Equals(track.Island, island.Name, StringComparison.OrdinalIgnoreCase))
            {
                log($"{island.Name}: WARNING: no track on {island.IleFile} in this build: left out of the shared tracks");
                continue;
            }
            var raced = RaceTrackService.Raced(track);
            // (a route off the island's scenes -- drawn off its ground -- has nowhere to start)
            if (raced.StartScene < 0 || raced.StartLine is null)
            {
                log($"{island.Name}: WARNING: its start line is in none of the island's scenes: left out of the shared tracks");
                sharedProblems.Add($"{shareTrack.Name} can't be raced: its start isn't on {shareTrack.Island.Shown}'s ground.");
                continue;
            }
            var name = shareTrack.Name;
            if (names.Contains(name)) name += " (shared)";
            for (var k = 2; names.Contains(name); k++) name = $"{shareTrack.Name} ({k})";
            names.Add(name);
            var stem = island.RaceFile ?? $"share{sharedCount + 1:00}";
            var race = Path.Combine(tracksDir, stem + ".txt");
            var trial = Path.Combine(tracksDir, stem + "_trial.txt");
            Setup().WriteEngineFile(race, track, prefix: stem + "_");
            TrialSetup().WriteEngineFile(trial, track, prefix: stem + "_trial_");
            // (a sprint, start to finish once: no story's lines, as Track select's)
            foreach (var written in new[] { race, trial })
            {
                if (raced.Dream is not null) WithoutStory(written);
                Relative(written, target);
            }
            menu.Append($"shared={name}|{TracksFolder}/{Path.GetFileName(race)}|{TracksFolder}/{Path.GetFileName(trial)}|{raced.StartScene}\n");
            sharedCount++;
            var opponents = (raced.Drivers ?? new()).Where(d => !d.Ghost).Select(d => d.Name).ToList();
            log($"Shared track {sharedCount}: {name} ({Path.GetFileName(file)}, on {shareTrack.Island.Name} as {island.IleFile}): starts in scene {raced.StartScene}, " +
                (opponents.Count > 0 ? $"against {string.Join(", ", opponents)}" : "no opponents"));
        }
        // (what the Shared tracks page says under its last row: the tracks left out, or the build that couldn't make them)
        // (two of them at most, the page's room under its list; setup.log has them all)
        var leftOut = SharedTracks.List(target).Where(e => e.Track is null).Select(e => e.Problem ?? $"{Path.GetFileName(e.File)} can't be raced.")
            .Concat(sharedProblems).ToList();
        if (leftOut.Count > 2) leftOut = leftOut.Take(2).Append($"And {leftOut.Count - 2} more (setup.log says why).").ToList();
        if (leftOut.Count > 0) menu.Append($"shared_status={string.Join(" ", leftOut).Replace('\n', ' ').Replace('\r', ' ')}\n");
        SharedTracks.RecordBuilt(target);
        // (the folder as built: the game offers to build in what is put there after -- RACEGAME.CPP SharedFolderKey)
        menu.Append($"shared_folder={SharedTracks.FolderKey(target)}\n");
        // Story Mode's set: every track raced where the story has it, the cars each one wins in its file (StoryUnlocks); the files named
        // from the game's folder (the game finds them beside its data: RACEGAME.CPP StoryResolved)
        var storyDir = Path.Combine(target, StoryFolder);
        if (Directory.Exists(storyDir)) Directory.Delete(storyDir, true);
        Directory.CreateDirectory(storyDir);
        // (what the set has from the built game -- the duvet's fold= and cover= lines, the Francos' lifts' grates and their refinery's gate, De La
        // Fontaine's airship, the Moon's things seen from round their own scene -- the story set's own writer gathers (RaceCarEngineFile.
        // BuiltKeys), the same for LBA Assembler's Play as here. This had a list of its own, and each part was missing from a release until it
        // was thought of here too: the duvet, 2026-12-13; the grates, 12-14; the sewer lift, 12-15; the airship, the gate and the Moon's
        // Gallery round its people, 12-28)
        var storySetup = Setup();
        storySetup.WriteStorySet(Path.Combine(storyDir, "story.txt"), info, target,
            extra: island => StoryUnlocks.Where(u => u.Island == island).Select(u => $"{u.Key}={u.Id}"));
        // (the engine's own names for them: setup.log says what each wrote, and which wrote nothing)
        var storyLines = File.ReadAllLines(Path.Combine(storyDir, "story.txt"));
        log("Story Mode: from the built game: " + string.Join(", ", new[] { "cover", "follow_decor", "swing_gate", "car_ferry", "ferry_pilot", "far_actor", "far_flight" }
            .Select(k => (Key: k, Count: storyLines.Count(l => l.StartsWith(k + "=")))).Select(k => $"{k.Count} {k.Key}= line{(k.Count == 1 ? "" : "s")}{(k.Count == 0 ? " (WARNING)" : "")}")));
        if (!File.ReadLines(Path.Combine(storyDir, "story.txt")).Any(l => l.StartsWith("cover=")))
            log("Story Mode: WARNING: the home bed's duvet has no cover= line in story.txt -- it will be drawn under Twinsen");
        foreach (var written in Directory.GetFiles(storyDir, "*.txt")) StoryRelative(written, target);
        log($"Story Mode: {Directory.GetFiles(storyDir, "racecar_track*.txt").Length} tracks in its set, behind the code {StoryCode}; " +
            $"cars won there: {string.Join(", ", StoryUnlocks.Select(u => $"{u.Id} ({u.Island}, {u.Key})"))}");
        foreach (var u in StoryUnlocks)
            if (!Directory.GetFiles(storyDir, "racecar_track*.txt").Any(f => File.ReadLines(f).Contains($"{u.Key}={u.Id}")))
                log($"Story Mode: WARNING: no track of the set wins {u.Id} ({u.Island})");
        var statue = StatueCars();
        // (a number listed twice is logged, its first entry kept: a doubled number failed two updates, 2026-11-13 and 2026-11-14)
        var catalogue = RaceTrackCharacterCars.Catalogue(target).ToList();
        foreach (var twice in catalogue.GroupBy(e => e.Number).Where(g => g.Count() > 1))
            log($"the car catalogue: WARNING: car {twice.Key} listed {twice.Count()} times ({string.Join(", ", twice.Select(e => e.Name))}), the first kept");
        var islandOf = catalogue.GroupBy(e => e.Number).ToDictionary(g => g.Key, g => g.First().Island);
        var cars = 0;
        foreach (var (number, name, accel, top, handling) in Cars)
        {
            // (the drive_as= value -- or, the Halloween buggy, its race file line, twinsen_body=..., and the body the car page shows: page=)
            string? drive;
            var options = "";
            if (number == HalloweenBuggy)
            {
                var buggy = RaceTrackCharacterCars.HalloweenBuggyCar(target);
                drive = buggy?.Line;
                if (buggy is { } b) options = $"|page={b.Body} {b.Anim}";
            }
            else
            {
                var line = RaceCarEngineFile.DriveAsLine(target, number);
                drive = line?.Split('\n').FirstOrDefault(l => l.StartsWith("drive_as="))?["drive_as=".Length..].Trim();
            }
            if (drive is null) { log($"no car {number} ({name}) in this build: left out"); continue; }
            // (the pumpkin F1: won by winning a race, then for time trials -- RACEGAME.CPP's padlock until then)
            if (number == RaceTrackCharacterCars.PumpkinNumber) options += $"|unlock={PumpkinUnlock} trial|hint={PumpkinHint}";
            // (one the story wins: locked until then)
            else options += StoryOptions(number, islandOf.GetValueOrDefault(number), statue);
            // (its stars: acceleration, top speed, handling -- RACEGAME.CPP reads a line without them as a car with none, driven as the
            // track sets it)
            string S(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
            if (Math.Abs(accel + top + handling - StarTotal) > 0.01) log($"{name}: its stars add up to {S(accel + top + handling)}, not {S(StarTotal)}");
            menu.Append($"car={name}|{drive}|{S(accel)} {S(top)} {S(handling)}{options}\n");
            cars++;
        }
        Took("the race files and Story Mode's set");
        var grid = GridCars(target, log, statue);
        foreach (var line in grid) menu.Append(line).Append('\n');
        File.WriteAllText(Path.Combine(target, MenuFile), menu.ToString(), new UTF8Encoding(false));
        // (the race files' and the menu's bodies and animations: each one they name in the game's files -- the build's check, its "CHECK:" lines
        // above, has looked at the rest)
        var raceFiles = new[] { specials, tracksDir, storyDir }.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*.txt"))
            .Append(Path.Combine(target, MenuFile)).ToList();
        var raceCheck = BuildCheck.RaceFiles(target, raceFiles);
        foreach (var line in raceCheck.Log) log("  " + line);
        var problems = checkLeft + raceCheck.Left;
        log(problems == 0 ? "the game's check: nothing wrong left"
            : $"the game's check: WARNING: {problems} problems left (the {BuildCheck.Tag} lines above) -- the setup window says so");
        Took("the car grid and the race files' check");
        // the menu's picture: the racing backdrop (an island road at sunset) in LBA2's own palette, in the copy's SCREEN.HQR
        MenuPicture(target);
        log("the menu's picture: SCREEN.HQR entry 4");
        using (var engine = typeof(GameInstall).Assembly.GetManifestResourceStream("engine.exe") ?? throw new InvalidDataException(Tx.T("The installer has no engine in it.")))
        using (var exe = File.Create(Path.Combine(target, GameExe))) engine.CopyTo(exe);
        // (the game's own icon in the exe, the chequered flag, in place of the engine's: its window, the taskbar and Explorer show it -- GameIcon)
        using (var ico = typeof(GameInstall).Assembly.GetManifestResourceStream("game/" + IconFile) ?? throw new InvalidDataException(Tx.T("The installer has no icon in it.")))
        using (var bytes = new MemoryStream())
        {
            ico.CopyTo(bytes);
            try { log($"{GameExe}: the game's icon ({HeldRetry(() => GameIcon.Replace(Path.Combine(target, GameExe), bytes.ToArray()))} pictures) in place of the engine's"); }
            catch (Exception e) when (e is IOException or InvalidDataException) { log($"{GameExe} keeps the engine's icon: {e.Message}"); }
        }
        // (and its name, which Task Manager shows -- GameIcon.Name)
        try
        {
            HeldRetry(() => { GameIcon.Name(Path.Combine(target, GameExe), "Little Big Racing Adventure", GameExe, typeof(GameInstall).Assembly.GetName().Version ?? new Version(1, 0, 0, 0)); return 0; });
            log($"{GameExe}: the game's name in place of the engine's");
        }
        catch (IOException e) { log($"{GameExe} keeps the engine's name: {e.Message}"); }
        // (LBA Assembler's engine is a console program -- its headless runs log to the console -- so Windows would open a console window
        // beside the game: the game's copy is marked a windowed program instead; output redirected by a caller still works)
        // (held a moment by another program -- a virus scanner reading the exe just written -- it is tried again; still held, the game keeps
        // a console window beside it rather than the whole update failing: 2026-11-18, "The process cannot access the file ... LBRA.exe
        // because it is being used by another process", LBRA issue 24)
        try { if (HeldRetry(() => WindowedProgram(Path.Combine(target, GameExe)))) log($"{GameExe}: a windowed program (no console window)"); }
        catch (Exception e) when (e is IOException or InvalidDataException) { log($"{GameExe} stays a console program: {e.Message}"); }
        var old = Path.Combine(target, OldGameExe);
        if (File.Exists(old))
        {
            try { File.Delete(old); log($"{OldGameExe} removed (the game is {GameExe} now)"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log($"{OldGameExe} not removed: {e.Message}"); }
        }
        // (the game's own ghosts to beat put in afresh: one of a track since renamed would stay, its old name matching no track)
        var gameGhosts = Path.Combine(target, "ghosts");
        if (Directory.Exists(gameGhosts))
            foreach (var shipped in Directory.GetFiles(gameGhosts, "*.ghost"))
                try { File.Delete(shipped); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log($"{shipped} not removed: {e.Message}"); }
        foreach (var res in typeof(GameInstall).Assembly.GetManifestResourceNames().Where(r => r.StartsWith("game/")))
        {
            var to = Path.Combine(target, res["game/".Length..].Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            using var s = typeof(GameInstall).Assembly.GetManifestResourceStream(res)!;
            using var f = File.Create(to);
            s.CopyTo(f);
        }
        Took("the game's own files");
        var voices = InstallVoices(target, retailText, packs, log);
        Took("the voices");
        VoicePacks.WriteGameLanguage(target, playIn, chosen, log);
        File.WriteAllText(Path.Combine(target, "portable.txt"), $"{Title} keeps its saves and settings in this folder.\n");
        // (the race track build's own keepsakes -- the files as they were before it, its .bak copies -- of no use to the game: a reinstall
        // copies LBA2's files in afresh)
        foreach (var kept in Directory.GetFiles(target, "*" + Kept).Concat(Directory.GetFiles(target, "*.bak"))) File.Delete(kept);
        log($"the game: {GameExe}, {MenuFile}, {Specials.Length} special track(s) ({cars} cars), Track select's {trackCount} tracks ({grid.Count} cars in the car grid), {sharedCount} shared track(s), {voices} voiced lines");

        // ---- 5. the updater
        progress(0.99, Tx.T("Setting up the updates"));
        Updater.Record(target, lba1, lba2, source, log, music is not null && HasMusic(music, lba1) ? music : null,
                       music2 is not null && HasMenuMusic(music2) ? music2 : null, chosen, playIn, lba1Files, lba2Files);
        Took("the updater");
        // (what the build made, written down last: only an install that got this far is one the next may leave as it is)
        if (earlier is not null) BuiltGame.Save(target, earlier, startFiles, givenFiles, builtFiles, log);
        else BuiltGame.Forget(target, recordToo: true);
        Took("writing down the race tracks");
        // (and how long the program spent making its own code ready to run, in all: part of every figure above)
        log("times: " + string.Join("; ", times) + $"; in all of them, {System.Runtime.JitInfo.GetCompilationTime().TotalSeconds:0.0} s getting the setup's own code ready");
        progress(1, Tx.T("Installed"));
        return problems;
    }

    // What the setup window and an update say after an install that left `problems` (Run's) in the game, setup.log in `target` naming them
    public static string ProblemsLeft(int problems, string target) =>
        Tx.F("Installed, but {0} things the setup made from your game's files aren't right, so some characters or cars may look wrong or be missing. {1} lists them.",
             problems, Path.Combine(target, "setup.log")) + "\n\n" +
        Tx.T("Please tell us with Report bug, on the game's main menu: the report takes that list with it.");

    // (a race's laps: the menu's, for a special whose race file names none -- the Temple of Bú's names its own five, RaceTrackIsland.RaceLaps,
    // and the engine races those: RACEGAME.CPP SpecialLaps)
    public const int Laps = 3;
    public const int EndToMenuMs = 8000;
    public const string IconFile = "lbra.ico";

    // The race file's own files (the opponents' lines, the line to drive by, the raised road) named from the game's folder, so the folder
    // can move: the engine finds them beside its data (RACEGAME.CPP)
    private static void Relative(string raceFile, string target)
    {
        var root = Path.GetFullPath(target).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        var lines = File.ReadAllLines(raceFile).Select(l =>
        {
            var eq = l.IndexOf('=');
            if (eq < 0 || l.StartsWith('#')) return l;
            var value = l[(eq + 1)..];
            return value.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? l[..(eq + 1)] + value[root.Length..].Replace('\\', '/') : l;
        });
        File.WriteAllLines(raceFile, lines);
    }

    // A Story Mode file's paths named from the game's folder, wherever on a line they are -- the set's track= lines end in their track's
    // file (RACEGAME.CPP StoryResolved finds both kinds beside the game's data)
    private static void StoryRelative(string file, string target)
    {
        var root = Path.GetFullPath(target).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        File.WriteAllLines(file, File.ReadAllLines(file).Select(l =>
        {
            var at = l.IndexOf(root, StringComparison.OrdinalIgnoreCase);
            return at < 0 || l.StartsWith('#') ? l : l[..at] + l[(at + root.Length)..].Replace('\\', '/');
        }));
    }

    // A Track select race file of a sprint the story dreams or ends with (Polar Island's dream, the Emperor's palace's teleporter to
    // Celebration Island): its story's lines taken out -- the dream's intro and loss lines, the waking up a win leads to and the game
    // variable it sets -- so the race is the race alone: start to finish, then the menu (RACEMOD.CPP: a lost sprint isn't run again
    // when the race goes back to the menu, end_to_menu=).
    private static readonly string[] StoryKeys = { "intro=", "lose=", "wake=", "win=", "wake_flight=", "after_gears=" };
    private static void WithoutStory(string raceFile) =>
        File.WriteAllLines(raceFile, File.ReadAllLines(raceFile).Where(l => !StoryKeys.Any(k => l.StartsWith(k, StringComparison.Ordinal))));

    // ---- the car grid (Track select's): every car the build installed, each with its stats

    // The car grid's gridcar= lines (RACEGAME.CPP GridPage, the same fields as car=): Twinsen's Halloween buggy first, his pumpkin F1
    // (locked as on the specials' car page: won in the Halloween race, then for time trials), Halloween's monsters' cars, then every car
    // of the folder's RACECARS.JSON in its order -- the cars made by hand, then the cast's (the private ones aren't installed:
    // RaceTrackService.PrivateCars). Each car's stats: the specials' hand-set ones for the cars they list (Cars), else CarStats.
    // Cars left out of the grid (the user, 2026-10-22: "Let's drop the following cars from LBRA" -- and to come out of LBA Assembler's
    // cast later), by their names as RACECARS.JSON has them
    private static readonly HashSet<string> DroppedCars = new(StringComparer.OrdinalIgnoreCase)
    {
        "The snake's basket car", "The flying rat's glider", "The grey dog's basket car", "The brown dog's basket car", "The bird's glider",
        "Citadel's robot's robot car", "The crab's swamp boat", "The giant spider's monster truck", "The nitro penguin's robot car",
        "The desert robot's robot car", "The camel's monster truck",
        "The duck's swamp boat", "The Eye's ghost car", "The translator's robot car", "The hidden Esmer's robot car", "The prison robot's robot car",
        "The casino reptile's swamp boat", "The brown racing dog's basket car", "The orange racing dog's basket car", "The cyan racing dog's basket car",
        "The yellow racing dog's basket car",
        "The gas monster's ghost car", "The little gas monster's ghost car", "The firefly's glider", "The frog's swamp boat", "The yellow pig's basket car",
        "The Franco dog's basket car", "The mechanic owl's glider", "The small spider's monster truck",
    };

    private static List<string> GridCars(string target, Action<string> log, HashSet<int> statue)
    {
        string S(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        var lines = new List<string>();
        var catalogue = RaceTrackCharacterCars.Catalogue(target);
        var halloween = new[] { RaceTrackCharacterCars.PumpkinNumber, RaceTrackCharacterCars.VampireNumber, RaceTrackCharacterCars.WitchNumber, RaceTrackCharacterCars.ZombieNumber };
        var order = new List<(int Number, string Name)> { (HalloweenBuggy, RaceTrackCharacterCars.HalloweenBuggyName) };
        foreach (var n in halloween) if (catalogue.FirstOrDefault(e => e.Number == n) is { } e) order.Add((n, e.Name));
        foreach (var e in catalogue.Where(e => !halloween.Contains(e.Number)).OrderBy(e => e.Number))
        {
            // (Twinsen's laser cars, as a folder built on 2026-10-08 lists them: his own buggy firing lasers, not cars of their own)
            if (e.Name is RaceTrackCharacterCars.LaserGreenName or RaceTrackCharacterCars.LaserRedName) continue;
            if (DroppedCars.Contains(e.Name)) continue;
            order.Add((e.Number, e.Name));
        }
        var made = new Dictionary<string, int>();
        var samples = new List<string>();
        foreach (var (number, listedName) in order)
        {
            var given = Cars.FirstOrDefault(c => c.Number == number);
            var name = given.Name ?? listedName;
            string? drive;
            var options = "";
            if (number == HalloweenBuggy)
            {
                var buggy = RaceTrackCharacterCars.HalloweenBuggyCar(target);
                drive = buggy?.Line;
                if (buggy is { } b) options = $"|page={b.Body} {b.Anim}";
            }
            else drive = RaceCarEngineFile.DriveAsLine(target, number)?.Split('\n').FirstOrDefault(l => l.StartsWith("drive_as="))?["drive_as=".Length..].Trim();
            if (drive is null) { log($"the car grid: no car {number} ({name}) in this build: left out"); continue; }
            if (number == RaceTrackCharacterCars.PumpkinNumber) options += $"|unlock={PumpkinUnlock} trial|hint={PumpkinHint}";
            else options += StoryOptions(number, catalogue.FirstOrDefault(e => e.Number == number)?.Island, statue);
            var (accel, top, handling, feel) = given.Name is not null ? (given.Accel, given.Top, given.Handling, "hand-set") : CarStats(number);
            if (Math.Abs(accel + top + handling - StarTotal) > 0.01) log($"the car grid: {name}'s stars add up to {S(accel + top + handling)}, not {S(StarTotal)}");
            made[feel] = made.GetValueOrDefault(feel) + 1;
            if (samples.Count < 12 && (number < 0 || number % 19 == 0 || given.Name is not null)) samples.Add($"{name} {S(accel)}/{S(top)}/{S(handling)} ({feel})");
            lines.Add($"gridcar={name}|{drive}|{S(accel)} {S(top)} {S(handling)}{options}");
        }
        var dropped = catalogue.Count(e => DroppedCars.Contains(e.Name));
        if (dropped != DroppedCars.Count) log($"the car grid: WARNING: {DroppedCars.Count - dropped} of the cars to leave out aren't in RACECARS.JSON by those names");
        log($"the car grid: {lines.Count} cars, {dropped} left out ({(lines.Count + 48) / 49} pages of 7 x 7); their stats by kind: {string.Join(", ", made.OrderByDescending(m => m.Value).Select(m => $"{m.Key} {m.Value}"))}");
        log($"the car grid's stats (acceleration/top speed/handling), some of them: {string.Join("; ", samples)}");
        return lines;
    }

    // How a kind of car drives, in stars (acceleration, top speed, handling: each kind's add up to StarTotal) -- karts nimble and slow at
    // the top, trucks and tanks slow away but sure in the bends, rockets and gliders fast and floaty, monster trucks all pull, ghosts
    // lively and floaty, ...
    private enum Feel { Roadster, Jeep, Truck, Kart, Bubble, Ball, Cart, Glider, Boat, Monster, Robot, Basket, Ghost, Rocket, Tank, Saucer, Racer, Flyer }
    private static (double Accel, double Top, double Handling) Profile(Feel feel) => feel switch
    {
        Feel.Roadster => (2.5, 3.5, 1.5),     // long and low: fast, wide in the bends
        Feel.Jeep => (2.5, 2, 3),             // sure-footed
        Feel.Truck => (1.5, 2, 4),            // slow away, slow at the top, steady
        Feel.Kart => (3.5, 1, 3),             // nimble: quick away, slow at the top
        Feel.Bubble => (3, 1.5, 3),           // a zippy little egg
        Feel.Ball => (3.5, 2, 2),             // bouncy: all pull
        Feel.Cart => (2, 2, 3.5),             // as on rails
        Feel.Glider => (1.5, 4.5, 1.5),       // fast once going, floaty
        Feel.Boat => (2, 3.5, 2),             // a fan behind it: fast on the straights
        Feel.Monster => (4, 1.5, 2),          // huge wheels, huge pull, low top speed
        Feel.Robot => (2, 2.5, 3),            // steady, precise
        Feel.Basket => (3, 1.5, 3),           // light and handy
        Feel.Ghost => (3, 3, 1.5),            // lively, floaty in the bends
        Feel.Rocket => (1.5, 5, 1),           // the fastest at the top, a handful
        Feel.Tank => (1, 2, 4.5),             // tracks: slow, turns on the spot
        Feel.Saucer => (3, 3.5, 1),           // hovering: quick, sliding
        Feel.Racer => (3, 3, 1.5),            // a race car
        _ => (2, 4, 1.5),                     // Flyer: fast, light in the bends
    };

    // The cars made by hand (the racer entity's, RACECARS.JSON 0-63) by what they are; Halloween's monsters' cars too
    private static readonly Dictionary<int, Feel> HandMade = new()
    {
        [0] = Feel.Racer, [2] = Feel.Glider, [5] = Feel.Ghost, [6] = Feel.Roadster, [7] = Feel.Robot, [8] = Feel.Truck, [9] = Feel.Rocket,
        [11] = Feel.Cart, [12] = Feel.Boat, [13] = Feel.Boat, [14] = Feel.Rocket, [15] = Feel.Saucer, [17] = Feel.Roadster, [18] = Feel.Kart,
        [19] = Feel.Tank, [20] = Feel.Basket, [21] = Feel.Boat, [22] = Feel.Truck, [23] = Feel.Truck, [24] = Feel.Kart, [26] = Feel.Tank,
        [27] = Feel.Basket, [28] = Feel.Cart, [29] = Feel.Jeep, [30] = Feel.Boat, [31] = Feel.Jeep, [32] = Feel.Truck, [33] = Feel.Flyer,
        [34] = Feel.Truck, [35] = Feel.Basket, [36] = Feel.Ball, [38] = Feel.Ball, [39] = Feel.Kart, [40] = Feel.Boat, [41] = Feel.Basket,
        [42] = Feel.Basket, [43] = Feel.Basket, [44] = Feel.Boat, [45] = Feel.Boat, [46] = Feel.Truck, [48] = Feel.Cart, [50] = Feel.Monster,
        [51] = Feel.Roadster, [52] = Feel.Ball, [53] = Feel.Ghost, [54] = Feel.Flyer, [55] = Feel.Roadster, [56] = Feel.Truck,
        [57] = Feel.Flyer, [58] = Feel.Roadster, [59] = Feel.Racer, [60] = Feel.Jeep, [61] = Feel.Cart, [62] = Feel.Jeep, [63] = Feel.Robot,
        [RaceTrackCharacterCars.VampireNumber] = Feel.Ghost, [RaceTrackCharacterCars.WitchNumber] = Feel.Flyer,
        [RaceTrackCharacterCars.ZombieNumber] = Feel.Truck,
        [RaceTrackCharacterCars.TurkeyNumber] = Feel.Cart, [RaceTrackCharacterCars.GooseNumber] = Feel.Boat,
    };

    // A car's stats: its kind's (a cast's car by the style its kind drives, RaceTrackCharacterCars.StyleOf; a car made by hand by HandMade),
    // then -- so that two cars of a kind differ -- half a star (now and then a whole one) moved from one stat to another, picked by the car's
    // number: the same every install, the total always StarTotal, each stat kept to half a star .. 5.
    private static (double Accel, double Top, double Handling, string Feel) CarStats(int number)
    {
        var cast = RaceTrackCharacterCars.Cast;
        var feel = number >= RaceTrackCharacterCars.CastFirst && number - RaceTrackCharacterCars.CastFirst < cast.Length
            ? Enum.Parse<Feel>(RaceTrackCharacterCars.StyleOf(cast[number - RaceTrackCharacterCars.CastFirst]).ToString())
            : HandMade.GetValueOrDefault(number, Feel.Jeep);
        var (a, t, h) = Profile(feel);
        var s = new[] { a, t, h };
        var hash = (uint)(number + 1000) * 2654435761u;
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        var moves = new[] { (0, 1), (1, 0), (1, 2), (2, 1), (0, 2), (2, 0) };
        var pick = (int)(hash % 8);
        if (pick < 7)
        {
            var (from, to) = moves[pick < 6 ? pick : (int)(hash >> 8) % 6];
            var amount = pick == 6 ? 1.0 : 0.5;
            if (s[from] - amount >= 0.5 && s[to] + amount <= 5) { s[from] -= amount; s[to] += amount; }
        }
        return (s[0], s[1], s[2], feel.ToString().ToLowerInvariant());
    }

    // Where LBA1's own temple music (its CD track 6) is: the chosen LBA1 folder when its CD image (GOG's LBA.GOG + LBA.DAT) or the track
    // as a file is there or beside it -- else, since a copy of LBA1's data files alone has no music (the CD's music is audio tracks, not
    // files), the LBA1 of GOG or Steam on this machine, for the music only. Null: none anywhere (the race then plays LBA2's music).
    // (`chosen`: the folder the player chose when none was found -- MusicFolderFor -- tried first)
    private static string? MusicFolder(string lba1, Action<string> log, string? chosen = null)
    {
        Environment.SetEnvironmentVariable(LBAAssembler.Terrain.Temple.TempleMusic.EnvDirectory, null);
        if (chosen is not null && HasMusic(chosen, lba1)) { log($"LBA1's music: from {chosen} (chosen)"); return chosen; }
        if (chosen is not null) log($"LBA1's music: {chosen} (chosen) has no LBA1 CD music any more");
        if (MusicFolderFor(lba1) is not { } dir) { log($"LBA1's music: no CD music in {lba1} nor in a GOG or Steam LBA1 on this machine: the race plays LBA2's music"); return null; }
        if (!string.Equals(dir, lba1, StringComparison.OrdinalIgnoreCase)) log($"LBA1's music: {lba1} has no CD music (LBA1's data files alone); taking it from {dir}");
        return dir;
    }

    // Where LBA1's temple music would be taken from for this LBA1 folder (MusicFolder), without a word: the folder itself, else a GOG or
    // Steam LBA1 on this machine; null when none has it -- the setup window then asks the player where it is (the user, 2026-10-20: "if we
    // can't find the LBA1 music, alert the user and allow them to select where we should copy it from", players reporting no music).
    public static string? MusicFolderFor(string lba1)
    {
        if (HasMusic(lba1, lba1)) return lba1;
        // (GOG's and Steam's LBA1 installs on this PC -- registry, Steam libraries, the usual folders; Steam's Classic keeps its CD tracks as
        // Common\Music\Track_06.mp3: TempleMusic.InstalledLba1Folders)
        foreach (var dir in LBAAssembler.Terrain.Temple.TempleMusic.InstalledLba1Folders().Where(d => !string.Equals(Path.GetFullPath(d).TrimEnd('\\'), Path.GetFullPath(lba1).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
            if (HasMusic(dir, lba1)) return dir;
        return null;
    }

    // LBA2's menu music -- its CD's sixth music, the title theme the menus play (TADPCM6) -- is the one music the CD has as an audio track,
    // not a file in its MUSIC folder (TADPCM1-5): a copy of the CD's files (the user's E:\dump\Test\LBA2\LBA2, 2026-10-20) has none, and the
    // game's menus were silent. GOG's LBA2 has it as LBA2.OGG over its cue sheet LBA2.DAT; a raw image of the CD (.GOG / .bin with a .cue)
    // has it as a track; a rip as MUSIC\TADPCM6.WAV or track6.ogg (the engine's fallbacks: LIB386/AIL/SDL/STREAM.CPP).
    public static bool HasMenuMusic(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return false;
            bool In(string sub, string name) => Directory.Exists(Path.Combine(dir, sub)) && Directory.EnumerateFiles(Path.Combine(dir, sub)).Any(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase));
            if (In("MUSIC", "TADPCM6.WAV") || In("MUSIC", "track6.ogg")) return true;
            var files = Directory.EnumerateFiles(dir).Select(f => (Path: f, Name: Path.GetFileName(f).ToUpperInvariant())).ToList();
            var cue = files.Any(f => f.Name is "LBA2.DAT" || f.Name.StartsWith("LBA2") && f.Name.EndsWith(".CUE"));
            if (cue && files.Any(f => f.Name == "LBA2.OGG")) return true;
            return cue && files.Any(f => f.Name.StartsWith("LBA2") && Path.GetExtension(f.Name) is ".GOG" or ".BIN" or ".IMG" && new FileInfo(f.Path).Length > 100_000_000);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    // Where the menu music would be taken from for this LBA2 folder: the folder itself, else a GOG or Steam LBA2 on this PC; null: none
    // (the setup window then asks where it is)
    public static string? MenuMusicFolderFor(string lba2)
    {
        if (HasMenuMusic(lba2)) return lba2;
        return InstalledLba2Folders().FirstOrDefault(d => !Same(d, lba2) && HasMenuMusic(d));
    }

    // GOG's and Steam's LBA2 folders on this PC: each one's data folder and the one it's in (the music can be beside a Common folder)
    public static IEnumerable<string> InstalledLba2Folders()
    {
        foreach (var dir in LBAAssembler.Terrain.Temple.TempleMusic.InstalledLba2Folders())
        {
            yield return dir;
            if (Path.GetDirectoryName(dir) is { } parent && Path.GetFileName(dir).Equals("Common", StringComparison.OrdinalIgnoreCase)) yield return parent;
        }
    }

    // The menu music into the install when the copy of the LBA2 folder hasn't got it: from the chosen folder, or a GOG or Steam LBA2 on this
    // PC -- the cue sheet and its OGG or image, or the rip's file -- else said in the log (the menus will be silent).
    private static void MenuMusicInto(string lba2, string target, Action<string> log, string? chosen)
    {
        if (HasMenuMusic(target)) { log("LBA2's menu music: in its folder"); return; }
        var from = chosen is not null && HasMenuMusic(chosen) ? chosen : MenuMusicFolderFor(lba2);
        if (from is null)
        {
            log($"LBA2's menu music: WARNING: not in {lba2} (its title theme is an audio track on LBA2's CD, which a copy of the CD's files hasn't got) nor in a GOG or Steam LBA2 on this PC: the menus have no music");
            return;
        }
        var copied = new List<string>();
        // (GOG's small OGG and its cue sheet when it has them -- not its 700 MB image as well)
        var ogg = File.Exists(Path.Combine(from, "LBA2.OGG"));
        foreach (var path in Directory.GetFiles(from))
        {
            var name = Path.GetFileName(path).ToUpperInvariant();
            if (!(name is "LBA2.DAT" or "LBA2.OGG" || name.StartsWith("LBA2") && Path.GetExtension(name) is ".CUE"
                  || !ogg && name.StartsWith("LBA2") && Path.GetExtension(name) is ".GOG" or ".BIN" or ".IMG")) continue;
            var to = Path.Combine(target, Path.GetFileName(path));
            if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(path).Length) continue;
            CopyPlain(path, to);
            copied.Add(Path.GetFileName(path));
        }
        foreach (var name in new[] { "TADPCM6.WAV", "track6.ogg" })
        {
            var rip = Directory.Exists(Path.Combine(from, "MUSIC")) ? Directory.EnumerateFiles(Path.Combine(from, "MUSIC")).FirstOrDefault(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase)) : null;
            if (rip is null) continue;
            Directory.CreateDirectory(Path.Combine(target, "music"));
            CopyPlain(rip, Path.Combine(target, "music", Path.GetFileName(rip)));
            copied.Add("MUSIC\\" + Path.GetFileName(rip));
        }
        log($"LBA2's menu music: not in {lba2} (an audio track on LBA2's CD); taken from {from}{(chosen is not null && Same(from, chosen) ? " (chosen)" : "")}: {string.Join(", ", copied)}");
    }

    // Whether LBA1's temple music (its CD track for `lba1`'s version) is in or beside `dir`: a CD image (LBA.GOG / LBA.iso with its cue
    // sheet, a .cue and .bin) or the track as a file (Steam's Music\Track_06.mp3) -- TempleMusic.Places/Find
    public static bool HasMusic(string dir, string lba1)
    {
        // (Places looks in LBA1_MUSIC_DIR first, which an install sets: the folder alone here)
        var env = Environment.GetEnvironmentVariable(LBAAssembler.Terrain.Temple.TempleMusic.EnvDirectory);
        try
        {
            Environment.SetEnvironmentVariable(LBAAssembler.Terrain.Temple.TempleMusic.EnvDirectory, null);
            var track = LBAAssembler.Terrain.Temple.TempleMusic.MusicNumber(lba1) + 1;
            return Directory.Exists(dir) && LBAAssembler.Terrain.Temple.TempleMusic.Find(LBAAssembler.Terrain.Temple.TempleMusic.Places(dir), track) is not null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException) { return false; }
        finally { Environment.SetEnvironmentVariable(LBAAssembler.Terrain.Temple.TempleMusic.EnvDirectory, env); }
    }

    // A file step tried again while another program holds the file (an IOException: a virus scanner reading an exe just written, Explorer
    // reading its icon) -- every quarter second for up to 10 seconds, then the last error as it was
    private static T HeldRetry<T>(Func<T> step)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { return step(); }
            catch (IOException) when (attempt < 40) { System.Threading.Thread.Sleep(250); }
        }
    }

    // A program's PE header marked a windowed (GUI) program rather than a console one: the optional header's Subsystem field (offset 68 in
    // both PE32 and PE32+), 3 = console, 2 = windows. False when it isn't a console program already (left as it is).
    private static bool WindowedProgram(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        var buffer = new byte[4];
        file.Position = 0x3C;
        file.ReadExactly(buffer);
        var pe = BitConverter.ToInt32(buffer);
        file.Position = pe;
        file.ReadExactly(buffer);
        if (buffer[0] != 'P' || buffer[1] != 'E' || buffer[2] != 0 || buffer[3] != 0) throw new InvalidDataException(Tx.F("{0} isn't a Windows program.", Path.GetFileName(path)));
        var subsystem = pe + 4 + 20 + 68;
        file.Position = subsystem;
        var value = file.ReadByte() | file.ReadByte() << 8;
        if (value != 3) return false;
        file.Position = subsystem;
        file.Write(new byte[] { 2, 0 });
        return true;
    }

    // The menu's picture (SCREEN.HQR entry 4, a 640x480 picture in RESS.HQR's palette 0, the menus' own): the installer's Halloween
    // backdrop, its colours matched to that palette with a little dithering (Floyd-Steinberg) so its night sky's gradients don't band
    private static void MenuPicture(string target)
    {
        const int width = 640, height = 480;
        var screen = Path.Combine(target, "SCREEN.HQR");
        var palette = HqrArchive.Open(Path.Combine(target, "RESS.HQR")).Read(0);
        if (palette.Length < 768 || !File.Exists(screen)) throw new InvalidDataException(Tx.T("LBA2's RESS.HQR has no palette, or there is no SCREEN.HQR."));
        // (the race track build wrote to this file too: as it left it, kept for an install that leaves the build out -- BuiltGame)
        BuiltGame.Keep(target, screen);
        using var png = typeof(GameInstall).Assembly.GetManifestResourceStream("art/menu.png") ?? throw new InvalidDataException(Tx.T("The installer has no menu picture in it."));
        var frame = System.Windows.Media.Imaging.BitmapFrame.Create(png, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        var bgra = new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        if (bgra.PixelWidth != width || bgra.PixelHeight != height) throw new InvalidDataException(Tx.T("The menu picture isn't 640x480."));
        var pixels = new byte[width * height * 4];
        bgra.CopyPixels(pixels, width * 4, 0);
        var error = new float[(width + 2) * 2 * 3];
        var picture = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            var here = (y & 1) * (width + 2) * 3;
            var next = ((y + 1) & 1) * (width + 2) * 3;
            Array.Clear(error, next, (width + 2) * 3);
            for (var x = 0; x < width; x++)
            {
                var p = (y * width + x) * 4;
                var e = here + (x + 1) * 3;
                float r = pixels[p + 2] + error[e] * 0.75f, g = pixels[p + 1] + error[e + 1] * 0.75f, b = pixels[p] + error[e + 2] * 0.75f;
                int best = 0;
                var bestD = float.MaxValue;
                for (var c = 0; c < 256; c++)
                {
                    float dr = r - palette[c * 3], dg = g - palette[c * 3 + 1], db = b - palette[c * 3 + 2];
                    var d = dr * dr * 0.3f + dg * dg * 0.59f + db * db * 0.11f;
                    if (d < bestD) { bestD = d; best = c; }
                }
                picture[y * width + x] = (byte)best;
                float er = r - palette[best * 3], eg = g - palette[best * 3 + 1], eb = b - palette[best * 3 + 2];
                void Spread(int at, float k) { error[at] += er * k; error[at + 1] += eg * k; error[at + 2] += eb * k; }
                Spread(e + 3, 7 / 16f);
                Spread(next + x * 3, 3 / 16f);
                Spread(next + (x + 1) * 3, 5 / 16f);
                Spread(next + (x + 2) * 3, 1 / 16f);
            }
        }
        File.WriteAllBytes(screen, HqrWriter.ReplaceEntry(File.ReadAllBytes(screen), 4, HqrWriter.CompressedEntry(picture)));
    }

    // The race car as the game drives it: the LBA Assembler user's own setup (2026-10-16) -- five gears to 110 km/h, quick off the line,
    // sharp brakes and steering -- against the line-up, with the power-ups, straight onto the grid (no qualifying lap in the file: the
    // engine's race game adds one to the first race, and after that one or Twinsen at the back of the grid, as the player chooses). A track
    // with levels (the Temple's: easy, medium, hard) has them all in its race file, medium its own; the menu's difficulty page adds the
    // player's pick after them (RACEGAME.CPP).
    private static RaceCarSetup Setup() => new()
    {
        Gears = 5, GearTopKmh = new() { 45, 57, 63, 97, 110, 40 }, AccelerationPercent = 300, BrakingPercent = 300, CoastingPercent = 300,
        ReverseKmh = 24, SteeringPercent = 200, Automatic = true, ShowDisplay = true, Opponent = true, MainSkill = 86, RacerSkill = 70,
        PowerUps = true, Qualifying = false, FineWeather = true, OpponentsFightBack = true, StartAtLine = true, Difficulty = RaceDifficulty.Medium,
    };

    // ... and for a time trial: the same car, alone on the track, no mushrooms (the engine hands out a can of Gazogem every lap)
    private static RaceCarSetup TrialSetup()
    {
        var car = Setup();
        car.Opponent = false;
        car.PowerUps = false;
        return car;
    }

    // (a plain copy -- never a link: a link to the game's own file would be changed by the race track build with it)
    // A disc image the game's folder has already -- or, in an update, the game as it was (`asItWas`: Updater.KeepGame) -- the same by its
    // length and its date: not copied again, 700 MB of an update's copying. From the game as it was it comes as a second name for the
    // one file (a hard link), so that a failed update still finds it there to put back; nothing writes to a disc image.
    private static bool HaveAlready(string from, string to, string target, string? asItWas)
    {
        try
        {
            var source = new FileInfo(from);
            if (source.Length < 100_000_000) return false;
            bool Same(string path) => new FileInfo(path) is { Exists: true } have && have.Length == source.Length && have.LastWriteTimeUtc == source.LastWriteTimeUtc;
            if (Same(to)) return true;
            if (asItWas is null || File.Exists(to)) return false;
            var kept = Path.Combine(asItWas, Path.GetRelativePath(target, to));
            if (!Same(kept)) return false;
            return CreateHardLink(to, kept, IntPtr.Zero);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or PlatformNotSupportedException) { return false; }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateHardLink(string newName, string existing, IntPtr security);

    private static void CopyPlain(string from, string to)
    {
        if (File.Exists(to)) { var fi = new FileInfo(to); if (fi.IsReadOnly) fi.IsReadOnly = false; }
        File.Copy(from, to, true);
        var info = new FileInfo(to);
        if (info.IsReadOnly) info.IsReadOnly = false;
    }

    // The game's data as it came on its CD: a game folder's own files may have been changed (an editor's work saved into it -- the
    // user's GOG folder had an old race track build's SCENE.HQR and BODY.HQR, the build found no racer to copy, and the Temple's race
    // came with no opponents and no grid, 2026-10-19), but its disc image (GOG's LBA2.GOG, a raw MODE1 CD) never is. Every copied data
    // file the disc has (its LBA2 folder's HQRs and islands) is written again from it; one that differed is said. No image, or one
    // that can't be read: the folder's files stay.
    private static void RetailFromDisc(string? image, List<string> copied, Action<string> log)
    {
        if (image is null) { log("LBA2's data: the folder's own (no CD image beside it)"); return; }
        try
        {
            using var disc = new LBAAssembler.Lba1.Runtime.Lba1Iso(image);
            var onDisc = disc.Files.Where(f => f.Path.StartsWith("/LBA2/", StringComparison.OrdinalIgnoreCase) && f.Path.Count(c => c == '/') == 2)
                .GroupBy(f => Path.GetFileName(f.Path).ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
            var taken = 0; var changed = new List<string>();
            foreach (var to in copied)
            {
                var name = Path.GetFileName(to).ToUpperInvariant();
                if (Path.GetExtension(name) is not (".HQR" or ".ILE" or ".OBL") || !onDisc.TryGetValue(name, out var entry)) continue;
                var bytes = disc.Read(entry);
                if (new FileInfo(to).Length != bytes.Length || !File.ReadAllBytes(to).AsSpan().SequenceEqual(bytes))
                {
                    changed.Add(name);
                    File.WriteAllBytes(to, bytes);
                }
                taken++;
            }
            log($"LBA2's data: {taken} files as they are on the CD image ({Path.GetFileName(image)})" +
                (changed.Count > 0 ? $"; the folder's own {string.Join(", ", changed)} had been changed: the CD's used" : ", the folder's the same"));
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or EndOfStreamException)
        {
            log($"LBA2's data: the folder's own (its CD image {Path.GetFileName(image)} could not be read: {e.Message})");
        }
    }

    // Progress said as it is made (Progress<T> posts it to the window's thread, later: after a windowless install's log is closed)
    private sealed class Direct<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    // Two big files the same: their sizes, and their first and last megabytes
    private static bool SameFile(string a, string b)
    {
        if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
        using FileStream fa = File.OpenRead(a), fb = File.OpenRead(b);
        var size = (int)Math.Min(1 << 20, fa.Length);
        byte[] ba = new byte[size], bb = new byte[size];
        foreach (var at in new[] { 0, fa.Length - size })
        {
            fa.Position = fb.Position = at;
            fa.ReadExactly(ba); fb.ReadExactly(bb);
            if (!ba.AsSpan().SequenceEqual(bb)) return false;
        }
        return true;
    }

    private static bool Same(string a, string b) => string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    // The voices: the chosen languages' packs (VoicePacks; build.ps1, tools\pack_voices.py) hold each clip under the hash of its words;
    // the built game's own texts pick theirs and it goes in as <game>\VOICES\<EN|FR|DE|SP|IT|PO>_<file>_<text id>.ogg, the clip the engine
    // plays for a text (MESSAGE.CPP SpeakClip) -- LBA Assembler's VoiceClips, which says why by the words: this build's ids (its tracks,
    // the player's shared ones) are its own. No packs: VOICES\ emptied, the retail game's own voices only.
    private static int InstallVoices(string target, byte[] retailText, IReadOnlyList<string> packs, Action<string> log)
    {
        var streams = new List<Stream>();
        try
        {
            foreach (var p in packs) streams.Add(File.OpenRead(p));
            return VoiceClips.Install(target, retailText, streams, log);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            log($"voices: WARNING: left out: {e.Message}");
            return 0;
        }
        finally { foreach (var s in streams) s.Dispose(); }
    }
}
