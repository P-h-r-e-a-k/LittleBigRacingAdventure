# Little Big Racing Adventure

Kart races across the islands of *Little Big Adventure 2* -- a track on every island, a story mode that races its way through the game,
time trials, ghosts and two-player races -- played on LBA Assembler's LBA2 engine with a menu of its own in the retail game's style. It
began on 2026-10-17 as *Little Big Halloween Racing Adventure*, a Halloween special (a kart race through the Temple of Bù from *Little Big
Adventure*, rebuilt as an island in LBA2 and decked out for Halloween); that race is still in it, under Specials. Since 2026-11-25 the
menu, the installer and the icon have a year-round racing look (an island road at sunset, chequered flags), drawn by `tools\make_art.ps1`;
the icon is Twinsen's head and shoulders in his racing overalls, no helmet, in front of a chequered flag (his portraits in `tools\art`,
drawn from the game's own body).

The game is made on the player's machine from their own copies of LBA1 and LBA2: nothing of either game is in this repo or in the
installer.

## What the installer does

`LBRA-Setup.exe` asks for three folders: LBA1's, LBA2's (GOG and Steam installs are found on their own) and one to install into. Then:

1. LBA2's data is copied in (its HQRs, its islands, its disc image and music; one disc image when GOG's folder has the same one twice).
   The games' own folders are only read, never changed. The HQRs and islands are then taken from the disc image (GOG's `LBA2.GOG`),
   as they came on the CD: a game folder an editor has saved into still installs the retail game (setup.log names any file that
   differed). Copies an editor kept beside its edits (`Orig*.HQR`, `_*.HQR`) are left out.
2. LBA1's HQRs are copied to `lba1\` (the temple is built from its scenes).
3. LBA Assembler's race track build makes every track in the copy: Track select's fifteen (Polar Island and the palace and Island CX
   made as islands of their own) and the Temple of Bù island with its Halloween race.
4. The game goes in: LBA Assembler's engine as `LBRA.exe`, the race files (`specials\`, `tracks\`), the menu
   (`RACEGAME.TXT`), the menu's picture (the racing backdrop, written into the copy's `SCREEN.HQR` in LBA2's own palette) and
   `portable.txt`, so saves, settings and best times stay in the install folder (`User\LBA2\`).
5. The updater: the setup copies itself to `Update\LBRA-Setup.exe` and writes `Update\install.json` (the LBA1 and LBA2 folders it
   installed from, when, and which file of the site it was, if known).

LBA1's music (the temple's CD track) is looked for in the LBA1 folder and in a GOG or Steam LBA1 on the PC. When none has it, the
setup window says so and asks for the folder it's in (LBA1's CD image -- `LBA.GOG`, `LBA.iso`, a `.cue` and `.bin` -- or its tracks,
`Track_06.mp3`), or installs without it (the race then plays LBA2's music); the folder is kept in `install.json` for updates, and
`--install` takes it as a fifth argument. After an install that worked the Install button stays greyed.

A desktop shortcut (named after the game, starting `LBRA.exe`) is optional. The window shows only the install's progress; what it did
goes to `<folder>\setup.log`. `LBRA-Setup.exe --install <LBA1> <LBA2> <folder>` installs without the window (the same log). The game's
copy of the engine is marked a windowed program, so no console window opens beside the game; its window is titled "Little Big Racing Adventure". Installing over an older install (the
game was `Little Big Halloween Racing Adventure.exe` until 2026-10-19) removes the old exe and moves the desktop shortcut to `LBRA.exe`;
the player's `User\` folder is never touched.

The setup speaks the game's six languages (English, French, German, Spanish, Italian, Portuguese). Its window opens in Windows' own
language (English when Windows' is none of the six), and the globe at its top right changes it; while the player hasn't ticked the game's
languages themselves, the game's language follows the setup's. The windows the game opens (an update, shared tracks and the track
maker, sharing and importing ghosts, a report after a failed update) are in the language the game is played in: the game hands it over
as `LBRA_LANGUAGE` (EN FR DE SP IT PO), else the language it was installed to play in. Its messages are its own windows, their buttons
saying what each does in that language, not Windows' OK and Cancel. The words are in `Installer\SETUPTX.TXT`, a row a line in the six;
`python tools\setup_tx.py check` finds any line the code shows without a row. `setup.log` and `update.log` write their own lines in
English (an install's steps and an error shown to the player are logged as shown).

## Updates

The game updates from the newest release on GitHub, <https://github.com/P-h-r-e-a-k/LittleBigRacingAdventure/releases/latest/download/LBRA-Setup.exe>: publishing a release with `LBRA-Setup.exe` attached is all it takes. A draft or a pre-release isn't offered. Installs from before this change still look at <https://lbabirthdayevent.com/LBRA-Setup.exe>, so a setup with this change has to go up there once to bring them over.

- **When**: the game, at its start (never in LBA Assembler's Play, any run with the engine's command harness, or player 2's game), starts
  `Update\LBRA-Setup.exe --check-update "<folder>" --wait-pid <the game>` hidden, and plays on: it doesn't wait for the check. Options >
  **Updates and feedback** > **Updates**: **Check for updates: On launch / Weekly / Manually** (`update_check=launch|weekly|manual`, on
  launch by default; a game with the old `updates=off` becomes Manually), **New versions: Automatic / Ask first** (`updates=auto|ask`), and
  **Check for updates now**; under them what the last check said (`Update\status.txt`).
- **The check** (no window): a HEAD request over HTTPS; a new version is an ETag other than the one installed from -- or, for an install
  whose source isn't known (a setup run by hand), a file newer than the install or of another size. It is downloaded to
  `Update\LBRA-Setup.new.exe` (three tries) and kept only if it is whole (its length as the server said, a Windows program, .NET's
  single-file bundle complete to its last file), the LBRA setup (product and assembly name) and no older than the installed one (the
  setup's version is its build's date and time, `build.ps1`). Anything else is deleted and never run; a file refused for what it is
  isn't downloaded again. The same build as the installed one is only recorded.
- **Installing**: only once the game is closed. Automatic: `LBRA-Setup.new.exe --update "<folder>"` runs; Ask first: "A new version of
  Little Big Racing Adventure is ready. Install it now?" -- **Install**, or **Later** (the download kept for the next check).
  `--update` reinstalls into the same folder from the stored LBA1 and LBA2 folders with a small progress window, keeps `User\` (saves,
  settings, best laps), becomes `Update\LBRA-Setup.exe`, records the file it came from and starts `LBRA.exe` again. If the stored folders
  are gone it says so and opens the setup window, filled in.
- **What an update leaves out**: it moves the game's files to `Update\before` (it doesn't copy them) and installs into the emptied
  folder, so an updated game is file for file what a new install is; what the folder had that the new game has none of goes back
  afterwards. If the update fails, the game is moved back as it was; one stopped half way (the PC switched off) is put back by
  whichever comes first of the game's next update check (once the game, which can't start, has closed: it starts the time after),
  the next update and an install over the folder (`Update\before.txt` says the whole game is in there). The race track build writes down what it was
  made from and what it made (`Update\built.json`: the build's own code and the files the setup carries for it, read from the
  program itself, and the SHA-256 of every file of LBA2's and LBA1's it was given and of every file it wrote). An install over it
  whose build would be the same -- a new engine, a new setup, a voice -- finds the built files whole and leaves the build out
  ("Checking the race tracks"); anything else and it builds. A build that does run keeps what it worked out at length (the rendered
  bricks, the racing lines, the synthesised sounds) in `Update\cache`, each piece under a key made of the code that makes it and
  everything that code can see, so a piece whose code and inputs didn't change isn't worked out again, and one that did is (LBA
  Assembler's `Terrain\BuildMemo.cs`). Both can be deleted at any time; a damaged or stale file in either is noticed and that part
  built afresh. `setup.log` says what was kept and how long each part took ("the race tracks: ...", "build cache: ...", "times: ...").
  For tests: `LBRA_BUILD_SKIP=0` builds whatever was built before, `LBRA_BUILD_CACHE=0` neither keeps nor uses the cache, and
  `LBA_BUILD_CACHE_CHECK=1` works every kept piece out again and stops on a difference. `LBRA_BUILD_STAMP=<file>` writes down
  every single thing counted when two builds are told apart: one from each setup, compared, says why an update built again.
- Every step goes to `Update\update.log`.
- For tests only: `LBRA_UPDATE_URL` (or `--update-url`) points the check at a server on `http://localhost` / `127.0.0.1` (nothing else
  is taken), `LBRA_UPDATE_NO_RELAUNCH=1` leaves the game closed after an update, `LBRA_DESKTOP_DIR` stands in for the desktop. A
  headless run of the game as a player starts it (`LBRA.exe --headless --no-audio`, no harness flags) reaches the menu and the check.

## The game

The main menu: **Story Mode** (greyed until the full game), **Racing**, the game's own **Options** (eight pages, each setting on
the page it is about: **Gameplay**, **Display**, **Graphics**, **Sound**, **Language and text**, **Controls**, **Camera**, **Updates and feedback**), **Quit**. **Racing** holds **Track select**, **Specials**, **Multiplayer**, **Best laps** and **Shared tracks**.
**Story Mode** holds **Play Demo**, **New story**, **Continue the story** (where the story was last saved, as you entered a scene), **Load Save** (any of your saves, the autosave among them, from the same list as the game's own Load) and **Difficulty**.
**Esc** in a race or time trial opens the pause menu instead: **Resume Game**, **Restart**, **Change car**, **Change track** and **Main menu** (Esc goes back, and Esc there resumes). Online and in the story, Esc opens the main menu with **Resume Game** at the top.
**Updates and feedback** (in Options) holds **Updates**, **Bug reports** (whether they go by themselves), **Report bug** and **Request feature**. **Report bug** takes a short description (up to 120 characters) and puts it on this project's public GitHub page with the game's logs, with names, folders and addresses removed first; **Request feature** does the same with your idea and sends no logs.
**Quit** asks first, "Quit the game?": **No** (the row it opens on, or **Esc**) goes back, **Yes** leaves. The window's X closes the game straight away.

- **Bug reports:** if the game stops unexpectedly or an update fails, it asks once whether to send reports, then does as you said. A report is an issue on this project's public GitHub page with the game's log in it, with names, folders and addresses removed first. Options, Updates and feedback, Bug reports turns them on or off, and sends one yourself.
- **Multiplayer:** race other people, one of you hosting. Host a race and Join a race look for a new version first, and offer to update and start again, so everyone is on the same one. **Host a race** takes a password if you want one (Enter for none) and a port (UDP 21997 unless you change it), asks your router to open that port and
  shows the address to give your friends. If the router says no, forward the port by hand, or type one it already sends to this PC; the lobby still shows your address. A PC with its own IPv6 address on the internet shows that too. **Join a race** takes either address, typed or pasted with
  Ctrl+V, and asks for the password if there is one. Everyone meets in the host's lobby, where the host sets the laps and whether there's a qualifying lap. When the host presses
  Enter, each round goes: a **vote** for the track (30 seconds, ties drawn), **60 seconds to choose a car**, then a **qualifying lap** each that sets the grid, or a grid dealt at
  random if the host turned it off, then the race and back to the lobby, where more people can join. Type in the lobby to chat: Enter sends, Esc clears. You can also join a race that has already started. Cars touch, and power-ups work between players: mushrooms, balls, penguins, oil and lightning all reach the others.
  Online times don't go in Best laps. Games with the same tracks and cars can race whatever their builds; if yours differs from the host's, it says which versions.
  **Two players on this PC** splits the screen side by side or one above the other, or gives each player a screen of their own, picked from a list. Each player has their side of the keyboard in a race: player 1, on the left, **W A S D**,
  **Q** for items, **E** the handbrake and **R** the view; player 2, on the right, the **arrow keys**, **right Ctrl** for items (and to pick in the menus), **right Shift** the handbrake and **/** the view (each player's keys can be changed: Options > **Controls** > **Two players, one keyboard**). A controller if there is one for them; with two controllers each player has one.
- **Options, Controls:** every control can be changed, on the keyboard and on a controller, and **on foot** and **in the car** separately,
  so one key can do one thing while Twinsen walks and another while he drives: **Keyboard: on foot**, **Keyboard: in the car**,
  **Controller: on foot**, **Controller: in the car**, and **Two players, one keyboard**. Each page lists its actions with two keys
  each: pick one and press the new key (Esc, or a pad's B, keeps the old one). A key already used on the same page is refused; on foot
  and in the car are separate pages, so sharing a key between them is fine. **Default Configuration** puts that page back as it came,
  **Accept Configuration** keeps the changes (saved at once, in `lba2.cfg`). In the car every action not on the car's page works as on
  foot, unless its key was given to a car action. The menus always take the arrows, Enter and Esc, whatever is changed.
- **Menus with a controller:** **A** picks, **B** goes back, **Start** closes the menu.
- **Options, Camera:** every camera setting on one page -- **Outdoors** (Auto, Classic, or Auto in a car), **Indoors** (Follow or
  Classic), **Movie camera** (the cut scenes' own angles) and **Race view** (inside the car, just behind, further back).
- **Options, Gameplay:** the **Mini-map**, and **Scenes**: start afresh when you walk back into them, or stay as you left them.
- **Options, Display:** full screen or a window, the resolution, **On losing focus** (the game pauses while another window is in front, or keeps playing), Vsync, and films and pictures fitted to the screen or at their original size.
- **Options, Graphics:** the **Renderer** (software, OpenGL, or Direct3D 12 / Vulkan), smooth textures, the level of detail and **Sky in races** (off by default: the sky goes for the race and comes back when it ends); with a graphics card drawing, the picture's quality and the far ground too.
- **Options, Sound:** the volumes, and left and right swapped. **Options, Language and text:** the language of the words and of the voices, and subtitles.
- **Options, Updates and feedback:** reports and ideas, and **Updates**: when to check (on launch by default, weekly or manually) and whether a new version installs itself or asks first.
- **Track select** (for now behind a code): choosing it asks for the code -- type the digits (the keyboard's row or its keypad; each
  shows as a star, Backspace takes one back), **Enter** to open, **Esc** back. A wrong code says "Wrong code" and empties; the right
  one (**1234**) opens Track select for the rest of the run (it isn't kept: the next start asks again). The code is the installer's
  `tracks_code=` line in `RACEGAME.TXT`, so it can change without a new engine; without the line there is no code.
  Then the tracks, in this order, each with its best lap beside it (up and down, Enter, Esc back; the mouse too -- the scrollbar at
  the list's right edge shows where you are, and a click or a drag on it, or the mouse wheel, scrolls the list):
  1. Polar Island (a sprint from the dock to the peak: start to finish once)
  2. Citadel 1 (the storm: in the rain, against Raph's time)
  3. Citadel 2 (the town circuit, once the storm is over)
  4. Desert Island
  5. Emerald Moon
  6. Otringal
  7. Celebration 1 (the lava lake)
  8. Island of the Francos
  9. The Elevator Platform (the rollercoaster)
  10. Wannies Island
  11. Mosquibees Island
  12. Volcano Island
  13. Island CX
  14. The Palace (the Emperor's palace: a sprint through its rooms, out of the round window)
  15. Celebration 2 (the statue)

  (Renamed on 26 October 2026 from Citadel Island: the storm / the town, The Emerald Moon, Celebration Island: the lava lake /
  the statue and The Emperor's palace: an update keeps your best laps and your ghosts of them under the new names.)

  Each track: a **Race** (its own line-up and power-ups, three laps; a sprint once from start to finish -- won or lost, the menu
  follows, no story's waking up) or a **Time trial** (Twinsen alone, no power-ups; its fastest lap, or a sprint's time, goes to Best
  laps, and it first asks **how many laps** -- 1, 3, 5, 10 or **Endless: until you stop** -- and which **ghost** to race, see
  below) -- a time trial starts a run-up behind the start line, with the 3, 2, 1 countdown, so the car is up to speed as
  the first lap starts; then, for a race against opponents, its **difficulty** (6 November 2026: every track's, no longer only the
  Halloween track's): **Easy** (the opponents slower, at the Easy ghost's pace, easing off ahead of you, never pushing harder behind,
  items from half the rows), **Medium** (the race as it always was) or **Hard** (the opponents quicker and pushing harder behind you,
  holding their attacks until they would hit you); the last one chosen comes up first; then the **car grid**; then, for a race, the
  qualifying question as for the specials (not on a sprint). Story Mode keeps a difficulty of its own (its page's **Difficulty** row,
  asked at **New story**), for every story race. Best laps goes
  through every track once Track select is open.
- **The car grid** (Track select's car page): every car of the game, 7 x 7 on a page (223 cars: five pages) -- Twinsen's Halloween
  buggy first, his pumpkin F1 (locked as on the Halloween car page until the Halloween race is won, then for time trials), the digger, Halloween's
  monsters' cars (the vampire's coffin, the witch's broomstick, the zombie's hearse), then the cars made by hand for the islands' people
  and the cast's cars. The arrows go through them (a row up and down, on to the next page past the ends), **Page up** / **Page down** a
  page; the car chosen is framed in orange and shown large on the right, turning, with its name and stars; **Enter** (or a click on
  it) races it, **Esc** goes back. **Type letters** to find a car by name (**Backspace** takes one back), and **Tab** (or a click on its
  line) shows the cars strongest in Acceleration, Top speed or Handling, the strongest first; **Esc** clears these first.
  The small cars are drawn once as their page opens. The last car taken is remembered
  (`grid_car=` in `RACEGAME_SETTINGS.TXT`).
  Every car has its own stats, adding up to the same 7.5 stars (the pumpkin F1, a prize, has more): the Halloween car page's cars keep their own (the table below); every
  other car's come from what it is -- karts and bubble cars nimble and quick away but slow at the top, trucks and tanks slow but sure
  in the bends, rockets and gliders fast and floaty, monster trucks all pull, ghost cars lively and floaty, boats fast on the
  straights, mine carts as on rails -- with half a star (now and then a whole one) moved between two stats by the car's own number, so
  two cars of a kind differ; the same on every install.

- **Make a track**: **Racing > Shared tracks > Add or remove tracks... > Make a track...** opens a track maker, no editor needed. Pick
  one of the game's islands, then lay track pieces on its map: straights, bends, hairpins, a jump, a loop, the pit lane, the Ramp and
  spirals. Click near a yellow ring to join a piece on; **Q**/**E** turn it, a right click takes one away, **Ctrl+Z** undoes. Or start
  from a ready-made **Oval**, **Oval with jumps**, **Oval with loops** or **Spiral climb**, and **Close the lap** adds the pieces that
  bring the road's end back round to its start. **The track** list checks it as you go: ✓ fine, • worth knowing, ✗ stops it, with
  red rings on the map where the problem is. **Save to my shared tracks** puts it in your shared tracks folder as a `.lbrtrack`
  file: build it in to race it, and send the file to friends to race them on it.
- **Opening a track file**: double-click a `.lbrtrack` file a friend sent you and the game's setup adds it to your shared tracks and
  opens the list, ready to build in.
- **Shared tracks**: tracks made in the track maker, or drawn in [LBA Assembler](https://github.com/P-h-r-e-a-k/LBAAssembler) and
  shared as `.lbrtrack` files (**Share for LBRA...** in its race track window or its Build > Race track panel), on any of the islands. A file holds only the route and the island it's drawn on, none
  of the game's data: the game builds the track from your own copy of LBA2 on a copy of that island, so the island's own track stays as
  it is. Every file in the shared tracks folder (`User\LBA2\Tracks`) is built in, as many as there are. **Open the shared tracks
  folder** at the bottom of the list opens it in Explorer: put files there, come back to the page, and **Build in the folder's new
  tracks** appears at the bottom of the list. **Add or remove tracks...** does the same from the setup's window instead: **Add a
  track file...**, **Take out**, then **Build them into the game**. Either way the game closes, is built again with them (a few
  minutes, as an update is, longer with many tracks) and starts again; updates build them in too. Each shared track has a **Race**
  and a **Time trial**, as Track select's do, and they're in the online vote (it scrolls when there are many). To race a friend
  online, both of you need the same shared tracks: the game says "+N shared" after its version when it turns someone away. A file
  that can't be read, or a track that can't be built, is left out on its own, and the page says why under its last row
  (`setup.log` has the details). A copy is the island's ground and buildings: what its own track's build adds by name (the Long
  Table's feast, the temple's Halloween, Island CX's cannons) stays with the island's own track.
- **Specials**: **Thanksgiving: The Long Table** is an island made from nothing, Canada in October and the United States in November: a figure of eight over a giant
  harvest table and under it, with geese, gravy, cranberry spills, footballs, pumpkin boats and parade balloons; a **Race** of three laps or a **Time trial**. Still under
  development: greyed on the page, under a banner, until its code is typed there.
  The Halloween track, then a **Race** (five laps against Halloween's monsters -- the vampire in his coffin, the one
  to beat, the witch on her broomstick and the zombie in his hearse -- with the power-ups: the pumpkins on the road; the School
  of Magic's assistant drops the flag at the start, standing on the road between the grid's two columns with the cars setting off
  either side of her, then hops off to her plinth beside the road at the line to wave the chequered flag at the finish; the red magic
  ball follows the track to the car in front) or a **Time trial** (Twinsen alone, five
  laps, no pickups and no power-ups at all; its fastest lap goes to Best laps). A race then asks its **difficulty**:
  - **Easy**: the monsters slower, easing off when they are ahead of you and never pushing harder behind you, taking items from fewer of
    the pumpkin rows; the witches throw half as often.
  - **Medium**: the race as it always was.
  - **Hard**: the monsters quicker and pushing harder when behind you, holding their penguins, oil and magic balls until they would hit
    you; the witches throw more often.

  The last one chosen comes up first next time. Then the car, each turning on the page (left and right to choose, Enter to race, Esc
  back): Twinsen's Halloween buggy (his own buggy painted pumpkin orange, with bats on its sides and its back; the page opens on it),
  Twinsen's pumpkin F1 (locked until you win), the digger (LBA1's Polar Island bulldozer, Twinsen at its wheel), Zoe's car, the Emperor's car, the Dark Monk's car, the priest's car, the guitarist's
  guitar, the trooper's tank, Dino-Fly, the Tralu's cave, the skeleton's ghost car, the little Tralu's monster truck and the third
  quetch child's kart. Under each car's name its stats, 0 to 5 stars in half stars: **Acceleration**, **Top speed** and
  **Handling**. Every car's stars add up to the same 7.5, so what a car has more of it pays for in the others (all but the pumpkin F1,
  the prize: the most acceleration and handling there is, for 12.5 stars), and the race drives it
  by them: the Halloween buggy's 2.5 stars each are the track's own car; from there, up to 5 stars gives up to half as much pull again,
  8 % more top speed and a fifth more steering, and fewer stars as much less. (A time trial uses the car too; Best laps shows it.)

  **Unlocking the pumpkin F1**: until then it is on the car page dark, under a padlock -- "Win the Halloween race to unlock" -- and
  can't be taken. Win a race (first over the line, at any difficulty) and, a moment after the line, the congratulations: fireworks over
  the menu's Halloween night, with their sound, the pumpkin F1 turning, "Twinsen's pumpkin F1 is unlocked for your time trials!"
  (Enter, Esc or a click goes on; it ends by itself with the fireworks, after half a minute). It comes once; the unlock is kept
  (`pumpkin_unlocked=1` in `RACEGAME_SETTINGS.TXT`). From then on the pumpkin F1 is yours for **time trials**; on the car page for a
  race it shows "For time trials" and isn't taken. A race's end says **You win!** or the place you finished in (or who beat you).

  | Car | Acceleration | Top speed | Handling |
  | --- | :-: | :-: | :-: |
  | Twinsen's Halloween buggy | 2.5 | 2.5 | 2.5 |
  | Twinsen's pumpkin F1 (won: time trials; 12.5 stars, not 7.5) | 5 | 2.5 | 5 |
  | The digger (the buggy's, slower away: 7 stars, not 7.5) | 2 | 2.5 | 2.5 |
  | Zoe's car | 3 | 1.5 | 3 |
  | The Emperor's car | 2 | 4.5 | 1 |
  | The Dark Monk's car | 1.5 | 4 | 2 |
  | The priest's car | 2 | 2.5 | 3 |
  | The guitarist's guitar | 4 | 2 | 1.5 |
  | The trooper's tank | 1.5 | 2.5 | 3.5 |
  | Dino-Fly | 3.5 | 3.5 | 0.5 |
  | The Tralu's cave | 1 | 4 | 2.5 |
  | The skeleton's ghost car | 3 | 3 | 1.5 |
  | The little Tralu's monster truck | 4 | 1.5 | 2 |
  | The third quetch child's kart | 3 | 1 | 3.5 |
- **Qualifying**: the first race always starts with a qualifying lap (no power-ups on it; its time places Twinsen on the grid; the
  monsters wait in the slip lane beside the start line meanwhile). After that, a race asks after the car page: **Qualifying lap**, or
  **Skip** and start at the back of the grid. The last answer is remembered.
- **Best laps**: the fastest laps of each track (the page shows five), with the car: each time trial's fastest lap and every qualifying lap -- the laps
  driven with no power-ups (a time trial is the same at every difficulty; a race's laps never count). A time trial's best lap is kept
  the moment it is over the line -- leave the trial early and it stays. At the end of a time trial the screen shows its best lap and the rank it
  took, and the whole time under it. The whole five-lap times kept by earlier versions stay in `BESTTIMES.TXT` but aren't shown as laps.
  Each track's page shows the ghost of the hardest level you have unlocked there. After the tracks (with Track select open: page 17),
  **All tracks** lists every track's best lap and the **sum of best**: Enter on the sum plays your best lap of every track back, one
  after another; **Copy as an image** puts a picture of it -- your name, Track name / Time / Car used, the sum of best -- on the
  clipboard to paste into a chat, and saves it as `Best laps.png` beside your settings.
- After a race the game goes back to the menu by itself, on the line you chose last (Track select, Specials or Best laps).
- **Restart**: the menu in a race (Esc) has **Restart the race** / **Restart the time trial** under Resume Game -- the same track,
  car, difficulty, ghost and laps from the start (watching a ghost: **Watch again from the start**).
- **Time trial display**: over the lap the display shows **Best time** -- the track's best lap from Best laps (`--:--.--` before there
  is one), or the trial's own fastest lap as soon as one beats it. At the end of every lap, in races and time trials, the lap's time
  stays on the lap line for two seconds before the next lap's clock runs, in gold when it is a new best time.
- **Ghost car** (2026-10-24): every time-trial lap is recorded, and a lap faster than your best one becomes that track's ghost. From the
  next lap on, the ghost drives round with you as a see-through car. At each checkpoint and at the line, the display says how far
  **ahead** (green) or **behind** (red) of it you are; the line above Best time shows the ghost's lap time. A sprint (Polar Island, the
  palace) records its run from start to finish the same way.
  - The recording isn't your key presses. The game moves the car by however long each frame took, so the same keys would drive a
    different lap on another PC. It records where the car was at each moment, so a ghost looks the same on any machine.
  - **Ghosts to beat** (2026-10-25): every track comes with an **Easy**, a **Medium** and a **Hard** ghost, in the game folder's
    `ghosts\`. Easy and Medium are Twinsen's Halloween buggy driven at an easy and a steady pace. Hard is the quickest car for that
    track, flat out, taking the track's shortcuts (on the Temple of Bú: the hidden passage and the drop off the end spiral). The
    display names the ghost you race ("Hard ghost 0:46.28").
    On Wannies Island the frog's mouth decides every lap, so its ghosts are only a fraction of a second apart.
  - **Extreme** (2026-10-25): a fourth ghost on every track, meant to be almost impossible to beat. It is the fastest of several cars
    for that track, each driven flat out with everything the test pilot has: the track's shortcuts, a racing line pulled tight
    across the road (cutting the bends as wide as the road allows), and **handbrake slides** round the bends where a slide turns
    the car quicker than the steering can. Its lap is the fastest of all those tries.
  - **Racing a ghost** (2026-10-25): pick the track, then **Time trial**, and the **Race a ghost** page asks what to race: **No
    ghost**, **Your best lap**, or the **Easy**, **Medium**, **Hard** or **Extreme** ghost, each with its lap time. Medium is locked
    until you beat Easy on that track, Hard until you beat Medium, and Extreme until you beat Hard ("Medium ghost: beat Easy"). Beat one and the display says **You beat the Easy
    ghost! Medium unlocked**. A lap faster than a harder ghost's time unlocks past it too: racing Easy and beating Medium's time
    says **You beat Easy and Medium! Medium and Hard unlocked**. Whichever ghost you race -- No ghost, Your best lap or another
    person's -- a lap faster than a game ghost's time counts as beating it: **You beat the Hard ghost's time! Extreme unlocked**
    (a player's report, 2026-10-26: beating Hard's time with no ghost raced unlocked nothing). Each track keeps its own unlocks (`ghost_beaten=` lines in
    `RACEGAME_SETTINGS.TXT`), and the page opens on your last choice. Esc on the car page goes back to it.
  - **Laps** (2026-10-25): before the ghost, a time trial asks **How many laps?**: 1, 3, 5, 10, or **Endless: until you stop**
    (`trial_laps=` in `RACEGAME_SETTINGS.TXT`; the last choice comes up first). An endless trial counts "Lap 7" with no end; its
    fastest lap goes into Best laps as soon as you drive it, so stopping through the menu loses nothing. On the sprints (Polar Island,
    the palace) the page asks **How many runs?** instead: over the finish line, the run's time stays on the display a moment and the
    car is put back on the grid for the next run ("Run 2/3"), no restart needed; each run counts as a lap does (ghost, Best laps).
  - **A missed checkpoint** (2026-11-01): in every mode, as soon as the game sees you've missed one, "Missed checkpoint 3" comes
    up and the car is put back on the road just before it, so a cut corner costs seconds, not a lap. Crossing the start line of a
    time trial with one still missed starts the lap again, its clock from zero.
  - **Best laps**: one track at a time, its **five fastest laps** with their cars, and under them **Watch**: **Your best lap** or
    **Ghost: Easy / Medium / Hard / Extreme**. **Up**, **Down** move between the track's name and the two Watch lines. On the
    track's name, **Left**, **Right** go through the tracks; on the ghost line they go round Easy, Medium, Hard and Extreme. **Enter** plays the line chosen
    back, the camera behind it, round and round until Esc. Any level can be watched, locked or not.
  - "Your best lap" says **Your recorded lap** when a faster lap in the list has no ghost (laps driven before ghosts were recorded).
  - **Sharing** (2026-10-26): the Race a ghost page's last line, **Other people's ghosts**, lists the ghosts other players shared
    with you for that track -- each person's quickest, by name and lap time; choose one to race it (the display names them). Under
    the list:
    - **Share my ghosts...** puts all your ghosts (your best lap of each track) into one zip under the name you give (remembered for
      next time), saved where you choose: `LBRA ghosts - <name>.zip`. Send it to a friend.
    - **Import ghosts...** takes a zip a friend sent (or `.ghost` files) and installs them; the page shows them at once.
    Ghosts are text files in `User\LBA2\GHOSTS\`: yours are named after the track (`Otringal.ghost`), other people's
    `<track> - <name>.ghost`. "Your best lap" is always your own.
- **Mini-map**: a small map of the whole track in the bottom-right corner while you race, with a dot for every car -- yours the big
  yellow one, each monster its own colour. Options > **Gameplay** > **Mini-map: On / Off** turns it off or back on
  (`minimap=` in `RACEGAME_SETTINGS.TXT`; on at first). It is hidden behind the menu and the pause, and once you finish.
- **Camera**: three views -- **inside the car** (the driver's view: the car itself isn't drawn, and the view climbs and dips with
  it on the temple's ramps and stairs), **just behind** (the camera as it was up to 2026-10-20) and **further back** (farther behind
  and higher: the car smaller and lower in the picture, more of the road ahead in view; the first time). **V** (a pad's **Back**
  button) goes round them during a race, the view's name shown a moment; Options > **Camera** > **Race view** too
  (Enter goes round them). The last one chosen is kept (`camera=0|1|2` in `RACEGAME_SETTINGS.TXT`).

The first time: before the first race or time trial a **Controls** page, and before the first race a **Power-ups** page (every power-up
of the track in its item box, with what it does) -- in Story Mode as the first race with power-ups lines up on its grid. Enter turns
the pages, Esc skips them; they show once. Every key, on foot and in the car, is on Options > **Controls**.

Driving (the keys as they come; Options > Controls changes any of them, and the Controls page shows them as set): the arrow keys,
**Ctrl** uses the power-up in the item box (the behaviour menu has no use in the car), **Z** is the
handbrake (a pad's **B** button): hold it into a tight corner and steer -- the back of the car steps out and it slides round, losing
some speed -- then let go and the tyres grip again, the car pointing down the road. The gears change by themselves. **Shift** (a pad's **Y**) opens
the inventory in the car when you're driving about, though not during a race. **V** changes the camera's view, P to pause, Esc
for the menu. **F11** or **Alt+Enter** switches between full screen and a window at any time (also
Options > **Display**;
kept in `lba2.cfg`). In a window the game fills the window whatever its shape: resize or maximise it and the menus, the race and
its display are laid out to fit, with no black bars. The window's size, and whether it was maximised, is remembered for the next start
(`WindowWidth`, `WindowHeight`, `WindowMaximized` in `User\LBA2\lba2.cfg`). Full screen is unchanged.

**Out of the car** (the Halloween track): stop and press **Space** (a pad's **X** button) to get out and explore the temple on foot --
Twinsen runs, and Space jumps. The race goes on without you: the monsters keep racing and the clock keeps running. **Space** beside
your car gets you back in it; **Ctrl** (a pad's left shoulder) anywhere puts you straight back in it, as does a fall into the dark,
or five minutes on foot. Somewhere in the temple a secret is waiting for those who go looking -- a jack-o'-lantern off the long
corridor shows the way.

The game's own settings (`RACEGAME_SETTINGS.TXT`, beside `BESTTIMES.TXT` in `User\LBA2\`) remember the pages seen, whether a qualifying
lap has been driven, the last qualifying answer, the last difficulty, the car grid's last car, the mini-map, the camera's view, the updates' mode and the last update check: deleting it, or a
new install into another folder, shows the first-time pages again (an update, or an install over the game, keeps it).

## Building

The LBA Assembler repo must be beside this one (`..\LBAAssembler`): the installer compiles its race track build from those sources
(linked, not copied) and carries its engine.

```
powershell -ExecutionPolicy Bypass -File build.ps1          # engine, pictures if missing, installer -> out\LBRA-Setup.exe (version: now)
powershell -ExecutionPolicy Bypass -File tools\make_art.ps1 # redraw Game\menu.png and Installer\lbra.ico
```

It needs MSYS2's UCRT64 toolchain (`C:\msys64`) for the engine and the .NET 10 SDK.

### The new lines' voices

The story's new lines are voiced with Chatterbox (`D:\Chatterbox`) from each character's retail voice: `NewLines\<Language>\<Character>\`
holds each line's words (`<bank>_<id>.txt`) and its recording (`.wav`), made by `D:\Chatterbox\run_batches.py` (one GPU worker at a time).
A new text's id moves whenever a line is put in before it, and the setup's build numbers the texts otherwise than a test build, so a
recording is found by its line's language, speaker and words, never by its file's name:

```
ScriptRoundTrip newlines --built <a built game> --out <export>    # the game's new lines now (never --out NewLines: it wipes its --out)
python tools\voices_sync.py <export> --add                       # the lines nothing says yet into NewLines, for run_batches.py
powershell -ExecutionPolicy Bypass -File build.ps1 -VoiceLines <export>   # tools\pack_voices.py -> out\voices.zip, into the setup
```

`out\voices.zip` holds each clip (Ogg Vorbis, 22050 Hz mono, as loud as the character's retail voice) under the hash of its words. The
setup, once it has built the game, gives each of the game's own new texts the clip of its words: `VOICES\<EN|FR|DE|SP|IT|PO>_<file>_<id>.ogg`
(LBA Assembler's `Terrain\VoiceClips.cs`), which the engine plays before the text's VOX entry (`MESSAGE.CPP` SpeakClip) -- in the voice
language, or the text language where LBA2 never had voices (Spanish, Italian, Portuguese). `ScriptRoundTrip voices --game <folder>` does
the same for a test build or the editor's story folder.

## Where things are

- `Installer\` - the installer (WPF): `GameInstall.cs` is the install, `MainWindow.xaml` its window, `Updater.cs` the update check and
  `--update`, `UpdateWindows.cs` the "Install it now?" question and the update's progress window, `BuiltGame.cs` the record of the
  race track build that lets an install leave it out.
- `Game\menu.png` - the menu's backdrop, drawn by `tools\make_art.ps1` (no retail art in it).
- The engine side lives in LBA Assembler: `native\lba2-classic-community\SOURCES\RACEGAME.CPP` (the menu, Track select's code, track list and car grid, the difficulty page, the
  car page and its locked car, the congratulations and their fireworks, best times, the qualifying choice, the power-up and controls
  pages, the Updates page and the weekly check, the race file it composes), `RACEUPDATE.CPP` (the updater started, hidden) and
  `RACEMOD.CPP` (the race-track mode: `start_scene=`, `start_in_car=`, `trial=`, `end_to_menu=`, `grid_back=`, `difficulty=`,
  `marshal=`, `twinsen_body=` (the Halloween buggy); the power-ups' names and descriptions). The Halloween buggy's bodies are made by
  the race track build (`Terrain\RaceTrackCharacterCars.HalloweenBuggy.cs`), the fireworks' sound from `sounds\firework.mp3`
  (`Terrain\RaceSounds.cs`: `RACESOUNDS\FIREWORK.WAV`). The levels' numbers are LBA Assembler's (`Terrain\RaceDifficulty.cs`), in the race file the installer writes.

## Credits

- **The ballroom's waltz**: Johann Strauss II, *An der schönen blauen Donau* (The Blue Danube), Op. 314, performed by Das Orchester
  Tsumugi / Takashi Inoue ([IMSLP](https://imslp.org/wiki/Category:Das_Orchester_Tsumugi)), recording from
  [Classicals.de](https://www.classicals.de), licensed [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Changed: decoded from
  the MP3, the silence before its first note left out, a ballroom crowd's quiet murmur (made by the build) laid under it, encoded again
  as Ogg Vorbis. The installer puts Classicals.de's licensing text and a credit note beside it in the game folder
  (`BALLROOM MUSIC - CREDIT.TXT`); the recording and its licence are in LBA Assembler's `music\`. Neither Classicals.de nor the
  performers endorse this game.
- **Encounter HD** (the arcade's cabinet on Island CX): Mickaël "Dbug" Pointier (Defence Force), shipped with his permission.
- **Popcorn** (the terminal in Otringal's control tower, where LBA2 meant it to be): Christophe Lacaze & Frédérick Raynal, LACRAL
  software, 1988 (the 1997 version on LBA2's CD), public domain. The installer puts it in the game folder's `POPCORN\` as it is on the
  CD, its readme `POPCORN.TXT` included; LBA Assembler plays its program natively, no emulator.
