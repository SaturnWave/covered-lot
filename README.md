# Covered Lot

Covered Lot (working title) is a mobile puzzle game for Android and iOS.

This repository holds the game's Unity client. The rules engine it uses lives in
[SaturnWave/puzzle-engine](https://github.com/SaturnWave/puzzle-engine) and is copied
into the Unity project as DLLs.

Status: in development. A release build plays the campaign's 1,083 levels in order. The rest of the
game is in the trial and the development build so far: the Daily Lot with its league and the duels,
which play on the game's server, the lives, Insight, the stats, the shop and the ads. The trial
build is the game as the store's players are to have it. The development build is also the greybox
test it began as (P12): a code screen at the first launch, a tester's home screen that plays the
levels of the tester's form in order, and the owner's, whose LEVELS plate opens their level list of
any pack.

## The engine and the levels

`Assets/Generated/` is written only by `tools/sync-engine.sh`, apart from the `.meta` files
Unity adds (see the Unity project section); never edit its other files by hand. It holds,
from one engine commit:

- `PuzzleCore/PuzzleCore.dll`, `PuzzleCore/PuzzleCore.Jam.dll`, `PuzzleCore/PuzzleMeta.dll` and
  `PuzzleCore/PuzzleClient.dll`, the engine's Release builds (the game's assemblies name the first
  two; Core, the EditMode tests and the shared client package also name PuzzleMeta, for the gold and
  money the offer and its analytics events carry; Core and that package name PuzzleClient, for the
  rules and the counts of the ads between two levels);
- `Resources/Levels/`: the greybox test's two forms (P12), each a pack of its own in a folder
  named by its pack id, `greybox-jam-1-a/` for form A and `greybox-jam-1-b/` for form B, which
  holds the form's `presentation.json` and one canonical level text per level that file lists,
  `<levelId>.txt`, 91 in each form, as the engine's `greybox` command writes them; and
  `six-by-six.txt`, the rules Example, beside the two folders;
- `Resources/Levels/campaign-jam/`: the campaign (P15 item 9), 1,083 levels, which the engine
  commits as one pack file and one presentation file in `packs/jam`. The game loads it a part at a
  time, so `dotnet/CoveredLot.PackParts` writes it in parts of 25 levels, `levels-NN.json` with
  their texts and `grades-NN.json` with their grades, each in the engine's own format, and
  `index.json`, which says what each of the pack's slots holds: a level, a covered level or none.
  Once the engine revises the pack (Q120), each version after the first comes with the engine's map,
  `map-N.json`, which carries a player's progress there from the version before;
- `Resources/Golden/`: the engine's golden records (`packs/jam/golden/*.pc-record.json`), which
  EngineSmokeTest replays (see Play and Unity tests below);
- `SharedClient/`: the shared client package's `Runtime/` and `Tests/Editor/` folders, as the engine
  holds them in `unity/shared-client`. Unity compiles them into `Shared.Client` (namespace
  `SharedClient`: today the game-session and UTC-day counters the fail offer reads) and its tests,
  `Shared.Client.Tests`. The package carries no `csc.rsp`; the engine builds and tests the same files
  under its own rules, and the log rule below keeps warnings in them out of Unity's build too;
- `engine-sync.txt`, which records the engine commit, the SDK, the greybox build and its plan, the
  campaign's pack, each pack's level count and the folders of the golden records and the package,
  and `engine-sync.sha256`, the checksums of every staged file.

To take a newer engine commit, close the Unity editor and run, with your own engine
checkout in place of `<engine-dir>`:

    tools/sync-engine.sh <engine-dir> <commit>

The commit must already be on the engine's `origin/master`. The script builds the engine, so it
also needs the .NET SDK the engine's `global.json` pins. To check the committed files against a
rebuild of the commit `engine-sync.txt` names, run `tools/sync-engine.sh <engine-dir> --check`.
It does not notice a file added beside them; the .NET checks do. A sync deletes each file or
folder it no longer ships, with its `.meta`, and stops when the engine's shared client package holds
a file outside `Runtime/`, `Tests/Editor/`, `package.json` and `README.md`, which it does not stage.
A sync builds the two forms with the engine's own `greybox` command, from the engine's plan
`packs/jam/greybox/greybox-jam.plan.json`, and stops unless each form's pack file and
presentation file are byte for byte the ones the engine commits in `packs/jam/greybox`, so the
game ships exactly the forms the engine pins. It builds `dotnet/CoveredLot.PackParts` against the
engine DLLs it has just staged, so the tool compiles only the few files of Core that say what the
parts are, and needs no Core that already fits the new engine.

## Unity project

The Unity project sits at the repository root, on Unity 6000.3.29f1, the version
`ProjectSettings/ProjectVersion.txt` names. It was made from the editor's bundled Universal
2D template, without the template's sample scene and authoring packages. Open it with the
Unity CLI, `unity open .`, or with the editor itself: `<editor> -projectPath <repo>`.

- `Assets/CoveredLot/Core`, `Client` and `Editor` are the game's three assemblies, each with
  its own `csc.rsp`: warnings are errors and nullable is on, and Core also checks overflow.
  `Assets/Tests` holds the test assemblies (see Unity tests below), each with the same
  `csc.rsp` as the Client's.
- `Assets/CoveredLot/UI/CoveredLot.uss` holds the look: every colour, as custom properties
  (`--cl-*`) that the drawn figures read, and every font, font size and spacing of the
  screens; the lot's geometry (its cells, gaps, noses and depths) and the dock's rail come from
  Core's `LotGeometry` and `BayRailGeometry`, which follow the design's rules, and each plate's
  chamfer and depth from the code that makes it. `ProjectSetup` repeats the page colour for the
  camera.
  `Assets/CoveredLot/Resources/Sounds` holds the sounds, which `tools/sounds/make.py` writes (see
  The sounds below).
  `Assets/CoveredLot/Scenes/Main.unity` is the only scene; it opens on the first launch's code
  screen, or with a save on the save's form (see Play below).
- The engine DLLs are imported with Auto Reference off, so only an assembly whose asmdef
  names them compiles against them. Their two `.meta` files were set once by hand, and
  `tools/sync-engine.sh` never rewrites a `.meta` file. Core's and the Client's asmdefs name
  them, and the Editor's names no DLL at all. So Core and the Client take none of the package
  DLLs, such as NUnit, that Unity otherwise hands every assembly; the Editor, as every editor
  assembly, still gets the Test Framework's assemblies and their NUnit.

A fresh clone has no `Library/`, so the first open imports the whole project, which takes
several minutes. To import in batch mode, run this from the repository root in Git Bash,
with the editor closed:

    unity run . --timeout 3600 -- -logFile "$(pwd -W)/artifacts/local/unity/import.log"

`CoveredLot.EditorTools.ProjectSetup.Apply` applies the project settings the game pins
(the orientation, the product name, the Android development build's settings, and a domain reload
on entering Play mode) and writes the UI theme, the panel settings and the Main scene. The
committed files already hold its result, so run it only after changing `ProjectSetup`:

    unity run . --timeout 1800 -- -executeMethod CoveredLot.EditorTools.ProjectSetup.Apply -logFile "$(pwd -W)/artifacts/local/unity/setup.log"

The committed files are in the form Unity itself writes them, so a second setup run, a plain
open and a `unity test` run change none of them. A test run matters here because, unlike
`unity run`, it lets the editor go on after the import, and an asset that a package upgrades
on load is saved only then.

The project is linked to its Unity Cloud project, CoveredLot (Q171), whose production
environment serves development, the tests and the release (U30). The link is three
settings in `ProjectSettings/ProjectSettings.asset`: `cloudProjectId`, `projectName` and
`organizationId`. It was made with the Unity CLI and no editor open: `unity projects add .`
registers the folder, then `unity projects link cloud . --cloud-org <organization>
--cloud-project CoveredLot` links it. The CLI wrote the folder's name as `projectName`,
which was set back to `CoveredLot`, the name Unity Cloud shows. The repository is public,
so `UnityProjectFilesTests` pins the link to that project and fails on an organisation id
that is not a random UUID.

Without the CLI, start `<editor>` with `-batchmode -quit -projectPath <repo> -logFile <log>`,
plus the `-executeMethod` argument for the setup; from PowerShell, start it through
`Start-Process -Wait`, because the editor is a GUI program.

## Play

In the editor, open `Assets/CoveredLot/Scenes/Main.unity`, give the Game view a portrait size,
such as 1080x2424 (the Pixel 9 Pro Fold's cover screen), and press Play. Every screen is the
user's design, Covered Lot v2: each is a column 360 units wide, laid out from the design's 360 x
800 phone and drawn with UI Toolkit's vector API (plates, pieces, tarps, the slab, the bays) in
the Archivo font (OFL, `Assets/CoveredLot/UI/Fonts`, static cuts of the design's variable font,
each with a dozen signs of currencies added after its glyphs from the family's file for further
Latin letters, whose licence text every build carries as a file of its own,
`StreamingAssets/Licences/Archivo-OFL.txt`); its colours live in `CoveredLot.uss` alone. The panel's
units follow its window (`PanelScale`): every window holds that 360 x 800 phone whole, and has at
least the room of the one its shape was drawn in, so a narrower tablet or foldable shows the same
page smaller, never cut off. A longer or wider display adds room around it: the lot takes the largest
cells that fit the column's width and the room the rest of the play screen leaves (`LotGeometry`),
on a phone the full width.

A release build plays the campaign (`StoreStart`, P15 item 9). It opens on the home screen at once,
at Level 1 for a new player and at the level number a player of the closed test had reached (Q235),
with no code to type and nothing asked, as it sends nothing. Its player goes through the levels in
order as a tester does below, but only a win opens the next one (Q126), and after the last the home
screen reads "You have played every level. An update may bring more."
It has the levels, with the cards that explain their tags ("The cards for new tags", below); the
lives, Insight, the stats, the shop, the Daily Lot, its league, the duels and the ads open in it
together, once the store, the ad network and the consent are in the game. A trial build ("The trial
build", below) has them all now.

A development build is the greybox test's (P12), whose two forms the game ships too. At its first
launch, with no save, it opens on the code screen: COVERED LOT, a ticket ("Type the tester code from
your invitation.") whose six cells show the code as it is typed, and START. A tester's code is six
characters of `23456789ABCDEFGHJKMNPQRSTUVWXYZ`, the last a check character that catches any one
wrong character and any swap of two neighbours; it reads in any case, without the spaces, dashes and
invisible characters typed or pasted with it, and the place of its first character in that alphabet
picks the tester's form, A when even and B when odd. The owner's code, of which the repository holds
only the SHA-256 (`OwnerCode`), opens form A. Anything else shows "That is not a tester code. Check
it and try again." on the ticket and asks again, until the code is edited. The field takes more than
six characters, as the owner's code is longer: past six the cells show the last six, so a key
pressed twice shows. A code keeps the install's save and opens its form.

A tester plays the form's levels in order and has no level list. The home screen shows the
tester's code and form, COVERED beside the red LOT plate, which nudges forward every few
seconds, a lot that plays the form's Level 1 along its par order again and again, LEVELS with the
next level's line ("LEVEL 12 OF 91"), four level cells, the three before the next level and the
next, the cream one, and PLAY, which pulses and opens the next level, as the cream cell does, with
the next level's line under its word ("LEVEL 12", Q180). A won level's cell shows the stars of its
best win, which the save keeps (P12 item 5), and a press on it, or on a level given up, plays that
level again (Q212); a level not yet reached shows a lock in their place (Q181). The strip slides
under a finger (Q181): sideways a cell at a time on a phone, up and down a row at a time on the
larger windows below; it follows the finger past an 8-unit slop, gives like a band past either end,
settles on a whole step, further on after a flick, and holds still under a touch while it settles.
It opens on the next level each time the home shows. A press reaches only a cell that plays its
level, and only while the strip is still, so a slide that starts on a cell plays nothing
(`LevelStripView`). On a square window, such as a foldable's inner screen, and on a wide one, such
as a tablet turned sideways, the home is design C's in its early form (Q180, docs/design-q173/C in
the planning folder): a menu column, 250 units wide on a square window and 385 on a wide one, stands
beside the attract lot, whose bays lie under it. It holds the title, the CAMPAIGN ticket, which
reads the next level under NEXT LEVEL and the stars of every level won under STARS, PLAY under the
ticket, and at its foot LEVELS over a strip of 12 cells, three rows, on a square window and 16, four
rows, on a wide one, which opens with the next level's row the second (`LevelStrip`); on a wide
window the bar tops the menu. Winning the level makes the one after it the next, which the save
keeps at once and the win card's NEXT LEVEL opens; PLAY AGAIN, RETRY and Restart start the level
again, and Home, on the top bar and the fail card, goes back to the home screen, through the leave
card while the level is not won (below). A level won before keeps its stars unless a new win beats
them, and such a win pays only 5 test gold for each star it adds (`TestGold.ForWin`, Q125). After
the last level the home screen reads "You have played every level. Thank you for testing!" in PLAY's
place, and in the ticket's beside the attract lot.

The owner starts on the same home screen (Q179), where PLAY opens the first level they have not won,
a passed level's cell opens that level (Q181), and LEVELS, at the left of its bar, opens their level
list; leaving a level goes back where it was opened from: the home for a level the home opened, the
list for one the list opened. The owner plays
freely: the level list, which the design does not draw, is built from its parts: the way back to the
home, COVERED LOT, Rules, the pack plate, which names the pack played now ("FORM: A", "FORM: B" or
"CAMPAIGN") and switches to the next one, then a grid of level cells, the Example's (a covered 6x6
lot) two wide, then each level's, Levels 1 to 91 of a form in the order its `presentation.json`
lists them, or 1 to 1083 of the campaign (P15 item 9). The save keeps the next pack only once it has
loaded.

Rules ("HOW TO PLAY": a drawing of a lot and nine numbered cards, the second of which tells a player
to drag a piece out, or to tap it once the settings say so) opens from the list, the home screen and
a level's top bar, and Back returns to the list, the home screen or the level as it was.
A level shows its top bar (Home, which is Levels for a level the owner opened from the list, the
level's plate, Rules and Restart), three stars that fall as the most bays used passes the par ("MOST
BAYS USED 2", "PAR 3"), the lot on its slab, with its pillars, and the dock of bays under it, the
par's flag on its rail, with the bays free above it. A covered level (the Example is one, Level 1 is
not) also shows the ledger ("STILL COVERED" and a pill per colour with its count), the tags under
the lot (a badge and its clues, "not R"), and Mark, with the owner's Insight. A piece leaves when it
is dragged toward its nose past the slide's arming (U18's default): the lane lights and the bay it
will take glows, and let go it flies to that bay; three of a colour jump out together and free their
bays. A tap teaches the slide in a toast, and a piece in the way is ringed and the moving piece
bumps. The Tap setting (`LotScene.SlideBy`) sends a piece out on a tap instead, and the motion
clocks take a speed and reduce motion (U18), as the settings say (below). Toasts say what a move did
("Cover lifted: blue.", "Three blue cleared."). A level ends with the win card, which slides up
after the win's sequence (CLEARED!, its stars, the most bays used against the par, NEXT LEVEL unless
it is the last one, and PLAY AGAIN), or, once every bay is full, a flash, the screen dimmed above
the bays and the fail card (its sentence, the rule, RETRY and LEVELS), with the full bays still in
view; LEVELS reads HOME on a level the home screen opened. If a form's level texts do not load, a
problem screen shows instead of its list or home screen.

On a covered level the player has aids for the covers (P12 item 4). Each covered piece wears a
stitched tarp with a luggage tag for its clue number. A press held for half a second on a tarp (a
press that moves first counts for nothing), or a tap on one while Mark is on, slides up the mark
sheet: "Mark the colours it could be.", the piece's cells ("C3" to "C4"), a button for each
colour of the level, which marks it on the tarp or takes the mark off, and DONE. A tarp shows its
marks on a strip of masking tape. When a piece leaves, its tarp is yanked off and the colour
appears; where it stood, a dashed outline stays, with the colour's mark, its tag, and a tick when
its marks held that colour. Marks are free, and a retry clears them. A tap on a pill of the ledger
raises it and outlines with white corners the tarps that could still be its colour, dimming the
others, until a second tap: while some unseen piece has that colour, every tarp with no marks or
marked with that colour. This rule by marks is the user's choice, over the tarp's own tags and no narrowing: it
shows nothing the player has not worked out. The owner alone also has Insight, with the charges they
hold ("Insight", below): INSIGHT ("Pick a cover to lift.", and CANCEL) and then a tap on a tarp show
that piece's colour through it, once per level; the piece stays shown whenever the level is played
again (a form switch starts the other form's levels afresh), and INSIGHT stays in view, greyed,
while it can lift no cover, so the lot never moves. Testers have no Insight.

The save (`TestSave`, which the Client's `FileTestSaves` keeps) is `greybox-save.txt` in Unity's
`Application.persistentDataPath`: thirteen lines, the format (`covered-lot-greybox-save 5`), the
player (`tester K7Q2MU`, or `owner A`, `owner B` or `owner campaign`), the pack whose levels it
counts (`pack greybox-jam-1-b`), the next level (`next 12`), the player's gold (`gold 230`), the
first game's state (`first-game completed`), the free spares had (`free-spares 1`), the stars of the
levels won (`stars 32013`: a digit for each level up to the highest won, 0 for one not won; `stars
0` when none is), and the player's settings (P12 item 11, Q169): how a piece is sent out (`slide-by
drag` or `slide-by tap`), the motion speed in percent of the design's (`motion-speed 100`, 25 to 150
in steps of 5), reduce motion (`motion phone`, as the phone is set, until the player chooses `motion
full` or `motion reduced`), the effects (`sound on` or `sound off`) and the music (`music on` or
`music off`, P15 item 3), in UTF-8 without a byte-order mark, written beside the file and put in its
place once it has reached the disk. A save of an earlier format still reads: format 4's, the first
eleven lines, as the closed test's first release wrote it, with both on and its `motion full`, which
it wrote for everybody, as no choice, format 3's with the default settings (Drag, 100 and no choice
of motion) too, format 2's with no stars either, and format 1's with no gold either, its first game
over once a level was won. At each later launch the game opens the save's pack at once: its home
screen, at a tester's next level or the first level the owner has not won (Q179). A save of a pack
the game no longer ships starts its player again from Level 1 of the shipped one, kept at once. A
file that does not read as a save is logged as a warning and one that cannot be read as an error,
and the game starts on the code screen; a save that cannot be written is logged as an error, and the
game goes on without it.

A release build keeps the campaign's save (`CampaignSave`, P15 item 9) in the same folder and the
same way, in `covered-lot-save.json`: the pack's id and the version of it the player played on, the
next level and the stars of those won, by their slots in the pack, the wins an update has left
without a slot, the gold, the onboarding's state and the settings. `CampaignSaves` gives the
navigator the levels by the numbers the player sees. As the game starts, it carries a save of an
earlier version of the pack through the engine's maps (Q120) and keeps it so. A save the game cannot
play on from is never written over: it is renamed, `.unread-1` to `.unread-5` after its name
(`FileCampaignSave`), a warning says why, and the player starts as on a phone without one: at Level
1, or, where the phone has the closed test's `greybox-save.txt`, at the level number reached there,
with its gold, its onboarding and its settings (Q235). The levels before it are open and have no
stars yet, as the test's were others. The save is kept as the campaign's at once, so the test's is
taken over once.

A development build, and Play mode in the editor, replays the engine's golden records once at start
(EngineSmokeTest) and logs one line, `EngineSmokeTest: 3 of 3 golden records replay as the engine pins them`, or an error
naming each record that did not and the first difference found; on a phone, adb's logcat shows it
under the Unity tag. A release build does not run it.

A development build also makes, after it, the development run its launch names, if any (P12's
gate): `par-paths` replays every listed level of both forms (182, not the Example) along the par
path the engine's peak-par search finds, tap by tap through the game's session, and logs
`ParPathReplay: replaying every listed level of both forms along its par path`, then
`ParPathReplay: 182 of 182 levels won at their par along their par paths`, or an error naming
each form whose levels did not load and each level that failed, with how. `fail-timings` (P13's
timing run) replays the 232 staged fail positions and times each one's fail screen and cause, in a
cold pass and a warm one, then writes `fail-timing.csv` beside the save and logs
`FailTimingRun: timing the staged fail positions.` and its summary, `fail timing: 232 positions
timed, ...`, an error when a position did not fail or fewer than 200 were timed. On Android the
launch intent's extra `covered-lot-run` names the run; elsewhere the command line's
`-covered-lot-run par-paths`. A run goes at start on the main thread, so the first screen waits for
it.

A development build, and Play mode in the editor, adds a grey development line at the foot of
each screen: the culture, the screen in pixels and the safe area, and in a level, before them,
the slot (or `example`) and the par and, after them, the cell size in panel units once the lot
is laid out. It also adds, on the list, a culture plate that steps through tr-TR, sv-SE and the
device's own culture, with which an owner's switches wrap onto a second line on a phone, and, on
the problem screen, a line for each problem. A release build shows none of these.

Above the development line, while a level is in play, a development build shows the debug overlay
(P12 item 10), plain lines built as the development line is: the level's grade (`plan`, or `think`
with its rung, then the move par, the dead ends in percent, the spare need and the least free
capacity; `no grade` for the Example), its PeakPar and its slack, the bays it has beyond its
PeakPar; and once a fail shows its choices, the reading of that fail, which a worker thread works
out again by the steps and budgets of the game's own analysis: the near miss and the rewind reach,
then the fail cause, in the analytics schema's words, each with the solves it ran and the nodes they
visited. Each frame the game takes the reading in once it is done, and the reading goes with its
fail. It shows while the fail has its choices, so also while an ad plays and under the leave card
and the rules, and it can come in before the fail card drops in: the overlay is a debug tool, not a
screen. As a development build reads every fail a second time, measure play's frame times on a
release build (the `fail-timings` run goes before the first screen, so no reading slows it).

A development build also has the design's captures run (`captures`): it drives the screens through
the states the design's prototype shows (the first launch, the home screen, the owner's home and the
level list its LEVELS opens, four levels, the rules, and on the Example a tap's hint, a bump, a
slide armed, a flight, a landing, a tarp yanked, a clear, a fail, the mark sheet, the ledger's
highlight, Insight, Mark and a win) and saves each, rendered at the Fold's cover screen's 1080 x
2424 pixels, as a PNG in the app's data folder, under `captures`, playing from saves of its own, so
the install's save is never touched, nor its play data: GameRoot opens the play data only once the
captures run has gone its own way, so a captures run counts no game session and begins no log. Its
screens show no debug overlay, which a player never sees, so the captures show the design's screens
with the development line alone at the foot. In the editor, `CaptureLauncher` makes it from the
command line; leave out `-nographics`, so the panel renders:

    Unity.exe -batchmode -projectPath . -covered-lot-run captures -logFile captures.log

`ticket-captures` makes the paper tickets' captures the same way (Q199): in each of the windows the
picked design was drawn in, the home with its ticket to the Daily Lot alone, the day's page in
each of its states, with the streak off and with a year of days too, the picture SHARE sends and a
first try with the slip that asks before it is left, for the design's own player (`DailySamples`),
as PNGs under `ticket-captures`, to be laid beside the design's pictures. This run and the ones below
also show two narrower windows the design has no picture of: an older foldable's inner screen held
upright (`narrow-inner`) and a 4:3 tablet held sideways (`tablet-4-3`).
`league-captures` makes the league's in the same windows (`LeagueSamples`), under `league-captures`: the
week's and the month's table, scrolled to their end too, how the league works, a closed week, the page
before the first Daily Lot of a week and without a connection, the choice of a sign and the settings.
`duel-captures` makes the duels' (`DuelSamples`), under `duel-captures`: the home with its two tickets,
every page of the duels in each of its states, and a duel's try with its slip.
`shop-captures` makes the shop's (`ShopSamples`), under `shop-captures`: the home with its gold plate,
the shop, a skin's page and the page of a ground that days at the Daily Lot give in each of their
states, a page longer than its window scrolled to its end too, what the development build's store
asks, and what that build shows in place of an ad.
`meta-captures` makes the lives' (`LivesSamples`) and Insight's (`InsightSamples`), under
`meta-captures`: the home with the count beside its gold, and the card over it with no life held,
with no ad left and with a life back; and a covered level with the card that teaches Insight, with
what INSIGHT answers while it can lift no cover, and with the ticket on its win's card. It makes the
stats' too (`StatsSamples`): the design's player's, a new one's and one's who has solved no day yet,
with the settings that lead to them; the settings' foot, the slips about the online data over it and
the credits (`AccountSamples`); the card of each ground that days at the Daily Lot give
(`PrizeSamples`); the card of each fail that something can still save (`FailSamples`); and the card
for each kind of tag (`NewTagSamples`).
`store-captures` takes the pictures for the game's page in the store, under `store-captures`, as a
player of the store's version sees the game (`StoreSamples`): a covered level in the middle of play,
the day's lot solved, a duel won, the league, a level on another ground, a win, the home and a
rival's try being watched. Each is there for phones (`phone`, 1080 x 1920), for tablets (`tablet`,
2560 x 1440) and for the open screen of a folding phone (`fold`, 2076 x 2076), the shapes Google
Play takes.

That store, `TestStore`, takes no money. In a development and a trial build the shop sells through
it: it has the design's prices, and where a phone's store would open its own window it shows a slip
with BUY and BACK. A release build never has it, so that no player of the store's version gets for
nothing what costs money.

A price is shown as the store writes it for the player (`StorePrice.FromTheStore`), but for two
things. One with a sign that the game's fonts lack, such as the baht's or the hryvnia's, has its
currency's code instead: "THB 69.00". And one of a thousand units or more leaves out decimals that
are zeros: "IDR 29,000". `PriceSigns` holds the signs the fonts have, and `FontAssetTests` asks each
font for every one of them. Where a price, or what gold is worth in money, is longer than its place,
it is drawn smaller there; the shop's samples `LongPrices` and `SkinAtLongPrices` show the longest.

The shop's desk (`ShopDesk`) hands out what a player paid for once, notes that, and only then tells
the store (`IAppStore`), so a payment that comes late, or that the phone stopped at, is never lost;
the play data hears of it last of all; the desk asks the store for the player's purchases whenever
they come to the game; and it takes a product back that the store has not had for three days, as
refunded. `ShopDeskWalkTests` plays that against a store in memory that behaves as Google Play does.

The phone's own store is Google Play (`GooglePlayStore`; Q236). A piece of Java speaks with it
through Google's billing library (`GooglePlayBilling.androidlib`, in `Assets/Plugins/Android`), and
so with nobody but Google; the game calls it through `PhoneGooglePlay`. It passes on what Google
says, as lines of JSON (`GooglePlayAnswerJson`), but for a purchase that Google has not signed with
the app's licence key. `tools/check-android-libraries.sh` plays it without a phone. Only a release
build that is asked to hold it has it (below), and the shop itself opens in the store's version once
the ads, the consent and the online pages are ready with it (P15 items 5 to 7).

### On an Android phone

`tools/build-android.sh` builds the development APK through the Unity CLI, with the editor
closed, from the committed state (the CLI refuses uncommitted changes). The editor needs its
Android Build Support module, with the SDK, NDK and OpenJDK:

    tools/build-android.sh

It writes `Builds/Android/CoveredLot-dev.apk` with the CLI's provenance manifest next to it, and the
editor's log to `artifacts/local/build/android.log`. It fails when the build fails, when the APK is
missing, when the log shows a compiler error or warning in our code, when Android would not back up
the player's progress and that alone, or not launch the game's own activity with its orientation
rule (both below), or when the build changed what git sees. The first IL2CPP build compiles
the C# for ARM64 and fills Unity's Gradle cache, which took about half an hour; a second
worktree's first build took an hour (Q177), so the script gives the editor an hour and a half;
later builds take minutes. Unity's Gradle and Bee caches follow `GRADLE_USER_HOME` and
`BEE_CACHE_DIRECTORY`, so set those first to keep the caches off a small system drive. The APK
runs on ARM64 phones with Android 7.1 (API 25) or later, upright on phones and free to turn on
large screens (below), and targets API 36, Google Play's requirement since 2026-08-31, which
`ProjectSetup` pins. Its application id is `com.saturnwave.deduce.dev`: the game's package name,
`com.saturnwave.deduce`, with `.dev`, so a development build installs beside the build Google
Play delivers; the release build (below) takes the package name itself.

Android backs the player's progress up (Q114), at night to their own Google account and straight to a
new phone as they set it up, and brings it back when the game is installed again.
`Assets/Plugins/Android/BackupOfProgress.androidlib`, an Android library of a manifest and two
resources, turns the backup on and names the files it takes: the save with the levels, the stars,
the gold and the settings, the lives, Insight, the tags whose card the player has read, the shop's
book, the Daily Lot's days and the language. Rules that include a file take none that they do not
include, so the rest stays on the phone: what belongs to the player's account online, whose session
lies in the shared preferences, so that a new phone has an account of its own; the notes for the ads;
and the closed test's save and play data. The list stands three times, for the cloud backup and for
the transfer to a new phone from Android 12, and for both on Android 11 and lower.

The release build has nothing backed up yet (Q131), as its privacy policy says. `BackupInBuild` gives
it `Assets/Plugins/Android/BackupOff.androidlib` in the other's place, until the policy says what the
backup holds. That one sets `android:allowBackup="false"`, which stops the cloud backup, and on
Android 11 and lower also adb backup and the transfer to a new device. From Android 12 a transfer
ignores `allowBackup`, so the library names data extraction rules that exclude every domain from it
and from the cloud backup too; adb backup there takes a debuggable app's data alone, which the
release build is not. Neither library has a section for the transfer to an iPhone (Android 16 QPR2),
which takes an app's files only when such a section names the app on the iPhone.

Unity takes each folder as an Android library by its name, and the build merges its manifest into the
game's; the folder's `.meta` holds its GUID alone, so no import setting of its own leaves Android
out. `AndroidProgressBackupTests` and `AndroidBackupTests` check the libraries' files, and the first
also that every file the game keeps is on the list or named as one that stays, so a new book has to
be put on one side. `tools/check-backup.sh` reads what a phone gets, with the SDK's aapt2: the merged
manifest, which must also name no backup agent, whose code would choose what it backs up whatever
the rules say, and the rules, element by element. `tools/build-android.sh` asks it for the progress
alone, of the development and the trial APK, and `tools/build-release.sh` for nothing at all, of the
universal APK that bundletool builds from the bundle.

The game turns only on large screens (Q176). `ProjectSetup` sets Auto Rotation with all four
orientations allowed and the user's rotation lock followed, which Unity writes into the manifest as
`fullUser`, and switches the custom main manifest on: `Assets/Plugins/Android/AndroidManifest.xml`,
Unity's own template with its GameActivity block alone, names the game's own activity,
`com.saturnwave.deduce.CoveredLotActivity`. That is `Assets/Plugins/Android/CoveredLotActivity.java`,
a Java source plug-in that extends Unity's `UnityPlayerGameActivity`. It keeps the game upright on a
display whose short side is under 600 dp, which is every phone and a foldable's cover screen, and
lets it turn on a larger one. It chooses before the first frame and again when a fold, an unfold or
a move to another display changes the display, and it answers every orientation request of Unity's
player with its choice. The Game category keeps Android 16 honouring that choice on large screens.
`SettingsGuardTests` pins the settings, the template's activity against the Java source, and the
source's import for Android; the .NET tests pin the custom manifest's switch, which has no public
API. `tools/check-orientation.sh` reads what a phone gets, with the SDK's aapt2: the one activity a
launcher can start, its `fullUser` orientation, the configuration changes it handles itself, so a
fold does not restart the game, and the Game category; then, with unzip, that the APK's code holds
the activity's class, which Unity builds in only while the Java plug-in is enabled for Android. The
two build scripts run it beside the backup check. Compare the template with Unity's at every editor upgrade.

SHARE, on the page of a Daily Lot that the first try solved, sends a picture (Q199) of what that try
came to, also once a later one has earned more stars (Q227). `CardPrinter` draws the card
(`SharedDayCard`) in a panel that is on no screen and packs it as a PNG of 1080 x 1350 pixels, and
`PhoneSharing` hands it to `Assets/Plugins/Android/SharedPicture.java`, a Java source plug-in like
the activity. That class keeps the picture in the app's cache, each in the place of the one before,
and opens Android's sheet with an address of its own provider, which lends that one folder, to the
app the player picks alone. `Assets/Plugins/Android/SharedPicture.androidlib`, an Android library
like the backup's, declares the provider and its folder. Android makes the provider when the app
starts, so one that the manifest names wrongly would stop the game there: `AndroidSharingTests` hold
the names in the library, the Java source and the client together, `SettingsGuardTests` pins the
source's import for Android, and `tools/check-sharing.sh`, which the two build scripts run beside
the two checks above, reads what a phone gets. The three checks share `tools/apk-xml.sh`. The editor
has no such sheet: the picture is kept as a file there, which the console names.

The app icon is Q177's L3 Lot, a corner of the lot seen from above: the concrete slab with its
grid, three pieces packed as in a level, one of them under a tarp, and the red piece, the title's
LOT plate, sliding out through the lot's edge; the themed icon draws the same four pieces in one
colour, their symbols cut out. `ProjectSetup` gives Unity's Android icon settings the files in
`Assets/CoveredLot/Icons/Android`, a PNG for each layer at each size: the adaptive icon's background
and foreground from 432 pixels down to 81, and the round and legacy icons, which Android 7.1 shows,
from 192 down to 36. It imports each as it is, uncompressed, without mipmaps and at its own size.
Unity's settings take no monochrome layer, which Android 13 and later tint for themed icons, so
`Assets/Plugins/Android/ThemedIcon.androidlib`, an Android library like the backup's, gives Android
13 icons of its own, `app_icon` and `app_icon_round` in `mipmap-anydpi-v33`: Unity's two layers by
the names Unity's template gives them, then the library's monochrome layer at each density.
`AppIconTests` pin the settings, each file's import and size, and the layers' names against Unity's
template; the .NET `ThemedIconTests` pin the library's files. The PNGs were exported from the L3
drawing, which stays with the design documents outside the repository.

Install it with the Android SDK's adb, USB debugging on in the phone's developer options, start it,
and read EngineSmokeTest's lines: `EngineSmokeTest: replaying the engine's golden records`, then
the result; a replay that throws leaves the first line alone, with Unity's log of the exception
after it:

    adb install -r Builds/Android/CoveredLot-dev.apk
    adb logcat -d -s Unity | grep EngineSmokeTest

To replay every level's par path on the phone, start the game with the run named; `-S` stops the
game first, as one already running only comes to the front and makes no new start. Android keeps
the extra on the task, so starting it again from Recents after it stopped makes the run again;
start it from the home screen to play without it:

    adb shell am start -S -W -n com.saturnwave.deduce.dev/com.saturnwave.deduce.CoveredLotActivity -e covered-lot-run par-paths
    adb logcat -d -s Unity | grep ParPathReplay

P13's timing run goes the same way, and its rows come off the phone with adb:

    adb shell am start -S -W -n com.saturnwave.deduce.dev/com.saturnwave.deduce.CoveredLotActivity -e covered-lot-run fail-timings
    adb logcat -d -s Unity | grep -i timing
    adb pull /storage/emulated/0/Android/data/com.saturnwave.deduce.dev/files/fail-timing.csv

### The trial build

`tools/build-android.sh --trial` builds the trial (U32), `Builds/Android/CoveredLot-trial.apk`: the
whole game as the store's players are to have it, for a few people who try it before the store has
all of it. It opens on the campaign's home at Level 1, with no code to type and nothing asked, as a
release build does (`StoreStart`), and it has what that one still leaves out: the lives, Insight,
the stats, the shop, the Daily Lot, its league and the duels, which play on the game's servers, and
the ads. The shop sells through the test store, which takes no money, and an ad only says that one
would play.

It is built without the development player and shows nothing of the owner's. Its package is
`com.saturnwave.deduce.trial` and its name under the icon "Test: Covered Lot", so it stands beside
the store's version and the owner's, with a save of its own; by its package the game knows what to
open (`BuildKinds`), and one it does not know it takes for a release. Its version is the number of
commits it was built from, `trial-1650` at the foot of SETTINGS, so a later trial installs over an
earlier one. It is signed with the debug key of the machine that built it, so one from another
machine does not install over it. The script checks it as it does the development build's APK.

### The release build

`tools/build-release.sh` builds the Android App Bundle for Google Play's internal testing track (P12
item 9): package `com.saturnwave.deduce`, IL2CPP, ARM64 alone, API 25 to 36, with no development
player. Unity builds it signed with the debug key, through `ReleaseBuild` in the Editor assembly,
which puts the release's package and version in place for its own run and the development build's
back afterwards, so `ProjectSettings.asset` never keeps them. The script then checks the bundle with
the bundletool Unity ships (the package, the version's name and code, no debuggable flag, the backup
turned off), checks that its native libraries are for arm64-v8a alone with each load segment aligned
to 16 KB, takes the debug key's signature off (`tools/StripSignature.java`) and signs the bundle
with the upload key through `jarsigner`, which asks for the passwords itself, in the terminal: they
pass through neither the script, Unity, a file nor a log. The upload keystore lives outside every
repository and synced folder; the script never makes one, and refuses one inside a git repository,
or where git cannot tell, or inside a folder that the cloud drive's client syncs, as Windows names
those in the environment (another sync client goes unseen). `--check` builds and checks a bundle
that keeps the debug key's signature, which Play refuses, to try the pipeline without the key:

    tools/build-release.sh 0.2.0 2 --check [--blanks <file>] [<parts>]
    tools/build-release.sh 0.2.0 2 --keystore <path> --alias <alias> --blanks <file> [<parts>]

`<parts>` is any of `--billing`, `--ads` and `--play-games`: the parts of Google's that the bundle
is to hold (below).

The play data's screens hold blanks for the user's details (below): the privacy email (B3), the
notice's address (B6), the deletion time (B9) and the developer's country. Their values live in a
blanks file kept beside the upload keystore, outside every repository and synced folder, never in
this one: copy `tools/release-blanks.template.txt` there, fill in the copy, and give its path with
`--blanks` (a relative path is read from the folder the script is started in); the script refuses a
blanks file where it refuses the keystore. `tools/fill-blanks.sh` reads it first, so that a file
that breaks its rules stops the script before anything else: one `key=value` per line, each value in
printable ASCII with no quotes around it, the address starting with `https://`, the email with one
`@` and a dot after it. Just before Unity starts, it writes the values into
`Assets/CoveredLot/Core/PlayDataCopy.Filled.cs`, which git ignores, each character as a `\u` escape,
and the script deletes that file and its `.meta` when it ends, whatever the result, unless it is
killed outright (a forced kill, a crash, a power cut): then the next release build deletes them. No
message or log holds a value. A bundle for Play needs these four filled, and the editor refuses one
with a blank unfilled, naming each; `--check` builds with no blanks file or with blanks unfilled,
and the editor's warning names them. `tools/check-repo.sh` fails, `tools/check.sh` and
`tools/build-android.sh` refuse to start while that C# file or its `.meta` is left behind, and the
push scan refuses a commit that holds either. The script shows the release build's own lines from
the editor's log, which hold no token.

With `--billing` the bundle holds Google Play's billing (P15 item 6), which `GooglePartsInBuild`
keeps out of every other build. Then a bundle for Play needs one more line of the blanks file
filled: Google Play's licence key of the app (`google_play_key`), which the Play Console shows and
the build gets as `GooglePlayKey`. Such a bundle asks for the permission to sell and, as Google's
library does, for the network; `tools/check-permissions.sh` refuses both in any other. The Play
Console lets the products be made only once a track has had a bundle with the billing.

With `--ads` it holds Google's ads (P15 item 5), kept out of every other bundle in the same way. A
bundle for Play then needs three more lines of the blanks file: the app's id at AdMob (`admob_app`)
and those of its two ad units (`admob_between_levels` and `admob_rewarded`), which the build gets as
`GoogleAdIds`. A check without them has Google's own ids for trying ads out, whose ads earn nothing.
Such a bundle asks for the phone's advertising id and for what else Google's ad library brings
along.

Every build carries what the licences of others' software in it ask for, as files in
`StreamingAssets/Licences`: the font's, the icons', and `Third-party-notices.txt` (P15 item 10) for
the Android libraries, those under the Apache License 2.0, one under the MIT License and Google's
own, and for what Unity's packages bring along. `tools/gather-notices.sh` writes that file from
`tools/notices/` and the packages in Unity's cache. `ThirdPartyNoticesTests` fails when a package's
version changes without it, and the release script refuses a bundle with an Android library that the
notices do not name (`tools/check-notices.sh`, which reads the list Gradle keeps in the bundle).
Google's libraries, which only a build with `--billing`, `--ads` or `--play-games` holds, bring
software of others along; Gradle gathers what they say of it, at the versions that build has, into
`Licences/Google-libraries.txt` beside those (`GoogleNotices.androidlib`). It is not kept here, and
the script refuses a bundle that lacks it.

No build reports to Unity by itself. The engine has a part that sends notes on the phone and on each
start of the game without a question, and Unity leaves it out of a build as long as nothing in the
project uses it; `tools/check-engine-reports.sh` refuses an APK or a bundle that holds it.

With `--play-games` the bundle holds Google Play Games (P15 item 7), by which a player's phones can
share one account. A bundle for Play then needs two more lines of the blanks file: the game's id
there (`play_games_app`) and the client id of the game's sign-in service (`play_games_server`),
which the build gets as `PlayGamesIds`. A check without them offers no link, as Google has no ids
for trying it out. The bundle asks Android for nothing more, as Google's library speaks with
Google's own app on the phone. Left to itself, that library would start with the game, sign the
player in and greet them; `tools/check-play-games.sh` refuses a bundle in which it still does.

The version name is the build the play data is sent under. `tools/play-versions.txt` lists the
bundles Play has had: the script refuses a bundle for Play whose version code is not higher than all
of theirs, or whose name one of them has, before the build (P15 item 9). In the closed test the
names are `0.x`; the release is `1.0.0`. The bundle comes from a commit: Unity's CLI refuses
uncommitted changes. The editor's log and the CLI's output stay in the ignored
`artifacts/local/build/`, as they hold the CLI's access token, and the script never prints them.

### Play data beside the save

The game keeps its play data (P12 item 8) in files beside the save, in
`Application.persistentDataPath`, through the Client's `PlayDataKeeper`, which GameRoot opens at the
launch, once a captures run has gone its own way:

- `greybox-counters.txt`: the game-session counts, kept whatever the player chose; a game session
  runs from the app coming to the front until it has been 30 minutes in the background;
- `greybox-consent.txt`: the player's answer on the consent screen or in Test data (below):
  sending or not, under the notice's version, or withdrawn;
- `greybox-outbox.json` and `greybox-attempts.txt`: the outbox of the log's events and records,
  a batch for each game session, and the attempts started at each level, only while the player
  sends;
- `greybox-erase.txt`: there while an erase is owed, from a withdrawal until the sink reports that
  everything it was sent is deleted; each launch asks for an erase still owed;
- `play-data/`: the sink tied to no destination, which keeps each batch's envelope as
  `<key>.json`, the key being `<tester>-<session>-<opening second>`, until the Cloud Save sink takes
  its place. Nothing leaves the phone yet; adb can pull the folder off a development build.

The log begins once the player has chosen to send and the save names who plays: the tester's code,
or `owner` for the owner. Going to the background sends the pending batches, oldest first, one
write at a time and at most 20 writes a UTC day; a batch not written waits in the outbox for the
next time. A withdrawal is final on the install: it deletes the play data on the phone and asks the
sink to delete everything it was sent.

The play data of a player who shares how they play (P15 item 7, Q112) goes another way
(`PlayDataRoute`): to Unity's statistics over the web, without a sign-in, under an id made at random
for that choice. That is a trial build's way, though no page asks the question yet; a release build
sends nothing. The events alone go, no attempt's record, in the form `UnityEvents` gives them.
`tools/statistics-events.txt` lists the game's own events with their parameters, since Unity takes
an event only once its dashboard knows it. They go right after the choice, at a launch, as the game
comes back to the front, as an attempt starts and as the app goes to the background, in at most 100
writes a UTC day. `covered-lot-statistics.json`, beside the save, holds the id and how many events of
each game session have arrived, so that each goes once. When the player stops sharing, the play data
on the phone is deleted, and Unity is asked to delete what it holds under that id, again and again
until it has taken that in. A later yes gets a new id, and nothing goes under it before that.

Three things are logged that the greybox test did not have (P15 item 7). A purchase logs
`iap_purchase`, with the product's name at the store and its price in US dollars, from which a store
makes the one of each country, and Remove Ads logs `remove_ads_purchased` as well; a restored
purchase logs nothing. An exception that nothing caught logs `game_error` (Q113), with its type, the
build and a hash of its stack trace. GameRoot hears of it from Unity's log, and the keeper logs it
on the next frame. What an exception says is neither kept nor sent, as that may hold anything. Each
one is logged once a game session, and five at most. And an attempt's `level_start` says which
version of its pack the level is from (Q155), as an update may put another board under the same id;
at Unity every event of the attempt says it.

The navigator's sessions read the keeper's play clock
(`FrontPlayClock`), which runs only while the game is in front and focused with the board in view.
A level in play left untouched for more than 20 seconds of that time logs one `stall` for each idle
spell. Every touch of the play screen that is no move reaches the session in play
(`GameSession.Touched`), and the Rules view over a level in play holds the clock while it is open
(`FrontPlayClock.BoardCovered`), as `StallHooks` connects them; the mark sheet, a tool of play,
holds nothing. Each fail is logged
at the fail with `fail_detail` (Q23), what the engine's fail analysis finds: the near miss, the
rewind reach, the cause and the share of vehicles out. A fail the spare or a rewind lets go on keeps
its own, and a later fail of the attempt has another. On a slow phone the analysis can take a few
hundred milliseconds, so it runs on a worker thread while the fail's card shows: the detail is
logged on the first frame after it is done, at the card's moment, and any later happening of the
log waits for it first, while the attempt's end at that fail is kept behind it. A fail whose card
never showed its facts is analysed at its end, its detail before its `level_end`. An analysis that
throws leaves its detail unlogged and rethrows at the next frame, so no tap or button fails with
the log.

Once a player whose play data is logged chooses on a fail's card, RETRY, an option or the leave
card's HOME (LEVELS for a level the owner opened from the list), a card in the fail card's place
asks "Whose fault was it?" with MY MISTAKE, UNFAIR and I DIDN'T KNOW, and a small SKIP under them
(P12 item 8, Q98); the choice is made at the answer or at SKIP, and the dim takes every press above
the bays until then. The log keeps the answer as `self_blame`, after the choice's own events, with
the survey's rate, every fail in the greybox (Q121); SKIP logs nothing, and P13 counts the fails
with no answer. A fail is asked once. Giving the level up and the top bar's Restart ask nothing, nor
does the Example's fail, nor a player who does not send. The design draws no such card, so it is
built from its parts and its words are plain ones for the greybox (`SurveyCopy`), which P15 settles.

A player of the store's version is asked after one fail in ten (Q121): `SurveyDesk` draws for each
as its card shows, from Level 12 on, and at most once a UTC day, and `self_blame` carries that rate.
`covered-lot-survey.json`, beside the save, keeps when it last asked. Nobody is asked there yet, as
no page asks whether they share how they play.

### The consent screen and Test data

The design draws neither of the play data's screens, so `PlayDataView` builds them from the rules'
parts (the bar, the panel cards and their text) and plates across the column, plain until the user
designs them. The consent screen covers the home screen or the level list until the player
answers, once the code is accepted and before anything starts: the drafts' text
(`docs/grilling/p12/texts`), the developer named only in the notice, scrolling over SEND MY PLAY
DATA and PLAY WITHOUT SENDING, which stay in view under it, of the same tone and size, and no way
past it but an answer. Test data, which
the plate under the settings opens (Q170), has Back, which returns to them: while the game sends,
the tester's code and STOP SENDING AND DELETE MY TEST DATA, which asks once, STOP AND DELETE or
CANCEL, and then withdraws; while it does not send, that nothing leaves the phone, with no way to
start sending later; once withdrawn, what follows. The texts are drafts, and the user's details
stay out of this public repository: the privacy email (B3), the notice's address (B6), the
deletion time (B9) and the developer's country read `[to be filled]` (`Copy.UnfilledBlanks`) until
a release build fills them from a blanks file outside it (see The release build), and
`tools/build-release.sh` refuses a bundle for Play while one does. A development build keeps them,
and so does `--check` with no blanks file. Once the notice's address is an `https://` address,
`Copy.LinkOf` gives it as what the lines that show it open, and their cards open it in the phone's
browser when pressed; they look like the other cards, as how a link looks is the user's to design.
While it is a blank, no card takes a press.

### The settings

The design gives three settings (U18) in its settings panel and draws no screen for them, so
`SettingsView` builds one from the rules' bar, the levels' heading and the design's plates (Q128).
SETTINGS on the owner's list and on the home bar opens it, and Back closes it. It is the place a
tester's tag and Test data share (Q170): everything under its bar scrolls, so that a display as
short as a folding phone's inner screen reaches all of it while Back stays in view; for a tester,
the tag comes first, the code and the form; then SOUND and MUSIC, each OFF or ON (P15 item 3,
below); SLIDE BY, DRAG or TAP, how a piece is sent out; MOTION SPEED, SLOWER and FASTER with the
speed between them in percent of the design's, from 25 to 150 in steps of 5, a step faded where the
speed can go no further; and REDUCE MOTION, OFF or ON. With it on, each motion lasts at most 120 ms,
pages, cards, toasts and the mark sheet fade where they stand, a piece fades out and in at its bay
instead of flying there, and nothing shakes, nudges or goes past its place and back, while what the
player looks at or reads stays as long as ever. Until the player picks one of the two it is as their
phone is set, ON where Android's Remove animations is on (`PhoneMotion`), which the game asks as it
starts and each time it gains the focus. A player who knows the Daily Lot has two more under them:
DAILY STREAK (Q103), whose OFF leaves the Daily Lot's page the days solved and the best streak
alone, and LEAGUE (Q190), once they have been told how it works. One who knows the duels has DUEL
LINES (Q232, below) too. The Daily Lot's data, the league's and the duels' keep these three, not the
save. With the play data, TEST DATA follows them and opens Test data (above), whose Back returns to
the settings. A picked choice is cream with a tick, the other dark. A press changes its setting at
once, and the save keeps it (Q169); a new player starts with both sounds ON, DRAG, 100% and their
phone's motion, and starting over and switching packs keep the settings. As the prototype's settings
reach its play and home stages, they set how the play screen sends a piece out and the speed of the
level's clock and the home screen's demo's, from the launch on. The screens' changes, the play
screen's cards and toasts and the home screen's own two motions, the LOT plate's nudge and PLAY's
pulse, keep the design's timing at any speed; with REDUCE MOTION on, those two stand still, and so
does the outline round the covers that Insight can lift, which otherwise pulses until the player has
picked one. The play screen offers no way to the settings. The words are plain ones for the greybox
(`SettingsCopy`), the speed in percent and its steps in words, as every English string the game
shows is printable ASCII; P15 settles them.

Under all that, and apart from it, lies what opens something else (`SettingsFoot`, Q234): LANGUAGE,
once the game speaks more than one (below), on a plate with the one it speaks; PRIVACY OPTIONS,
while the ad network has a form of the player's to open again ("The ads"), and beside it PRIVACY
POLICY, once the policy has an address (Q200); DELETE IT, under YOUR ONLINE DATA, while the player
has an account online; HELP, which opens the rules, and CREDITS (`CreditsView`): who made the game,
and whose type and icons it has, whose licences lie in `Assets/StreamingAssets/Licences`. The last
line has the version and the player's code, by which an account is found whose player asks for its
deletion outside the game (Q115). On an inner screen held upright those with one plate stand two by
two, one in each half, so that none lies on the fold.

DELETE IT opens a slip (`OnlineDataSlipView`), a ticket whose one stub has what the servers hold of
the player, the league, the duels and the days, and the other what stays on the phone. It asks
first, with that stub torn off, and its red plate keeps the data. Once DELETE IT there is pressed,
nothing takes a press until the servers have answered, Android's Back neither, as a deletion on its
way can't be called back; then the stub is gone, or, without an answer, whole again, with TRY AGAIN,
which goes on where the deletion stopped. A player who shares how they play shares no more from then
on, and the statistics delete what they had (`PlayDataKeeper.EndSharing`). So far the owner's
development build and the trial build alone have accounts.

A step of the player's makes the account (Q114): playing the Daily Lot, going to the duels' page or
saying yes to the league. A call that the game makes by itself, at the start, on the return to it or
as a page opens, makes none (`CallGate.Unasked`, `InstallationPlayer`). At each start the phone
signs in to the account it knows (`AccountDesk.ComesToTheFront`), and so finds out when that was
deleted outside the game: the league, the duels and what else the phone keeps of it begin anew the
next time the player is home, and until then no call makes another account in its place.

### The sounds

The game has 33 effects and one loop of music (P15 item 3), the project's own until the user
replaces them after the release (U20). `tools/sounds/make.py` computes them, with nothing recorded
or taken from anywhere, and writes them to `Assets/CoveredLot/Resources/Sounds`: each effect a mono
WAV at 48 kHz, the music an Ogg Vorbis file of 84 seconds. The files are kept in the repository, so
only a change of a sound needs the script (with Python's numpy, scipy and imageio-ffmpeg).

A piece that leaves sounds its slide, its tarp as it comes off, its clack in the bay and its
colour's note; three of a colour that clear sound three notes up from it; and a blocked piece, a
mark, a look through Insight, a slide that has gone far enough, the end of a level, each star and a
pressed plate have each their own. The notes share one scale with the music, and the lighter a
colour the higher its note. Each sound stands for something the screen shows, so the game plays the
same without them.

The screens tell Core's `GameSounds` what happens and which page they show, and it gives the speaker
(`ISpeaker`) the effect and the music's level: full on the pages, low over a lot to play or to
watch. An event with several takes never sounds the same one twice running. `PhoneSpeaker` plays
them, brings the music to its level by and by, and keeps it silent while the game is not in front of
the player or another app plays: `Assets/Plugins/Android/MusicFocus.java`, beside the activity, asks
Android for the audio focus each time the game comes to the front, and only if no other app plays
then. The effects sound either way, and the game mutes no other app. Unity's audio buffer is its
shortest, 256 samples, so that a sound follows the finger closely. The home screen's demo lot, the
tests, the captures and the bot's runs are silent.

### The languages

So far the game speaks English alone, but its words are ready for the seven other languages it will
have (P15 item 8, Q117): French, German, Italian, Spanish, Brazilian Portuguese, Japanese and
Korean. Still to come are the translations, and signs for Japanese and Korean, which the game's type
does not have.

Every text a player can meet is a property of `Copy` without parameters that says its English
itself, and its own name is the key by which a translation has it, as in `Levels => Say("Levels")`.
There are 516: a line; lines that a design breaks by hand; a pattern, with places for what the game
puts in; a text that goes by a count, with one form for 1 and another for the rest; the ending of a
place's number; and a sentence about a colour, which has one entry for each colour, as other
languages bend the words around it. No sentence is put together from parts, which stand in another
order elsewhere. What stays English is a constant: the game's name, the names and licences in the
credits, glyphs, and the lines that only testers or development builds see.

A language's words are a table (`WordTable`), whose file `WordTableJson` reads: each text with its
key and the English it was made from. A text the table lacks reads English, and so does one whose
English has changed since, until it is translated anew. What else the game has to know of a language
is in `LanguageRules`: its tag and own name, how it counts, and what it sets between the thousands
of a number. A build holds the tables under `Resources/Words`, each file named by its language's
tag, and offers English and the languages whose table it holds.

The game starts in the language the phone is set to, where it has that one, and in English
otherwise, until the player chooses on the page of the languages (`LanguagesView`, Q234), which the
settings open: each stands there by its own name, the one spoken on cream with a tick. The choice
lies beside the save (`covered-lot-language.json`), and starting over keeps it. It counts at once:
`Copy.Speak` has the copy speak the language from then on, and as a screen keeps what it has
printed, `GameRoot` makes the screens anew, with the page still open. While a build has English
alone, neither the page nor its plate is there.

The screens are drawn for English. In any other language a line longer than its box is drawn smaller
(`TranslatedLabel`, which `Classed.Label` makes there), lines that are read together all in one
size, and the boxes that are as wide as their words get an end under `.cl-translated` in the sheet.
In English every line keeps the size the design gives it.

`LongerWords` is a made-up language that shows what will not fit before a translation is paid for:
English with accents and a third longer, but for a few texts whose place is too narrow for that. No
build speaks it. The editor's tests that look at each page in every window do, in their run under
sv-SE (`[LongerInSwedish]`).

The texts go to a translator as an Excel workbook. `tools/words.sh make` writes one for each
language, from the captures in one folder into another: how the game speaks, a glossary, pictures of
its pages, and a row for each text with its page, a note on what it is for, how long a line of it
may be, and a cell to fill in, beside which the workbook itself says when a place is missing or a
line is too long. The notes are in `tools/words/notes.txt`; a .NET test fails while a text has none.
With `--store <folder>` a workbook also has a page with what the game's page in the store says.
`tools/words.sh take` holds a filled workbook to the game's texts (`TranslationCheck` in
`dotnet/CoveredLot.Words`) and writes the table of its language. Both need Python 3 with openpyxl,
and `make` Pillow too.

### The ads

After a won level of the campaign an ad may come, before the win's card (K24, Q32): the lot stands
still for a second in which no press does anything, the ad covers the game, and once it is closed the
card comes and the lot plays on. The engine decides how often (`PuzzleClient.Interstitials`): none in
the first 72 hours nor up to level 20's win, none for a week after a purchase nor for five minutes
after a rewarded ad, none once three rewarded ads were watched that day, at most six a day, and four
minutes and three won levels between two. None follows a fail, the Example, the Daily Lot or a duel,
and none comes once the player has Remove Ads or has spent its price on other things (`Spending`).

`AdDesk` keeps what those rules ask for in `covered-lot-ads.json` beside the save: the game's first
start on the phone, the last ad, the wins since and the day's count. The clock is the phone's; one put
back counts as no time passed, which can only hold an ad back. An ad that did cover the game is told
to the play data as `interstitial_shown`, with the level it followed and those counts.

The other ads are those a player chooses to watch for what they bring (`IRewardedAds`), on the card
of a fail ("The fail offer and test gold") or for a life ("The lives").

In Europe, the United Kingdom and Switzerland the ad network asks the player first, with a form of
its own (K24, `IAdConsent`). The game tells the network nothing, not even that it runs, before ads
are near: that is once the player's next level is Level 12, whose fail is the first thing that
offers one, at the game's start or as that level begins. The form comes over the open home
page and nowhere else, once a start at most, and until it is answered the network loads no ad.
PRIVACY OPTIONS in the settings opens it again, where the network says that it must.

The network is Google's (P15 item 5). A piece of Java speaks with its ad library and with the one
that asks for consent (`GoogleAds.androidlib`, in `Assets/Plugins/Android`); the game calls it
through `PhoneGoogleAds`, and hears what becomes of it as lines of JSON (`GoogleAdsAnswerJson`).
`GoogleAds` decides what it is asked: no ad is loaded before the consent allows it; one of each kind
waits at most, for a little less than the hour that Google gives it; and one that the player chose
has earned its reward when Google says so, and brings it once it is closed. An ad between levels is
loaded only where one may come before long, so none is for a player who has removed them. Google is
asked for ads up to PG alone, and they are silent while the game's sounds are switched off. The
library's own number for a player within one maker's apps, which it makes unless told otherwise, is
switched off as soon as it has started. `tools/check-android-libraries.sh` plays the Java without a
phone.

Only a build that is asked to holds all this (`GooglePartsInBuild`): `tools/build-android.sh --ads`,
with or without `--trial`, makes an APK that shows Google's ads for tests, and
`tools/build-release.sh --ads` a bundle (above). Any other development or trial build has `TestAds`:
where an ad would cover the game, a slip says so until it is closed. One that the player chose has
earned its reward once it has shown for five seconds; closed sooner it brings nothing, as a real
one. A game over a folder of the tests' or the bot's own has those too, and none between levels. A
release build shows no ad yet, whatever it holds: they come with the shop and the online pages.

### The fail offer and test gold

A fail may go on (P12 item 5). A player starts with no test gold and earns it as the brief's
starting economy pays it: 10 for a plain level won, 20 for a covered one and 5 for each star
(`TestGold`), and for a level won before only 5 for each star the win adds (Q125); the save keeps
the gold, whether the player's first game is over (at their first won level, Q97), the onboarding's
free spares and the stars of each level of its pack won, the most of the level's wins (`TestSave`,
format 5; a save of format 4 reads with both sounds on, one of format 3 with the default settings
too, one of format 2 with no stars either, and one of format 1 with no gold, no free spare and no
stars, its first game over once its next level is past the first; a save that moves to another pack,
as the owner's switch does, starts with no stars). The fail card waits for the engine's two solves,
the near miss and the rewind reach, which run on a worker thread while the fail plays out
(`FailAnalystOnAWorker`), and then shows the fail's choices (`FailChoices`): before Level 5, on the
Example, and when the solves broke, only RETRY and leaving; on Levels 5 to 11 (P10's onboarding) a
free +1 BAY on a near miss, twice for a player; from Level 12 the fail screen of the one fail offer
(`FailOffer.Eligible`, with the game session's counts): +1 BAY for 150 gold on a near miss while the
attempt's spare is unused, a rewind for 50 gold when one can still win (Q129: of up to N moves, the
attempt's `RewindLimit` at the fail), and one rewarded ad within its caps, never in the first game.
A screen counts toward the game session's four, and a free spare toward the player's two, once its
card shows; a fail left before its card showed counts for nothing.

A fail that something can still save has a card of its own (`RescueCard`, Q234, drawn in
docs/design-q198): the free retry first and alone in red, then one more bay, a rewind and the ad,
all of one size, each with its thing on it, and under each price in gold what that gold is worth in
money, once the store has said what gold costs (`ShopDesk.WorthOf`). A rewind offers three lengths
at most, N always among them: 1, 2 and 3 of three, 1, 2 and 4 of four, 1, 3 and 5 of five. A choice
that the player's gold does not reach stands there dull, by itself, and takes no press.
`FailCardPlace` stands the card clear of the bays that ended the level, which alone stay lit, and of
a fold, in a form for each shape of window; in design A's column INSIGHT and MARK are away under it.
Any other fail keeps the plain card with its sentence. The ad covers the game (`IRewardedAds`).
Watched for as long as its reward asks, it brings the bay, or else a rewind, for which the card
comes once more, free, to be told how far back; closed sooner it brings nothing and counts for
nothing, and the card comes again. The card offers one only while an ad is loaded. `FailSamples` has
the fails the design draws, for the captures and the tests. Taking an option closes the card and the
level goes on, the lot laid out again with one more bay or the vehicles a rewind took back, and it
may fail again to a screen of its own. A win after a rewind earns the stars of the attempt's peak,
the moves the rewind took back counted (Q123). RETRY or leaving declines every option, and only then
does the attempt end as the fail; even a fail nothing can let go on waits for that choice, as giving
the level up ends it as a concede (below). The fail cause, the third solve, is worked out on a
worker while the player chooses and logged with the end, after the screen has answered (TC9). The
play log has `offer_shown` and `offer_result` for each paid option, `gold_change` and `ad_rewarded`;
`level_end` tells the win's gold and whether the spare was taken, and `session_end` adds up the gold
its session moved.

The Daily Lot pays 10 gold for each star of the day's best try, a later one included, and never a
star twice (`DailyGold`, Q227); the day's book keeps the best later try beside the first for it.

### The lives

From Level 20's win on the home counts the player's lives beside their gold (Q102, Q223;
`Core/Lives`), so far in the development build alone, for its owner. A player holds 6 at most,
and one comes back every 30 minutes, also while the game is closed. A Campaign attempt at a level
not won yet takes one at its first fail, before anything else happens; retries, restarts, giving up,
passed levels, the Daily Lot and the duels take none, and the fail card says nothing of it. With no
life held, a level the player has not begun waits (`Navigator.WaitsForALife`): PLAY and its cell
open a card over the home in the level's place (`LivesCardPicture`, `LivesCardView`), while the
level they began last stays free to go back to, and the owner's own list opens every level at once.

The card says how many minutes the next life takes and keeps up with the clock; once a life is back
it says so and offers PLAY. Its ways on are an ad for a life, three a UTC day within the caps every
rewarded ad shares (Q104), the Daily Lot, and BACK, which Android's Back does too. Lives are never
sold, and nothing outside the game tells of them. The ad is one of those the fail card offers. The
phone keeps the lives beside the save, in `covered-lot-lives.json` (`LivesBookJson`, format
`covered-lot-lives` 1), by its own clock: one put forward brings them early, which harms no other
player, and one put back makes nobody wait longer than 30 minutes for the next. It keeps the level
begun last by its id, not its number, which an update may move.

### Insight

The player learns what Insight does when it can first help them (Q105, Q124;
`Navigator.IsInsightDue`), so far the development build's owner: over a covered level in play once
they have stalled on it for 20 seconds or failed on a covered level before, which the phone keeps
until then, and otherwise on the first covered level from Level 27 on. The game looks each frame
(`PlayView.EachFrame`), and once the lot lies still with nothing open over it the card comes
(`InsightCardPicture`, `InsightCardView`), never over the fail screen. It shows a piece half out
from under its tarp (`HalfCoveredFigure`) and offers TRY IT and NOT NOW, which Android's Back does
too. INSIGHT itself, lit over the dim, already counts the player's first three charges and does what
TRY IT does. The card comes once, and the play clock stands still under it, as under the rules.

A charge lifts one cover, once a level, and every new try at the level keeps that cover open. Every
third covered level won for the first time earns a charge more, and so does the first solve of a
day's Daily Lot; a player holds 3 at most, and none is ever for sale or for an ad. While INSIGHT can
lift nothing on a level it is greyed, and a press on it says why (`InsightPlatePicture`): "One cover
a level.", or "Win covered levels to earn more." A win's card has a ticket with the gold the win
gave (`EarnedPicture`, `EarnedTicket`), a tester's too, and beside it the charge if it earned one; a
win that gives nothing has none. The phone keeps the charges and the covers lifted beside the save,
in `covered-lot-insight.json` (`InsightBookJson`, format `covered-lot-insight` 1), each cover with
the id of its level and the fingerprint of the board it was lifted on: when an update gives a level
another board (Q120), its covers are all down and its Insight can be used again.

### The cards for new tags

The first lot with a tag of a kind the player does not know explains it before their first move
(Q234; `Core/Tags`): "not R", "same as ahead", "differs from ahead", and the tags that count
("touches 2 G"), on a level, in the Daily Lot and in a duel. Testers get none, so that their levels
stay the same from one version to the next. Once the lot lies still the card comes
(`PlayView.EachFrame`), before Insight's, and the play clock stands still under it. It says in large
print what the lot's own tag says (`NewTagPicture`), shows it on a small lot (`NewTagLot`) and as
the list has it, and says what it means; GOT IT puts it away for good, as Android's Back does, and
the next new kind on the lot has its card then. Of a lot's tags that count, one that counts a piece
is shown rather than one that counts none, and a count past five, for which the small lot has no
room, waits for a later lot.

`NewTagPlace` stands the card in a form for each shape of window. On a square or a wide one the
tag's own row stays lit at the head of the list; what the card would cover only in part is away
under it. The phone keeps the kinds explained beside the save, in `covered-lot-tags.json`
(`TagBookJson`, format `covered-lot-tags` 1), a release build too. `NewTagSamples` has a level for
each kind, for the captures and the tests.

### The stats

From the first level won on, STATS in the settings' bar leads to the player's record (Q101;
`Navigator.Stats`, `Core/Stats`), so far in the development build alone, for its owner, and Back
leads to the settings again. Nothing is kept for it: it is counted from what the game keeps anyway
as the page opens, so it agrees with the level list and the Daily Lot's page, and a level that an
update took off the map stays in it (Q166). One season ticket holds it in three stubs
(`StatsPicture`, `StatsTicket`). The campaign's has the levels passed and the stars, and once a
covered level is won how many of those needed no Insight. MOST BAYS USED sorts the wins as their
stars do, by the most bays they had in use at once: as many as par, one more, or more than that.
Each kind is a piece in one of the game's own bays, as long as its share of the largest count
(`StatsBaysMeasures`). The Daily Lot's has the days solved, how many of them on the first try, and
the best streak, which every player sees, also with the streak off, as it never goes down. Before
Level 20's win it says when the Daily Lot opens, and then, until a day is solved, that none is yet.

The settings keep their plates clear of an inner screen's fold: held upright, the two plates of a
row stand 24 units apart where it runs between them, and held sideways a heading lies on it. The
ticket's long tear line lies on it in the first case. On a square or a wide window the ticket lies
open across the page.

### The tries that count

A try that the server counts, the day's first at the Daily Lot and every one in a duel, goes on from
where it was left. The phone keeps it when the player leaves it and when the game goes to the
background, and, as a crash gives no notice, after each move once the lot lies still
(`Navigator.LotLiesStill`), when nothing that moves has to wait for the file.

### The Daily Lot's grounds

Days solved at the Daily Lot give four grounds for the lots, which are never sold: COBBLE at 7 days,
TIMBER at 30, MARBLE at 100 and BRASS at 365, each with gold (Q103, Q222; `DailyReward`). The shop's
skins are one flat tone; these have a pattern each, worked out for the lot's own cells, so that
joints, boards and slabs keep in line with them (`Client/Grounds`). What stands on a pattern stands
out as much as on concrete (`SkinGroundTests`), and under words a ground lies in its one flat tone.
Working a pattern out takes a while, so the last few are kept (`GroundPatterns`).

They stand on a shelf at the shop's foot once the Daily Lot is open to the player (`GroundShelf`). A
press on one opens its page (`GroundView`), where a stub of the Daily Lot's ticket counts the days: a
hole for each one solved, through which the ground shows, and a ring for each still to come
(`GroundStub`, `DayHoles`). Once the ground is the player's, USE IT puts it in use.

After the day that gives one comes its card, once, and then the day's page (`PrizeView`,
`Client/Prize`): the Daily Lot's ticket with a hole for each of the days, and the ground hanging from
it as a board, with its name, a small lot and its gold. USE IT lays the ground under the player's
lots; the other plate, and Android's Back, leaves them as they are, and the ground waits in the
shop. The card is kept until it is answered (`ShopBook.Prize`). Where a window leaves the board less
room than it was drawn with, the board is smaller.

### The lines after a duel

Once both have played a duel, each can say one of six ready-made lines to the other (Q232), in place
of a chat: nothing that a player writes reaches another. The ticket on the duel's own page has a
place for each at the foot of their half (`DuelEndedTicket`): a small stamp once a line is said, and
until then, in the player's own half, SAY IT in the same frame, dashed (`LinePlace`). A press on it
opens a slip with a rubber stamp for each line (`LinesSlipView`, `RubberStamp`).

One press says the line, and the first one said stands. The stamp stays down until the server has
answered, and nothing on the slip takes a press meanwhile; without an answer a slip offers to say it
once more. A line that comes in later is marked NEW on the duel's row until the player has opened
that duel's page. A player who has blocked the other neither hears nor says one there. DUEL LINES in
the settings switches them off: the tickets then have neither the lines nor their places. The duels,
and the lines with them, are in the owner's development build alone so far.

### The progress on a player's phones

A player who connects Google Play Games will have a copy of their progress kept online, which their
phones share (Q114). The copy, how two are joined, the server's part and the phone's are here, and
so is the way to the link, whichever accounts the player has, with its calls to Unity's services and
to Google. No page offers the link yet, so no phone sends anything.

`ProgressCopy` (`Core/Progress/`) holds what lasts: the place in the campaign, each level's best
stars and whether it was won without Insight, the first steps, the days of the Daily Lot, the skins
and grounds, and a share for each phone (`PhoneShare`). Two copies are joined by keeping what either
has, which comes to the same whichever comes first and however often. The gold is reckoned, not
kept: what the levels, the days and the grounds have paid, each once, and what each phone has added
to that, the gold bought on it less the gold spent. Nothing in the game counts a phone's share: it
is what the player's gold there is beyond all the rest (`PhoneProgress`). Progress that came without
its gold would therefore lower the gold on every linked phone, so whatever gives a player progress
pays them at once what the copy reckons for it (`ProgressCopy.GoldBy`).

`ProgressHere` puts the copy together from the save and from the books of the Daily Lot, the shop,
Insight and the tags, and puts a joined one back in their place, the save with the gold first.
`ProgressDesk` calls the server: at every start, when the player comes back or leaves and something
has changed, after a purchase, and every half hour as they come home. What it answers is taken in at
home alone. `covered-lot-link.json`, beside the save, holds the name the phone goes by and how far
its link has come; no backup takes it along, as another phone goes by a name of its own. The module
keeps the copy as an item of the player's own that only the server writes (`StoredCopy`), and joins
each one that comes with the same code (`ProgressCopies`).

`ConnectDesk` (`Core/Accounts/`) links the player's account online with their Google Play Games when
they ask for it (`Navigator.ConnectPlayGames`). A phone without an account is signed in to the one
that is linked already, or to a new one. A phone that has another account than the linked one, which
comes from an earlier phone, goes on with one of the two: the one that has a name, or the earlier
one when neither has; with two names the player says which (`ConnectEnd.TwoNames`,
`Navigator.GoOnAsBefore`). The other is deleted, once its copy of the progress has been brought into
the one that stays. The desk makes these calls alone with the servers, like the deletion of the
player's data, as they settle which account the phone goes on with: `CallGate` lets one after the
other of them in, and no call of the game's other parts goes out meanwhile. A call that gets lost, or
a game that is stopped, leaves nothing half done that the next press would not go on from;
`NavigatorConnectTests` has each call go wrong once, on phones with the whole game each and accounts
of their own (`Support/PhoneAccounts.cs`).

`CloudLink` (`Online/`) makes the desk's calls. Unity's sign-in package holds one account at a time,
and an answer that comes late puts its account there, whichever is wanted by then, so the package
keeps to the phone's own. The account that is linked already is reached by plain web requests, with
a key that only the game's memory holds (`OtherCloudPlayer`, Core's `OtherAccountCall`). A link that
the account has already counts as made, by a call whose answer got lost. After any other link that
fails, the phone signs in anew before its next call, as the account may have been deleted elsewhere
while its key still opened it.

Google Play Games says who the player is. A piece of Java (`GooglePlayGames.androidlib`, in
`Assets/Plugins/Android`) asks Google's library, and gives the game a code that is good for one
sign-in (`PhonePlayGames`, `PlayGamesAnswerJson`). It asks for nothing else about the player, and
Google's library starts only once the player asks for the link. `tools/check-android-libraries.sh`
plays the piece without a phone. A build holds it only when it is asked to (`GooglePartsInBuild`),
with the game's own ids from the file of the user's details: a trial by
`tools/build-android.sh --trial --play-games --blanks <file>`, a bundle by
`tools/build-release.sh --play-games` (above). No other build has the desk that makes the link.

### The game's servers

The Daily Lot, its league, the duels and the copy of the progress play on two Cloud Code modules of
the game's Unity Cloud project, which are built from the same files, `dotnet/CoveredLotCloud`. The
store's version calls the players' module, `CoveredLotLive`; the trial, the development build, the
game bot and the live checks call the tests' one, `CoveredLotCloud` (`GameModule`,
`BuildKinds.ModuleOf`). All that the players' module stores has a name that begins with "live-", and
all of the tests' one that begins with "test-" (`StoredNames`), so no test meets what a player did.

A change to the server goes to the tests' module first, and to the players' once the live check of
the first is green:

    tools/cloud-indexes.sh
    tools/cloud-deploy.sh           # a minute later: tools/cloud-check.sh
    tools/cloud-deploy.sh --live    # a minute later: tools/cloud-check.sh --live

`tools/daily-pool.sh` makes the days' boards and `tools/duel-pool.sh` those of the duels, with
`--live` for the players' module. They all need Unity's UGS command line tool, signed in, and none
of them runs in `tools/check.sh`.

### Giving a level up

Home over a level the player can still give up, in play or on its fail, shows the leave card in the
fail card's place (P12 item 6; the design shows none, so it is built plainly from its parts, Q128):
"Leave the level?", on a tester's next level a line that tells what GIVE UP does ("Give up and go on
to the next level. Home keeps this level for later.", or on the last level "Give up and finish the
test: this is the last level. Home keeps this level for later."), and GIVE UP, BACK and HOME (LEVELS
for a level the owner opened from the list). It closes an open mark sheet and lets go of a press
another finger still holds on the lot, so nothing moves under it; the top bar's Rules lets such a
press go too. While it shows, the dim takes every press above the bays and the play clock stands
still, as under the rules (`ScreenHost.PlayCovered`). GIVE UP ends the attempt as a concede
(`Navigator.Concede`): a tester's next level opens as on a win (Q88), which the save keeps at once,
with no gold and the first game going on (Q97), and the owner goes back to the list; given up on its
fail, the fail screen's options are declined, a free spare its card gave stays had, and the play
log's `level_end` (`abandoned`) follows the fail's `fail_detail`, logged at the fail. BACK returns
to the level as it was, under its fail card again, which shows then if the fail played out or its
choices came in under the card, and HOME leaves the level as it stands. A won level has no leave
card, and while an ad plays Home, Restart and Rules do nothing. RETRY and Restart start
the level afresh: the spare's bay, the rewinds and the marks stay with the attempt before, and only
the level's Insight carries over (Q42).

### The game bot

A development build, and Play mode in the editor, can play the game by itself (Q160): the bot run
`bot` presses the plates and slides the pieces through the game's own screens and input path with a
finger of its own, a touchscreen the bot adds to the Input System, while the phone's own touch and
the mouse are off, and the engine's bots choose the moves, Planner3 unless the settings name
another, from the run's seed. After every press and move it checks the game: the session's position
is the bot's own engine attempt's after the same step, and the lot shows it; nothing was logged as
an error; something on screen takes a press; the save on disk is the player the game shows. At the
end of each stretch the game is loaded again over the same folder and must show the same. It plays
its legs one after another, each from a save of its own in a folder of its own:

- `first-launch`: a fresh install takes the tester's code through its field and START, answers the
  play data's question PLAY WITHOUT SENDING, reads the rules, fails Level 1 and retries with no
  survey card shown and nothing logged, and wins Levels 1 to 3;
- `level-one`: a tester who has entered the code and answered the question wins Level 1;
- `fails`: the tester at Level 5 plays each card of the onboarding's fails: the free spare, RETRY,
  and the leave card's BACK and GIVE UP;
- `survey`: the tester at Level 5 who sends play data answers the survey with each answer and with
  SKIP, after RETRY, the free spare and the leave card's HOME;
- `concede`: the tester gives Level 5 up in play and leaves a fail of Level 6 for later (P12 item 6's
  checks 3 and 4);
- `offers`: the tester at Level 12 with gold takes each option of the fail screen, the spare and
  the rewind, for gold and for the ad;
- `stars`: the owner goes from their home to the list (Q179), wins Level 1 with two stars, three,
  then two again, the wins after the first paying only for the stars they add (Q125), and the save
  keeps three; after a restart their home plays Level 2;
- `settings`: from the list, the owner changes each setting on the settings screen, the sounds' two
  among them, which shows each change at once while the save keeps it and the play screen and its
  clocks take it, wins Level 1 so, finds the settings applied after the app starts again, then puts
  them back;
- `lives`: the owner at Level 21 with two lives fails until none is left and wins all the same;
  Level 22 then waits on the home's card, while the passed Level 21 plays from its cell. The ad
  gives a life, and Level 22 explains its tags; its fail takes the life, and the owner goes back to
  the level without one, is taught Insight there and lifts a cover. Level 23 waits until the time
  has brought a life back, a few seconds after the app starts again (Q102, Q104, Q105, Q234);
- `long-run`: a tester who sends play data wins every level of the tester's form in turn, from the
  settings' `from=` level to the last, and home and the save then keep every level played.

Only `survey` and `long-run` send play data (Q4): every other leg plays a tester who does not. The
play data stay in the leg's folder, and the bot presses nothing that hands them to another app or
opens a web page. The tester is K7Q2MU, of form B, unless the settings' `form=a` names form A's
tester, 23456B. Levels 1 to 11 are the same in both forms, and from Level 12 the forms' boards
differ (Q88's twins), so `offers` and `long-run` play boards of the form's own; `stars`, `settings`
and `lives` play the owner, on form A either way.

The run writes its report, `bot-report.txt`, in its folder: for each leg its player, the levels
played and how each ended, the frames timed as levels open and at fails, each failed check with
the screenshot taken then; then the result. On a phone the folder is `bot/run-NNN` in the app's
external files folder, `/sdcard/Android/data/com.saturnwave.deduce.dev/files` (Unity's
`persistentDataPath`), in Play mode a temporary one, never the install's save or play data; the
log gives the report too, and the app quits with the run's exit code: 0 when every check passed, 1
when one failed or the run ended on an exception, 2 when the settings are no bot run's. While the
run plays, the phone's screen stays on.

On Android the launch intent's extras name the run and its settings, `seed=<number>`,
`bot=<greedy|planner1|planner3|expert>`, `legs=<leg>+<leg>`, `slide=<drag|tap>`, `from=<level>`
and `form=<a|b>`, each at most once and in any order; a run that names no legs plays them all.
`slide=` is the control mode each leg begins in: when a leg's start slides by another, the bot sets
it in the game's settings as the settings screen does, so the save keeps it:

    adb shell am start -S -W -n com.saturnwave.deduce.dev/com.saturnwave.deduce.CoveredLotActivity -e covered-lot-run bot -e covered-lot-bot seed=1,bot=planner3,legs=long-run,from=1

The whole greybox pack in each form, as P13 plays it (Q161), is two runs: `legs=long-run` plays
form B's and `legs=long-run,form=a` form A's.

`tools/bot-phone-run.sh <adb> <engine-dir> <settings>` starts it so, waits for the app to quit,
copies the run's folder off the phone with adb into `artifacts/local/bot-phone`, and exits with
the worse of the bot's verdict and the play data's. `tools/validate-records.sh <engine-dir>
<folder>` gives the play data's: `dotnet/CoveredLot.PlayDataCheck`, the schema test, reads them with
the shared client package's own reader and checks every event against shared §5, and the engine's
`validate`, built from the synced engine commit, judges every record against both forms. In the
editor the PlayMode tests `BotLegTests` play each leg, the long run on each form, and keep the
folders of the two legs that send, in `artifacts/local/bot/survey`, `artifacts/local/bot/long-run`
and, for form A's long run, `artifacts/local/bot/long-run-form-a`, for the script:

    tools/validate-records.sh <engine-dir> artifacts/local/bot

## Checks

Run these from the repository root in Git Bash:

- `tools/check.sh` runs the repository, .NET and Unity checks, but not the push scan or its
  self-test (both below), and reports each step: `tools/check-repo.sh`,
  `tools/fill-blanks-self-test.sh`, `tools/check-android-libraries.sh`, `tools/check-dotnet.sh`, the
  Unity tests in EditMode and in PlayMode, each under tr-TR and under sv-SE, and then
  `dotnet/CoveredLot.UnityChecks` under both cultures. It needs the Unity CLI (`unity`) and the .NET
  SDK, and the Unity editor closed: it refuses to start while `Temp/UnityLockfile` exists, or while
  a release build's C# file of the user's details or its `.meta` is left behind. A run took an hour
  and eight minutes at last, on 24 December 2026 with the project imported and other work beside it:
  the .NET tests about five minutes, the EditMode tests ten in each culture and the PlayMode tests
  twenty. In a fresh clone the first Unity run imports the whole project first, which takes about
  seven minutes on a quiet machine and took more than half an hour while another Unity build ran, so
  the CLI stops the first run after an hour and each other run after half an hour; a run stopped so
  is reported as one that reached its timeout, which only the CLI's own output
  (`artifacts/local/unity/<run>.cli.txt`) records, not the editor's log. Before the Unity runs it
  deletes their old reports and logs in `artifacts/local/unity/`, Unity's build of the CoveredLot
  assemblies and of the shared client package's two (in `Library/ScriptAssemblies/` and Bee's copies
  in `Library/Bee/artifacts/`) and any `Assembly-CSharp` DLL, so the first run compiles every one of
  those assemblies and everything UnityChecks reads comes from this run. After them it fails if a
  `.meta` file is untracked, or if the runs changed git status, the diff against HEAD or an
  untracked file; while it runs it keeps what it compares in `artifacts/local/check/`. It exits 1
  when any step failed.
- `tools/check-repo.sh` checks the ignore and line-ending rules against a fixed table, and
  that every script is executable and fixes its locale, that `.editorconfig` leaves the
  bytes of the level texts and of Unity's own files alone, and that no release build left its
  C# file of the user's details behind.
- `tools/fill-blanks-self-test.sh` tries `tools/fill-blanks.sh` on blanks files of its own, with
  made-up details, in a fresh folder outside the repository: a complete file, one saved on Windows
  (CRLF, a byte order mark, notes and spaces), a key left out, a value left empty or as
  `[to be filled]` and the template (named, exit 1), and each value it refuses (an unknown or
  repeated key, a line with no `=`, a letter beyond ASCII, a tab, quotes around a value, an email,
  an address or a licence key out of form, and an id at AdMob that is out of form, Google's own for
  tests or given to both kinds of ads), a missing file, one it may not read (where `icacls` can deny
  it), an output path that is a folder or lies in a missing one, and wrong arguments (exit 2,
  nothing written). It decodes the values back from the C# file, one of them full of quotes,
  backslashes and an apostrophe, and checks that the file implements `Fill` as `PlayDataCopy.cs`,
  `GooglePlayKey.cs`, `GoogleAdIds.cs` and `PlayGamesIds.cs` declare it, that a build without a part
  of Google's gets no key and no id of that part's, and that no message holds a value. It also runs
  `tools/build-release.sh` up to the point where it would ask for a terminal: a bundle for Play with
  no blanks file, a missing one, one inside a git repository, in one whose owner git doubts or in a
  synced folder, or one that leaves a blank unfilled, and a keystore missing, inside a git
  repository or inside a synced folder, are each refused, and a complete file with a keystore
  outside both, named by full paths or by paths relative to the caller's folder, gets as far as
  asking for the terminal. `tools/build-android.sh` refuses a blanks file in the same places, and
  one given for any build but a trial with Google Play Games. The self-test needs no Unity.
- `tools/check-android-libraries.sh` checks the three Android libraries that speak with Google's own
  without a phone: it compiles each as Gradle does, against Unity's Android SDK and Google's
  libraries, but with every warning an error, and plays it against a make-believe Google (the
  `Checks.java` of each, under `tools/android-libraries`). Of the one for Google Play: one
  connection, made again after a failure; prices as Google has them; a purchase that Google has not
  signed, or signed for something else, left out; the window's end; and silence once Google has
  taken half a minute. Of the one for the ads: the consent form made ready, shown when the game says
  so, and its answer told; Google's ad library started by the first question for an ad and not
  before; an ad's course, its reward and its end, each told once; and an end for an ad that Android
  ended without a word. Of the one for Google Play Games: Google's library started by the first
  question and not before; a code for the game's service, and nothing asked for beside it; one
  answer to each question, also when Google never gives one; and as much time in Google's window as
  the player takes. Stand-ins play the few parts of Android they use; what Google only hands over
  are its own classes. It needs the editor's JDK, and Google's libraries in Gradle's cache, where
  the first build with `--billing`, `--ads` and `--play-games` puts them.
- Run `tools/scan-before-push.sh` before every push, with the branch you push checked out; no hook
  runs it for you. The repository is public, so it refuses the secrets it knows by their form
  (private keys, GitHub, Slack, AWS, Google and Stripe live keys or tokens, password assignments,
  keystore, signing and `.env` files, and a release build's C# file of the user's details),
  drive-letter paths, user, cloud-drive and app-data folders, the home folder and user name of
  whoever runs it and any non-noreply email, in HEAD and in the commits HEAD has that the remote
  does not. It does not read author or committer names. A search that fails stops it with exit
  code 2, so a failure never passes for a search that found nothing: Git Bash's grep 3.0 aborts on
  `-F` with `-i`, which kept the home-folder check from ever matching until it was found.
- `tools/scan-self-test.sh` proves eight of these catches (a private key header, a GitHub token, a
  drive-letter path, the user name, the home folder written in lower case, an outside author email,
  a signing file's name, and the names of a release build's C# file of the user's details and of
  its `.meta`), that a clean repository passes, and that a search that fails stops the scan with 2;
  it plants none of the others.

GitHub Actions runs `tools/check-repo.sh`, `tools/fill-blanks-self-test.sh` and
`tools/check-dotnet.sh` on every push
(`.github/workflows/dotnet-checks.yml`, on Windows, with the SDK `dotnet/global.json` pins). The
Unity checks need a Unity licence on the runner, so they stay local.

## .NET checks

`tools/check-dotnet.sh` needs the .NET SDK that `dotnet/global.json` pins, and no Unity
editor. It builds `dotnet/CoveredLot.Core`, the .NET build of the files Unity compiles from
`Assets/CoveredLot/Core`, against the engine DLLs in `Assets/Generated` and against
`dotnet/Shared.Client`, the shared client package's staged sources built as their own assembly
as Unity builds them (so Core sees the package's public types only), and runs
`dotnet/CoveredLot.Core.Tests` in Release twice: under tr-TR, then under sv-SE. After it runs
`dotnet/CoveredLot.Online.Tests` in the same way: the game's Online part as Unity compiles it
(`Assets/CoveredLot/Online`), over stand-ins for the few calls it makes to Unity (`Unity/`) and for
the services at the other end (`Support/`). It plays the tests of the link with Google Play Games
(`NavigatorConnectTests`) once more with each single web request, loses each of them once, or its
answer, or stops the game there, and holds the log to telling no key and no code
(`LinkRequestsTests`). `CoveredLot.Core.Tests` checks:

- the culture guard;
- the build guard (`dotnet/Directory.Build.targets`) with its analyzer settings, and that no
  other MSBuild or analyzer config file can override it;
- the level catalogue (`LevelCatalogue.Load(texts, form)`), which loads a form from the form's
  folder: over form A's shipped texts on disk it gives the Example first, with the par the
  engine's solver finds, then Level 1 to N in the order the form's `presentation.json` lists
  them, each with the slot and the par that file gives and the level its own text loads to,
  Level n in slot n - 1, as a greybox form leaves no slot out; form B gives as many entries,
  the same Example and then its own folder's texts; over fakes, a listed level's par is its
  entry's `peakPar` (not its bays less `minFreeCapacity`, which every shipped level matches),
  an Example whose par takes all its bays and more than 1,000 nodes gets that par (a fixed
  level, the calibration pack's slot 83, since no greybox level's par takes all its bays), and
  form A's folder holding form B's presentation file gives `AnotherPack`; and it gives the first
  problem of each source that has one, in a fixed order (the presentation file, the Example,
  then the listed levels), and every broken text as a problem without throwing, a broken text
  for every `LoadProblem` and for every `LotTextProblem` the engine's reader returns among them;
- the campaign (P15 item 9): the staged files are byte for byte what `dotnet/CoveredLot.PackParts`
  writes from the pack they make together, each part's grades those of its own levels, and the index
  says of each level the slot it is at and whether it is covered, as the engine loads it; the tool
  refuses maps that do not lead from the pack's first version to this one, one version at a time
  (`CampaignFilesTests`, `PackIndexTests`, `PackPartTests`). In the game
  (`LevelCatalogue.Load(texts, pack)`, `CampaignEntriesTests`) each of the 1,083 levels loads with
  the engine's text, slot, fingerprint and grade and a par its bays reach; a level reads the two
  files of its part, once until another part's level is asked for, and titles, ids, covers and the
  Example read none; an index that is missing, broken or another pack's gives `IndexUnreadable`,
  before the Example's problem; and the owner plays from Level 25 on into the next part, finds no
  level after the last, and comes home to Level 1's lot with nothing read again
  (`NavigatorCampaignTests`);
- the catalogue's copy: the problem screen's sentence and the exact development line of each
  kind of problem (`slot 0003: line 1, wrong header`, `presentation: another form's pack`,
  `index: missing, unreadable or another pack's`), with
  words for every `LotTextProblem` and `LoadProblem` value the engine declares, all printable
  ASCII without a banned word;
- the debug overlay's copy (`DevOverlayTests`, P12 item 10): the Example's line, `no grade |
  peak par 3 | slack 1`, every listed level's line from its grade, Plan and Think levels among
  them, the Example lost giving its three lines exactly, and each staged fail's lines in the
  analytics schema's words, the near miss's yes and no, the rewind reach's winnable and not
  winnable and the capacity and deduction causes among them, every line printable ASCII without
  a banned word; and the reading of a fail (`FailReadingTests`), over the 232 staged fail
  positions: its answers the game's own analysis gives, the near miss and the rewind reach one
  solve each, or none with no spare or move to solve, visiting the nodes the engine's measured
  solve of that position visits, the cause costing what the engine's analysis of it costs under
  the cause's budget, no more solves than the halvings of the attempt's moves, each of at most
  its budget plus one node; a solve that runs out of its budget counted whole, the budget plus
  one; and a cost of no solve visiting no node;
- the play session (`GameSession`), one attempt at a level through the engine. On the Example
  it gives the known answers: a new session shows vehicles 3 and 7 covered, with a peak of 0
  and no tap yet; tapping vehicle 5 first bumps it into vehicle 4 and leaves the state, the
  covers shown, the peak and the outcome as they were; the taps 0,3,4 reach a peak of 3 and
  leave every bay empty; the taps 0,3,4,2,8,5,1,6,7 win with a peak of 3 for three stars; and
  the taps 0,3,1,8 fail with the bays full. After the win and after the fail, a tap is ignored
  as the level is over and leaves the state, the peak and the outcome as they were. On each of
  the 182 levels the two forms' `presentation.json` files list, 91 each, the engine's par search
  with the level's own bays and 200,000 nodes finds the `peakPar` the file gives, and the
  winning order it finds wins through a session with three stars. Twelve seeded runs of taps
  per level (random taps seldom win a greybox level), on any of its vehicles, keep the peak
  equal to `LotSolver.PeakOf` over the exits played after every tap, give each bump the first
  blocker the engine's level names, ignore a tap only on a vehicle that has left the lot
  (`NotInLot`), and win no level below its par. A session made with a `won` callback calls it
  once, right after the tap that wins (Level 1 along the par search's winning order), and not at
  a tap after the win. The star rule (`Stars.For`) gives three stars when the peak is at most
  the par, two at one bay more, and one for any other win;
- the board and tag pictures (`BoardPicture`, `CluePicture`), what the board and the tags list
  show of a session. On the Example they give the known answers: each vehicle's box and label,
  from `0 (0,1,2x1) B^` to `8 (5,3,1x2) Y>`, and the pillar at (0,4); vehicles 3 and 7 shown
  covered with no colour and the others open in their own swatch; vehicle 3's badge 1 and its
  row of the tags list, `1: not R`; after the taps 0 and 3, a ghost for each, vehicle 3's `Bv`
  with badge 1 at (2,2,2x1), and the row still there; and a bump of vehicle 5 marks tile 4 as
  its blocker until the next tap. On a variant tagged `Not(3,R);Not(3,Y);Ahead(7,Same);Touch(7,Y,2)`,
  which the engine writes back as given and whose tags are all true of the board, the rows read
  `1: not R, not Y` and `2: same as ahead, touches 2 Y`, and the one link runs from cell 27 to
  cell 24 and stays as vehicles 6 and 7 leave; on another, an east-facing tagged vehicle's link
  starts at the highest cell of its footprint and its row reads `differs from ahead`. Along the
  winning order the par search finds for each shipped level, the Example included, the board
  has a tile for each vehicle in the lot and none for any other, a tile the session shows
  covered is covered with `?` for its letter, every other tile is open in its vehicle's swatch
  and letter, and a covered level shows a ghost for each vehicle that has left, a level without
  covers none; and each Ahead tag of the shipped levels links its vehicle's front cell to the
  first cell of the vehicle ahead on its path, as the engine's geometry gives them. The palette
  gives the colour ids 1 to 6 the six swatches with the letters R, B, Y, G, P and O, any other id
  throws, each swatch has a USS class of its own, and no two style names are the same;
  `CoveredLot.uss` has a rule for each of the 63 classes the style names give, and names no
  other `cl-` class;
- the HUD and the end card (`HudPicture`, `EndPicture`) and their copy. On the Example the HUD
  reads `4 bays free` and `Most bays used: 0 (par 3)` at the start, over four empty bays, with
  the ledger `R 1`, `B 1`, `Y 0` and the row `1: not R`; after the taps 0 and 3 the ledger
  reads `R 1`, `B 0`, `Y 0` and the status `Cover lifted: blue.`; after 0, 3 and 4, `Three blue
  cleared.`; after 0, 3 and 1 the bays hold B, B, R and an empty one, with `1 bay free`; and a
  bump reads `Something is in its way.`. Along the winning line the status names each lifted
  cover and cleared set, joined by a space when one tap does both, and on the Example with its
  blue vehicles made green, pink or orange it names those colours. Level 1, which has no
  covers, shows no ledger and no tags list. The winning line's card is the win card with three
  stars, `3 stars` and `Most bays used: 3 (par 3)`, and the taps 0,3,1,8 give the fail card's
  `All bays are full.` with the rule that frees bays, `Three of one colour leave the bays
  together.`; a win one bay over its par reads `2 stars`, two over `1 star`, and a
  fail with no move left, which no loaded level reaches, `No move is possible.`. The buttons
  and the headings read as the design gives them, and each entry is titled `Example` or
  `Level n`; the rules (`How to play`) read exactly their nine lines, for a player who drags and for
  one who taps (`Copy.RulesLines`, Q211), one of which tells what every other tag means (Q210) and
  one how to mark a cover and what a tap on the ledger does. Along the winning order
  of every shipped level and in the seeded runs, every
  string of the board, the HUD and the end card, found by walking the pictures, is printable
  ASCII and holds none of the banned words (`TextRules`: jam, parking, bus, tray, board and
  block, in any letter case); in the seeded runs, after every tap, the HUD's bays also hold
  what the state's bays hold, its ledger counts the vehicles the engine's rules call covered,
  and each tile lies over exactly its vehicle's footprint;
- the greybox test's own words (`Copy.HomeLine`, `Copy.PackButton`, P12): the home screen's line
  reads `Level 1 of 91`, `Level 12 of 91` and `Level 1234 of 5678`; the line under PLAY reads
  `LEVEL 1`, `LEVEL 7` and `LEVEL 1234`, and the CAMPAIGN ticket counts `0` stars before any win
  and `5` after Level 1's two and Level 3's three (`Copy.PlayLine`, `Copy.StarsWonText`, Q180),
  as `LevelStars.Total` adds them, a worse win of a level keeping its best; the strip of the
  home's level cells slides sideways a cell at a time on a phone and up and down a row of four
  at a time on a larger window, opening three levels before the next one on a phone and a row
  before the next one's on a larger window, never past the last level nor before Level 1, and
  each slot holds the level its step and place give it (`LevelStrip`, Q181); each cell shows the
  next level, a level passed, or a lock for one not reached, none once every level is played
  (`AppScreen.Home.CellOf`), and plays its level when it is the next level's or a passed
  level's, a locked level's never (`AppScreen.Home.Plays`); and the
  owner's pack button `Form: A`, `Form: B` or `Campaign`; the fail survey offers
  every `self_blame` answer once, each with words of its own (`Copy.SurveyAnswers`, P12 item 8);
- the words in every language (P15 item 8): each of the 516 texts keeps the text rules on each of
  its lines, and what is not translated is exactly the list the test holds, so that no new text
  stays English unnoticed; a language orders a sentence and counts in its own way, a text its
  table lacks or whose English has changed since reads English, and a German sharp s stands as two
  letters in capitals (`WordsTests`); each language goes by its tag and by the name its speakers
  give it, and a phone set to `fr-CA` reads French (`LanguageRulesTests`); a table is read back as
  it was written, and a file with a fault, a key twice, other places than its English or another
  number of lines is refused with the fault's path (`WordTableJsonTests`); the made-up longer
  language is made and read as a real one's (`LongerWordsTests`); and in a language whose every
  letter is a wide one, every word on every page the samples show is the language's own, but for
  names, codes and the credits (`WordsOnThePagesTests`);
- the screen flow, the lot's and the dock's geometry, the safe area and the development line
  (`Navigator`, `LotGeometry`, `BayRailGeometry`, `SafeInsets`, `DevFacts`). A navigator made over a catalogue
  that loads starts on the level list, and one over a broken catalogue on the problem screen,
  which no action leaves; `Open` plays
  the entry at its index with a new session, and an index outside the list changes nothing;
  `Next` from the Example plays Level 1, and after the last entry it is None and changes
  nothing; `Again` plays the level once more with a fresh session, at peak 0 with its covers
  back; and `BackToList` shows the list again. The lot follows the design's prototype, whose own
  JavaScript worked out the pinned numbers: for each of the 16 lot sizes, 5x5 to 8x8, in a
  phone's band, a short one and a wide one, the cells are square, touch and are the largest
  that fit with the slab's pad and the pieces' face, the lot is centred across the band, each
  piece's rectangle is its cells inset by the gap, and the gap, nose, depth and pillar round
  half up from the cell, as JavaScript's Math.round does; on the play screen of a 360-unit
  panel the square lots get cells of 66, 55, 47 and 41 units, and the home screen's attract lot
  cells of 59. The dock's wells are square, 6 units apart and up to 50 units, and the PAR flag
  stands after the par's last well; the toast, the fail card and the dim stand where the
  prototype puts them. The design's icons read as path data. On a 1080x2400 screen a safe area 63 pixels up and
  2247 high pads the 360x800 panel 30 units at the top and 21 at the bottom, part of a unit
  takes the whole unit, a safe area past a screen edge pads nothing on that side, and a screen
  with no pixels pads nothing at all. In Level 13 the development line reads, exactly,
  `slot 0012 | par 4 | tr-TR |
  1080x2400 | safe 0 63 1080 2247 | cell 47`, and the culture plate cycles the device's
  culture, tr-TR and sv-SE;
- the game's navigator over the install's save (`Navigator(saves, catalogueOf, owner)`, P12), with a
  save kept in memory, the shipped catalogues and an owner code of the tests' own. Without a
  save it starts on the code screen, which `Open`, `Next`, `Again` and `BackToList` do not leave,
  with no catalogue loaded and no save written; a wrong code (`K7Q2MV`) asks again and keeps
  nothing; a tester's code typed as `k7q2-mu` keeps a save of `K7Q2MU` with Level 1 next, loads form
  B alone and shows its home screen at Level 1 of 91; the owner's code, typed in lower case, keeps
  an owner's save of form A and shows form A's home screen with its LEVELS plate (Q179); and a
  tester's code whose form does not load keeps its save and shows the problem screen. With a
  tester's save at Level 5 it shows form B's home screen at Level 5 at once, where a code changes
  nothing; with a save of a pack the game no longer ships (`greybox-jam-0-b`, Level 40) the tester
  starts again from Level 1 of the shipped pack, kept at once; and with the owner's save of form B
  it shows form B's home screen;
- a tester's play in order: Play opens the save's next level, Level 5, and leaving it goes home,
  where `Open` changes nothing; the home's cells play Level 5 and the passed Level 4, not the
  locked Level 6 (Q181, Q212); until the level is won there is no `Next`, and `Again` starts it
  again with a fresh session, a failed one too (Level 1 after the taps 0, 5, 6, 8 and 3 fill its
  five bays), with no save written; winning it keeps Level 6 in the save at once, after which `Next`
  opens Level 6; and after the last level the save keeps Level 92 next and the home screen has no
  next level, so Play opens nothing, while Level 1's cell still plays it. The owner's wins keep
  their gold and stars in the save but no next level, and a won level plays again; the owner's pack
  switch, through form B and the campaign and back, keeps each pack in the save, while a tester's
  changes nothing; and a switch to a pack that does not load shows the problem screen and leaves the
  pack before in the save, which the next launch opens;
- levels played again (`LevelsPlayedAgainTests`, Q212), a tester's Level 4 from its cell with Level
  5 next: a win that adds no star pays nothing, tells no gold and keeps the save as it was, and its
  Next opens Level 5; one that beats one or two stars with three keeps them and pays 10 or 5 gold
  (Q120, Q125); Level 5 just won plays again for nothing more, Level 6 staying next; Level 5 given
  up and won later pays in full; giving up Level 4 played again keeps the save as it was; and the
  owner's wins pay alike;
- the owner's home screen (`NavigatorOwnerHomeTests`, Q179): its LEVELS plate shows the level list
  and the list's way back shows the home, keeping no save and telling the log nothing; its Play
  opens the first level the owner has not won (Level 3 after wins of 1, 2 and 4); a passed level's
  cell plays that level, which goes back home, and a locked level's plays nothing (Q181); a level
  Play opened goes back home, Next level and Again keeping it so, the save's next level staying 1; a
  level the list opened goes back to the list, even when opened from the home, given up too; a pack
  switch stays on the list, whose way back shows the other pack's home; and neither move applies to
  a tester, a navigator over a catalogue, the code or problem screen, or a screen it does not start
  from;
- the codes (`TesterCode`, `CodeEntry`, `OwnerCode`, P12): a tester's code is six characters of
  a 31-character alphabet of digits and capitals without 0, 1, I, L and O, the last the check
  character: the alphabet's character at the sum, modulo 31, of the first five characters'
  places, each times its position, 1 to 5 (`23456` gives `B`, `K7Q2M` gives `U`), which takes
  five characters of the alphabet and nothing else. Every one-character slip and every swap of
  two different neighbours of `23456B`, `K7Q2MU` and `ZZZZZ` with its check fails to parse, as do
  the empty text, five or seven characters, and a code with 0, O, I, L, `!` or `_` in it; a code
  parses in capitals from any case, with spaces and hyphens around and inside it (`k7q2-mu`
  between spaces, `K7-Q2 MU`), or pasted with an en dash, a no-break hyphen, a no-break space, a
  tab, a line end, a zero-width space or a soft hyphen, but not with a full stop, an underscore
  or a slash inside it; the first character's place picks the form, A when even (`23456B`) and
  B when odd (`K7Q2MU`), for each character of the alphabet; and codes are equal by their text.
  As typed at the first launch, an owner code of the tests' own reads as the owner in any case,
  with spaces and hyphens, and pasted with an en dash, a no-break space and a line end;
  `k7q2-mu` reads as the tester `K7Q2MU` of form B; and the empty text, `K7Q2MV` and the owner
  code less its last character are no code. Against the shipped owner code, `K7Q2MU` stays a
  tester's code and the tests' owner code is no code. `OwnerCode.Sha256Of` gives the known
  digests of the empty text and of `abc`, and an owner code takes only 64 lower-case hex digits;
- a player of the store's version (`NavigatorStorePlayerTests`, P15 item 9): a new one is on the
  home at Level 1 of 1,083 with no code typed and nothing kept yet; giving a level up opens no
  other, and a win opens the next; after the last the save says so; without its desks the game has
  no lives, Insight, stats, shop, Daily Lot or duels, and with them what Level 20 opens is open once
  the player is past it, whatever stars the level with that number has; and the save of version 1
  opens under version 2, is won on there, and goes on under version 3; and a player of the closed
  test at Level 35 plays Level 3, which is open, and has its stars;
- the campaign's save (`CampaignSaveJson`, `CampaignSaves`, P15 item 9): a save of each kind reads
  back as it was written, and texts with a fault name its place; the levels go by their slots, so
  Level 146 is slot 146 where slot 145 is empty. Over the campaign with two updates it never had
  (`UpdatedCampaign`), which drop a slot, change a board and add levels, a save of the first version
  keeps its place, stars, gold and settings, whether the player had the update between or not; a win
  whose slot is gone stays in the save, its stars still counted, and is back with a level there; and
  a player past the last level goes on with the first one added at the end. A save that does not
  read, of another pack or a later version, or that no map carries, is put aside and never written
  over. A phone with the closed test's save goes on at its level number, past the campaign's last
  level at most, with its gold, onboarding and settings and no stars, and that save is read once:
  not again after the campaign's is kept, but for one that does not read (Q235);
- the save (`TestSave`, `TestSaveText`, P12): a tester's save with Level 12 next, 230 test gold, the
  first game over, one free spare, the stars 3, 2, none, 1 and 3 of Levels 1 to 5 and the default
  settings writes exactly the thirteen lines `covered-lot-greybox-save 5`, `tester K7Q2MU`, `pack
  greybox-jam-1-b`, `next 12`, `gold 230`, `first-game completed`, `free-spares 1`, `stars 32013`,
  `slide-by drag`, `motion-speed 100`, `motion phone`, `sound on` and `music on`, each ending with
  LF, and reads back the same, as other settings do in its last five lines (`slide-by tap`,
  `motion-speed 25`, `motion reduced`, `sound off` and `music on`, among them), as an owner's save
  does with `owner A` and `pack greybox-jam-1-a`, `owner B` and `pack greybox-jam-1-b` or `owner
  campaign` and `pack campaign-jam`; a new save has Level 1 of the player's shipped pack next; a
  save of another pack (`pack greybox-jam-0-b`, `next 40`) reads back with that pack and does not
  count the shipped pack's levels, nor does one of form A's pack for a tester of form B; a save
  keeps nothing of what the phone is set to; a save of format 4 keeps its settings and reads with
  both sounds on, its full motion as no choice, and the older formats as Play above says; 74 other
  texts read as no save, among them the lines without the last LF, with more after it or with CRLF
  line ends, a format's header over another format's lines, a code with a wrong check character or
  in lower case, `owner C`, no pack line, a pack id in capitals, the pack line after the next one,
  `next 0`, `next 012`, `next 12345`, `next -1` and an empty `next`, gold with a leading zero, eight
  digits or a sign, three free spares, and a stars line with a 4, a last 0, `00`, no digits, a
  letter, a space, a sign or a CR, and two stars lines; in formats 4 and 5 a slide of `swipe`, `Tap`
  or none, a motion speed of `20`, `155`, `102`, `0100`, `1000`, `-50` or `1.5`, `motion slow`, the
  settings' lines out of order, a CR, and a line more; in format 4 `motion phone`; and in format 5
  `motion Phone`, `sound
  On`, `sound yes`, `sound` with nothing after it, `music low`, and one of the two alone; and saves
  and players, their settings among what they hold, are equal by what they hold;
- the sounds (`SoundFileTests`, `GameSoundsTests`, P15 item 3): the Sounds folder holds the 33
  effects Core names and the music, and nothing else; each effect is a mono recording that begins at
  once, stays clear of full scale and is over when its event is; the lighter a colour is on the
  sheet, the higher its note; each event gives the speaker a sound of its own, a landing its clack
  and its colour's note, and one with several takes all of them in time, never one twice running and
  the same ones in every same play; with the effects off nothing sounds and the music plays on, and
  with the music off the effects sound on; effects turned back on answer with a press; the music is
  low over a lot to play or to watch and full on every other page; and a speaker given later plays
  the music as it should be playing by then, and nothing of what came before;
- the pencil marks (`MarkedColours`, `GameSession.ToggleMark`, `PencilWheelPicture`, P12 item 4),
  on the Example: marks toggle and list in ascending order of the colours' ids, up to colour 15; a
  cover takes the level's colours while it is shown covered in play, and neither an open vehicle
  nor a colour the level lacks (green) takes one; a cover that has left keeps its marks and takes
  no more, and once the level is failed no cover takes one and no wheel opens; a covered tile
  shows its marks' letters (`R B`, and `R B Y` whatever order they were marked in) and no other
  tile any; the ghost of the blue 3 shows the tick when its marks held blue, alone or with red,
  and not otherwise, nor does an open vehicle's ghost; the wheel offers R, B and Y in that order,
  with the cover's marks, and opens on covers alone; a cover Insight has shown is drawn open
  without its marks, which it keeps; marks compare equal by their colours alone; and Again's
  session has no marks;
- the level's Insight (`Navigator.HasInsight`, `CanUseInsight`, `UseInsight`, P12 item 4), over
  form A as the owner plays it: on the Example a try on the open vehicle 0 spends nothing, and the
  Insight on the blue 3 then shows it open in blue, after which no other cover can be shown; Again
  and the Example opened again keep the cover shown, while Level 12, also covered, still has its
  own; Level 1, which has no covers, and the Example once failed have none to use; after the
  owner's switch to form B, the Example, entry 0 of every pack, opens with its Insight unused; and
  a tester on form B's covered Level 13 has none at all;
- the ledger highlight (`LedgerHighlight`, P12 item 4), on the Example: the pills carry the
  colours R, B and Y; blue outlines both covers and yellow none; once Insight has shown the blue
  3, or it has lifted, blue outlines none and red the red 7 alone; with the blue 3 marked red, blue
  outlines the red 7 alone and red both, and with the red 7 marked yellow too, blue none and red
  the blue 3 alone (the rule by pencil marks); and the board marks the tiles the
  highlight gives, and none without one;
- what Core adds for the user's design (`DesignPicturesTests`): the code ticket's six cells show
  the code as the game reads it, the caret under the next, and past six characters the last six
  (`K7Q2MUU` shows `7Q2MUU`); the swatches wear a disc, a bar, a ring, a diamond, a square and a
  plus, red to orange, each shape once; a tag row's parts are a Not tag's words `not ` and its
  colour, an Ahead tag's `same as ahead` or `differs from ahead`, a Touch tag's `touches 0 ` and
  its colour, two tags on a row parted by `, ` (form A's Levels 16, 20 and 30), and on every
  shipped level they read as the row's line; and each Ahead link of the shipped levels carries
  the sign its tag says, the same on Level 16, struck through on Level 20;
- EngineSmokeTest's replay (`EngineSmoke`, P11): the three golden records ship unchanged in
  `Resources/Golden` and each lists the verdict the engine's golden replay tests pin (won in 9
  moves with no spare, twice, and the across-reveal rescue refused at its fifth action with
  `RewindOutOfRange`), with its number of events (15, 19 and 6) and its final state; over the
  shipped files every record replays so and the line reads `EngineSmokeTest: 3 of 3 golden records
  replay as the engine pins them`; and each way a record can fail is its first failure, in the
  order the replay checks: an Example that does not load fails every record, then a missing or
  unreadable record, a record of another pack, level or level text, another verdict, another
  number of events and another final state, each with its own words in the line;
- the par-path replay (`ParPathReplay`, P12's gate): over the shipped files, the 91 listed levels
  of form A and then of form B, each in list order, are won at their par along the par path the
  peak-par search finds, and the line reads `ParPathReplay: 182 of 182 levels won at their par
  along their par paths`; form A's Level 1 is not won along its path cut short of the last exit,
  is won with other than its par against a par one bay lower or higher, and gets no path from a
  search of one node; a form whose levels do not load is named and none of its levels checked; a
  replay of no level does not pass; and the line names each failed level by its form and title,
  in the failure's words;
- the attempt's record a session keeps (`GameSession.Record`, P12 item 8): each vehicle that
  left, as a move, and the Insight, with the play time since the action before, from the play
  clock the session was made with (`IPlayClock`; Core reads no clock, and reads it before the
  engine acts), a clock read earlier counting no time and the next action counting from that
  reading, and a gap over a day recorded as a day (`LongestGapMs`), the most the engine's
  `RecordJson` reads; a bump, an ignored tap or a refused Insight is never recorded and moves no
  time mark; the level is named by its form's pack, its id and the fingerprint of its text, with
  the grades its presentation entry gives (`LevelListing`); a won attempt's record, written and
  read back, is the same record and replays in the engine to the same win, a failed one to the
  same fail with the move that failed it, and one with the Insight between moves replays as
  valid; the Insight a level carries over starts the next attempt's record; the Example makes
  none; the navigator gives each session its play clock, a navigator over a catalogue a stopped
  one; and the session's play time runs while the level is in play and stops at the tap that ends
  it;
- the play data (`Core/Data`, P12 item 8): the consent's answer (`PlayDataConsent`: sending or
  not sending, with the notice's version and the moment, or withdrawn) written as two lines and
  read back strictly, anything else read as no answer; the attempts at each level
  (`AttemptCounts`), from 1 per level, written in the order of the ids and read back strictly; and
  the play log (`PlayLog`) over the shared client's outbox, begun only from the choice to send
  (`PlayLog.Begin`, whose header carries that choice's notice and moment) with its game session
  open from the start, so no event finds no batch: a game session's start once and its end, each
  attempt's `level_start` (its index, plain or clue, its kind, mode, seed and grades) and, at its end,
  `level_end` (its moves, play time and stars), `pencil_marks` (marks placed, one taken off
  still counted), `insight_used` (the player's, not one carried over) and its record; a stall;
  and nothing for the Example;
- what the play log has taken in since the greybox test (P15 item 7): a purchase, with its product
  and its price in dollars, and Remove Ads by an event of its own as well (`PlayLogPurchaseTests`);
  and an exception that nothing caught, by its type and a hash of its trace, with no exception's
  words, once a game session and five at most, and not at all while the outbox is full
  (`PlayLogErrorTests`);
- the play data of a player who shares how they play (P15 item 7): the choice written and read back,
  a stop that a later yes may follow, and a log of events alone under the id of the choice
  (`PlayDataSharingTests`); what the phone notes of it, written and read back strictly
  (`StatisticsBookTests`); the sink to Unity's statistics (`StatisticsSinkTests`), which sends each
  event once, in order and at most 500 at a time, notes the player before the first one leaves, lets
  go of what the statistics can't read, holds one player's play data at a time, and asks for its
  deletion until that is taken in; the form of the events (`StatisticsEventsTests`), with the names
  and types of all of the game's own held against `tools/statistics-events.txt`; and the address,
  and what each status of an answer means (`StatisticsCallTests`);
- the game's two servers: the calls, and that both modules offer the functions they go to, with the
  schedules' triggers and the rules that keep players away from these (`ModuleCallTests`); that the
  players' module is built from the tests' files, under names of its own in all it stores, which its
  indexes, its pool tool and the scripts know (`PlayersModuleTests`); and that each deletes what it
  keeps of a player and leaves what the other does, which has a request for it (`DeleteMyDataTests`,
  `CloudDeletionRequestsTests`);
- the progress on a player's phones (P15 item 7, Q114): the copy's text, written in one form and read
  back strictly (`ProgressCopyJsonTests`); how two copies are joined, over 400 drawn ones the same in
  either order and however often, with nothing lost (`ProgressCopyJoinTests`); their gold
  (`ProgressCopyGoldTests`); a phone's share, which comes to the gold its player sees and at a first
  meeting leaves them no less than either phone showed (`PhoneProgressTests`); the server's two
  functions, its store and its answers (`ProgressCopiesTests`, `CloudProgressCopyStoreTests`,
  `ProgressAnswerJsonTests`); the book of the link (`LinkBookJsonTests`); and two phones of one
  player, with the whole game on each and the module's own code between them
  (`NavigatorProgressTests`): what is won, bought and spent on one is there on the other, also when a
  call or an answer is lost, an older save has come back, or the phone stops at any write of taking a
  copy in;
- the rest of P12's play data in Core: the game-session counts written in their lines and read
  back strictly, anything else read as none (`PlayCountersText`); `PlayData` at a launch, as the
  app goes to the background and back, and over the outbox the files kept, a new game session
  ending the last one in the log at the moment play in it stopped, counts that were lost moved
  past the outbox, and a fail taken for the log only while there is one; the play clock
  (`FrontPlayClock`), which runs from its making while the game is in front, focused and the board
  in view, and counts a steady reading that goes back as no time; stalls (`StallTests`): an
  attempt in play left untouched for more than 20 s of play time, every tap, bump, mark, Insight
  and other touch the view tells counting as a touch, a carried Insight not, a view over the board
  keeping its time out, a level over never stalled, and each idle spell told once; and the fail's
  facts (`FailFactsTests`): a failed attempt kept apart and replayed to the same fail with the
  player's Insight in it, its analysis what the engine finds for the same actions, and the log's
  `fail_detail` at the moment it is given, an attempt's end with no detail of its own, the fail an
  end is at, a concede after it included, and none for another end or for the Example; and the play data's screens' words
  (`PlayDataCopyTests`): the blanks hold `[to be filled]`, named in blanks-tr.md's order with the
  developer's country last; the notice's address opens from the lines that show it once it is
  `https://` in lower case and then printable ASCII with no space, from no other line, and nothing
  opens while it is a blank or any other text; every line keeps the text rules, every answer is
  given under the notice `greybox-1`, and Test data names the tester's code, the owner's as
  `owner`;
- P13's timing run (`FailTimingTests`): the staged positions file reads, all 232 positions (182
  greybox first fails and 50 bench fails), each replaying to a fail; its reader refuses another
  format, an unknown member, a record that does not read, a level whose fingerprint is not the
  record's, an id that is not plain or comes twice, and another rules version; the run times the
  fail screen's two solves and the cause with the ticks given, in a cold pass and a warm one,
  counting the garbage collections in each window; and the report's percentiles, in milliseconds
  rounded up, and its CSV;
- the navigator's attempt log (`IAttemptLog`): it hears each attempt start and how each ends, a
  win, with the gold it paid, or a fail at the tap, a Retry or Restart as `retry`, the level given
  up as `concede`, and the level left for the list, home, the next level, another level or the other
  form as `quit`, each attempt once and after the screen has changed; a session the screen has left
  is no longer logged; a tester's in-order play is logged from level to level;
- the fail offer (P12 item 5): a session goes on from a fail with its one spare or a rewind of 1 to
  its limit, the record keeping each, a rewind taking the line's vehicles back but keeping the
  attempt's peak, so a win after it earns the stars of that peak (Q123), the play time leaving out
  the time on the fail, and each end told again; neither from a level in play or won
  (`SessionContinueTests`); the onboarding's and the offer's choices (`FailChoicesTests`): none
  before Level 5 or on the Example, the free spare on a near miss of Levels 5 to 11 twice and while
  the spare is unused, from Level 12 the one fail offer with the rewind's limit, and no fifth screen
  in a game session; the navigator (`NavigatorFailOfferTests`): a fail's choices once its facts are
  in, and only the free retry when the analysis broke, after both free spares or past the game
  session's four screens; the screen counted, the free spare had and the log told once the card
  shows, and nothing for a fail left before; an option taken only once the card shows, for gold the
  player has (the save keeping the rest) or for an ad within its caps and never in the first game, a
  rewind within the screen's limit, and an attempt that went on failing again to a screen of its
  own; retrying or leaving declining every option and ending the attempt as the fail once, even a
  fail nothing can let go on waiting for that choice, facts that come in after the level was left
  changing nothing, a win paying its gold and ending the first game, and the Example paying nothing;
  the fail screen's facts as the whole analysis finds them, and the cause after the screen beside
  the facts given (`FailFactsTests`); the save's format 5, thirteen lines with the stars of each
  level up to the highest won (`stars 32013`, `stars 2` for Level 1 won alone, or `stars 0` for
  none) and the player's settings, read back the same, as many digits as a level number reaches and
  no more, format 3 read with the default settings, format 2 with no stars and format 1's first game
  over once a level was won, and `TestSave.At`, which only the tests call, keeping the stars while
  the pack stays (`TestSaveTests`); the stars of the levels won, a win earning one to three, equal
  stars hashing alike however many levels are won, and the first level not won, which the owner's
  home plays (`LevelStarsTests`); through the navigator (`NavigatorStarsTests`): a win keeping its
  level's stars in the save at once with its gold, the home screen's cells showing them after a
  relaunch too, a later win with fewer stars keeping the most, a win after a rewind earning the
  stars of the attempt's peak and their gold (Q123), the Example keeping none and the owner's other
  form starting with none; the player's settings (`PlaySettingsTests`, P12 item 11): Drag, 100
  percent and no choice of motion by default, the motion as the phone is set until the player
  chooses one, a motion speed of 25 to 150 percent in steps of 5 and no other, with its factor,
  Faster and Slower stepping by 5 and stopping at the ends, and settings equal by what they hold;
  through the navigator (`NavigatorSettingsTests`): a new player's first save keeping the defaults,
  a launch taking the save's settings and writing nothing, a change kept in the save at once with
  the screen unchanged, later saves, starting over and switching forms keeping it, a change on the
  code screen going into the first save, the phone's motion counting until the player chooses and
  going into no save, and a navigator over a catalogue keeping it in memory; and the log
  (`PlayLogOfferTests`): `offer_shown` and `offer_result` for each paid option with their prices in
  test gold, the screen counted in the game session, `ad_rewarded` with its caps, `gold_change`,
  `session_end`'s gold added up from its batch, `level_end`'s gold and spare, and `self_blame` with
  the survey's rate;
- whose fault a fail was (P12 item 8), through the navigator (`NavigatorSurveyTests`): asked once
  the card of a level's fail has shown, of a player whose play is logged, never at the Example or
  before the card; the first answer kept, and told at the survey's rate, every fail in the greybox,
  after the choice's own events: after the offer's result for a paid option, which an ad's reward
  comes before, as the attempt goes on for the free spare, after the attempt's end and before the
  retry's start for a retry, and for leaving; never for a concede; a skip (Q98) ending the survey
  with nothing told from the card on but the choice's own events, whatever the choice; a fail asked
  once, an answer after a skip not kept nor a skip after an answer, and a skip while no survey asks
  keeping nothing; a second fail of the attempt asking again, after a skip as after an answer; a
  player of the store's version asked only after the fails that the survey's desk draws, and with
  the day's question left to them while they do not share (Q121); that desk (`SurveyDeskTests`):
  about one fail in ten, none before Level 12, once a UTC day over a new start of the game too, and
  its book read back and refused (`SurveyBookJsonTests`); the offer book over the keeper's play data
  (`KeptOfferBookTests`): play logged only for a player who chose to send, and the answer settling
  what was logged before it, then logging `self_blame`;
- giving a level up (P12 item 6): a session given up in play or on its fail ends there, once,
  its play time stopping at the concede and leaving out its time on the fail, and takes no tap,
  mark, Insight, spare or rewind after it; a won level cannot be given up (`SessionConcedeTests`);
  a fail given up keeps its fail's facts, a concede in play has none (`FailFactsTests`); the
  navigator (`NavigatorConcedeTests`): a tester's next level opening as on a win, saved at once,
  with no gold and the first game going on, the test over after the last level, the owner back
  on the list with nothing kept, a fail screen's options declined and its free spare kept had,
  facts that come in after the concede changing nothing, and whether giving up opens the next
  level, which the leave card tells; and a retry after the spare starting afresh with the
  level's own bays and the gold still spent (`NavigatorFailOfferTests`);
- the development runs a launch names (`DevRuns`): `par-paths`, `captures`, `ticket-captures`,
  `league-captures`, `duel-captures`, `shop-captures`, `meta-captures`, `store-captures` and
  `fail-timings` under the key `covered-lot-run`, and no run for any other name; on a command line,
  the argument after the first `-covered-lot-run`, and none when nothing follows it or the flag is
  missing;
- the closed sets Core switches over or makes, pinned case by case: the values of the engine's
  `LotTextProblem`, `LoadProblem`, `FailKind`, `InvalidReason`, `Facing`, `AheadRelation` and
  `DeductionRung`, the cases of its `LotTextResult`, `LoadResult`, `PresentationReadResult`,
  `PeakParResult`, `StepResult<ExitRejection>`, `ExitRejection`, `Blocker`, `Outcome`,
  `PuzzleEvent`, `LotClue` and `FailCause`, and Core's own variant classes, `CatalogueProblem` with
  `AnotherPack`, `AppScreen` with `FirstLaunch` and `Home`, `CodeEntry` and `TestPlayer` among them,
  and its `TileMark`, `Swatch`, `DevCulture`, `SmokeFailure`, `DevRun`, `ParPathFailure`,
  `TestForm`, `SlideBy` and `Motion` enums (not `IgnoredTap` or `StarRating`), `TestForm` with exactly A and B, whose pack
  ids `TestForms.PackOf` gives as `greybox-jam-1-a` and `greybox-jam-1-b`, throwing for any other
  value;
- the compiled Core: no catch block at all, no `System.Random` or `UnityEngine.Random`, no
  async, no static field that can be reassigned, and no reference beyond what its asmdef
  gives it in Unity;
- the compiled Core against the engine's Unity-bound API policy, ported with the engine's
  policy-gaps rules: no floating point, nothing the policy refuses, and no null provider or
  culture and no `StringComparison` but a constant `Ordinal` or `OrdinalIgnoreCase` that its IL
  walk can see at the call. The self-tests plant a use of every ban, of every gap
  the policy used to let through and a break of every member limit, and show each reported;
  the clean samples and their near misses pass; and each known gap the policy's remarks list
  still passes both policies, so a change that closes one shows;
- that no Core source holds the word `unchecked`, so the integer arithmetic it writes stays
  overflow-checked; and that the compiled Core holds overflow-checked arithmetic (`add.ovf`
  and the like, not counting the `mul.ovf.un` the compiler writes for a `stackalloc`'s size in
  any context) while no Core source holds the word `checked`, so none opens a checked context
  of its own, which shows that the build checked overflow;
- that no Core source names a culture-sensitive `StringComparison` value, which the policy now
  refuses in the compiled Core as well;
- the game's three asmdefs and the three test asmdefs, property by property, no other asmdef
  under `Assets/CoveredLot` or `Assets/Tests`, no C# source under `Assets` outside the folders
  of those six and of the shared client package's two staged asmdefs, no asmref anywhere under
  `Assets`, nothing in `Packages` but the manifest and
  its lock file, no DLL under `Assets` but the three engine DLLs, the `csc.rsp` rules, and that
  Unity and .NET compile the same files into Core; a file's extension counts in any letter
  case, as MSBuild on Windows compiles `Copy.CS` too;
- the rules UnityChecks applies to Unity's builds: the Client's own rules, each planted use
  reported and the clean sample passing, and the report and log rules, each kind of bad
  report or log refused and the good ones passing (`dotnet/Shared/Samples`); and the content
  check of a build's PDB, on the PDB of the .NET build of Core, which records exactly the Core
  sources, with a source added, deleted or edited, or a PDB the DLL does not name, refused;
- the member bans' one reviewed exemption (`ReviewedExemptions`): the two methods of the
  development culture button that read the current culture, and nothing else;
- the Unity project's files: the editor version, the Input System as the only input handling, the
  Android minimum API level 25, which Unity's own API cannot show below that floor, the audio's
  shortest buffer and other apps' sound left alone, the domain reload on entering Play mode, the
  engine DLLs' import settings, the URP asset saved in the pinned URP's form, the package manifest,
  and that every `Assets/` path a project setting names exists;
- what the public repository must not hold: a Unity Cloud link to any project but
  CoveredLot, or one whose organisation id is not a random UUID, since a slug can carry a
  person's name (Q171); a keystore of its own; a package policy other than the reviewed
  default; or a drive-letter path, network share or user folder in a text file under
  `Assets/`, `Packages/` or `ProjectSettings/` (`MachinePathsTests` proves the two path
  patterns);
- the fonts' licence (`FontLicenceTests`): every font under `Assets/` is a cut of Archivo, and
  the build carries the OFL text, `Assets/StreamingAssets/Licences/Archivo-OFL.txt`, byte for
  byte the one beside the fonts, which names Archivo's authors;
- `Assets/Generated` against its checksums and record, and every shipped level text.

The script fails if either run fails, runs no test or skips one, and writes TRX results to
`artifacts/local/dotnet/<culture>/`. To run the tests by hand, run
`dotnet test CoveredLot.Core.Tests -c Release` from `dotnet/`, or the same with
`CoveredLot.Online.Tests`, so that its `global.json` picks the SDK, with `PUZZLE_TEST_CULTURE` set
to `tr-TR` or `sv-SE`; without it the run fails, as the culture guard fails and names the variable.

## Unity tests

`Assets/Tests` holds three assemblies that Unity builds only with the tests: `Support`, with
`[HostileCulture]`, `TestCulture`, the culture guard that both test assemblies run and
`ShownElements`, which reads what a screen shows, then `EditMode` and `PlayMode`. Every fixture runs
under `[HostileCulture]`: before each test's set-up it applies the culture `PUZZLE_TEST_CULTURE`
names, tr-TR or sv-SE, to the current, UI and default-thread cultures, and after the teardown it
puts back each culture it found. When the variable is unset or names another culture, every test
fails and names it. Under sv-SE the EditMode tests that look at each page in every window have the
game speak the made-up longer language ("The languages", above), under tr-TR English. The EditMode
tests check:

- the culture guard: the tests run under the culture the variable names, which the guard
  reads itself and writes into the report, and that culture breaks at least one invariant
  assumption inside Unity's runtime (there, sv-SE differs only by its decimal comma and its
  no-break-space digit groups);
- `[HostileCulture]` itself, driven on a fresh instance: it applies the culture to all four
  and puts back each of the four it found;
- Core's level catalogue and play session inside Unity: fed the texts Resources holds by the
  Client's host, `ResourcesLevelTexts`, form A's catalogue loads the Example first with par 3,
  then the 91 levels form A's `presentation.json` lists as Level 1 to 91, each with the slot and
  par that file gives; each
  level it loaded writes back to its asset text, and each listed level has its presentation
  fingerprint; a level text that Resources lacks gives its development line; and on the
  catalogue's Example, `GameSession` gives the known answers the .NET tests pin: a new session
  shows vehicles 3 and 7 covered with a peak of 0 and no tap yet, tapping vehicle 5 first bumps
  it into vehicle 4 and leaves the state, the covers shown, the peak and the outcome as they
  were, the taps 0,3,4 reach a peak of 3 and leave every bay empty, the taps 0,3,4,2,8,5,1,6,7
  win with a peak of 3 for three stars, and the taps 0,3,1,8 fill the bays and fail; after the
  win and after the fail, a tap is ignored as the level is over and leaves the state, the peak
  and the outcome as they were;
- the settings that Unity reads through its own APIs: Auto Rotation with all four orientations
  allowed and the user's rotation lock followed (Q176), the main manifest template's activity
  against its Java source and that source built for Android, the product name
  `Covered Lot`, which is also the title the game shows, the Android application id
  (`com.saturnwave.deduce.dev`), IL2CPP,
  ARM64 only, API level 25 (Unity reads a lower saved level as 25, so the .NET checks pin the
  saved value), the Game category, .NET Standard 2.1, minimal stripping, editor 6000.3.29f1,
  and Main as the only scene in the build;
- the app icon (`AppIconTests`, Q177): L3's files at every size of the adaptive, round and legacy
  icons, each imported as it is, no other file in the icon folder, and Android 13's icons naming
  Unity's two layers as Unity's own template does;
- that every fixture of the test assemblies carries `[HostileCulture]`;
- EngineSmokeTest: the engine's golden records, read through the Client's hosts from Resources as
  a development build reads them at start, each replay to the verdict, the number of events and
  the final state the engine pins, and the line reads `EngineSmokeTest: 3 of 3 golden records
  replay as the engine pins them`;
- the play data on the phone (`PlayDataKeeperTests`, P12 item 8), in a folder of each test's own, on
  clocks the tests set and with a sink that writes down what it is given: before the player chooses
  to send, only the counts are kept; once the player sends and the save names who plays, the
  outbox's file holds each attempt's events and record at once; going to the background sends every
  pending batch, and a return after half an hour ends the session; a write not done keeps its batch
  for the next time; at most twenty writes start on a UTC day; a stall is logged once for each idle
  spell, on a play clock that stands still in the background; a fail whose card never showed its
  facts is logged once its analysis is done, its `fail_detail` before its end, and an attempt
  started, the app going to the background, or the answer to whose fault it was (item 8), while the
  analysis runs waits for it; an analysis that threw rethrows at the next frame, its detail
  unlogged, and play goes on; a fail whose card shows has its cause worked out beside the fail
  screen's facts while the player chooses and its detail logged at the fail, at the card's moment,
  its end behind it, also when the level is given up on the card (item 6); a fail the spare lets go
  on keeps its detail, as an app stopped then would; and each fail of an attempt that went on after
  a rewind has its own, a second card waiting for the first fail's analysis (item 5); an outbox file that cannot be read is never
  written over; the counts outlive the app; choosing to send during a run begins the log at once;
  withdrawal deletes the play data on the phone and asks the sink to delete everything, once no
  write is out and again at each launch while it is owed, and is final; and the sink tied to no
  destination keeps each batch under its key, a later write in place of the earlier;
- the play data of a player who shares it (`SharedPlayDataTests`, P15 item 7), over statistics that
  write down what they are sent: nothing goes before the yes; from then on it goes at once, as an
  attempt starts and, after a time without a connection, at the next launch, each event once; an
  exception that comes back every frame goes once too, and one from right before the background goes
  with it, each with the time it came up; a no deletes it on the phone and asks the statistics to
  delete theirs, and nothing goes after; a later yes goes under another id, once the first one's
  play data is deleted; and what nobody shares any more is deleted there even when the phone has
  lost the answer;
- the fail offer on the play screen (`FailOfferScreenTests`, P12 item 5): a plate for the spare and
  for the ad, the rewind's caption and a plate for each length, and the player's gold; a plate the
  gold does not pay for dimmed and taking no press; the spare closing the card with one more bay, a
  rewind's length taking that many vehicles back, the ad granting once it has played and is closed;
  the card waiting for the fail's facts, a broken analysis showing it with the free retry alone,
  and an option taken as the card comes in leaving no dim over the level; and no offer on the
  Example's fail; the leave card (`LeaveCardScreenTests`, P12 item 6): its heading, the line
  on a tester's next level, the last level's own, its plates inside a phone's panel, GIVE UP
  taking a tester home to the next level, saved, and the owner to the list, BACK returning to the
  level or to its fail card, also after a fail that played out, or whose choices came in, under
  the card, with no flash of the level undimmed, HOME leaving the level as it stands, the dim
  taking the top bar's presses and the play clock standing still while it shows, to run again
  once GIVE UP or LEVELS has closed it, an open mark sheet closing and a press another finger
  holds let go as it comes, none over a level won or while the ad plays, and Home showing it
  again once the ad has played, Restart and Rules doing nothing while it plays; the fail survey
  (`SurveyScreenTests`, P12 item 8): RETRY, the spare, a rewind's length and the leave card's LEVELS
  bringing its card in the fail card's place, inside a phone's panel, its SKIP under the answers and
  smaller than them, the answer told after the choice's own events and the choice made, and LEVELS
  leaving with the fail card hidden; SKIP (Q98) making the choice, RETRY, the spare, the ad's spare,
  LEVELS or the free spare, with nothing told from the card on but the choice's own events and the
  fail asked no more while the ad plays; the dim taking the top bar's presses while it asks and
  staying under it when RETRY is pressed as the fail card comes in; a second plate let go in the
  first one's frame, while the survey asks or the ad plays, making no choice, nor an answer let go
  in the frame SKIP closed the survey; and GIVE UP, the top bar's Restart and a player whose play
  data is not logged asking nothing; the game's fail analyst
  (`FailAnalystOnAWorkerTests`): the facts handed back at a frame after they are done, never in
  the call that asked, and a broken analysis handing back none, then rethrowing its exception
  once;
- the debug overlay (`DevOverlayScreenTests`, P12 item 10), in a development build: a level's line
  above the development line, inside a phone's panel, the development line keeping the list's
  place at the foot, and none on the list; a fail's reading coming in once the worker is done, as
  the engine reads it, and going with the fail on RETRY, the reader telling both changes itself; a
  reading done after its fail has gone leaving the next fail's reading; a broken reading showing
  nothing and rethrowing its exception once, before the overlay is written again; a fail with no
  attempt to read rethrowing why; and the captures run's screens and a release build making no
  overlay line;
- the release build's request (`ReleaseRequestTests`, P12 item 9): the bundle's path, the
  version's name and code and whom the bundle is for (`-bundleFor play` or `check`) that
  `tools/build-release.sh` passes to the editor, and no key or password; a path that is no
  `.aab`, a version name or code out of form, a bundle for neither, or one missing is a problem;
  and a bundle for Play is refused while a text blank is unfilled, naming each, as the shipped
  texts' four are, or while it is to hold Google Play's billing without its key or Google's ads
  without the game's own ids, while a check is made;
- the play data's screens (`PlayDataViewTests`), over a consent the tests keep: with no answer kept,
  the consent screen covers the owner's home and a tester's (Q179), with its text and its two
  answers of the same tone and no Back; each answer goes to the play data, and the screen under it
  shows, and the code screen's START takes a new tester to it; Test data opens from the settings,
  which the list's and the home's plates open (Q170), and its Back returns to them: while the game
  sends, its withdrawal asks once, Cancel goes back, Back closes the confirmation and Test data
  opens again on its text, and Stop and delete withdraws and tells what follows; while it does not
  send, it offers nothing to withdraw; once withdrawn, it tells what followed; without play data
  neither screen nor plate shows, on the list or in the settings; and while the notice's address is
  a blank no card of the text takes a press, where a card whose line links to an address opens it
  when pressed, answering nothing, and the card above it takes no press;
- the settings (`SettingsViewTests`), over a save the tests keep: a launch applies the save's
  settings to the play screen and to the level's and the home screen's demo clocks; SETTINGS on the
  owner's list, which their home's LEVELS shows, shows them, the picked choices cream with a tick,
  and Back returns to the list, as SETTINGS on a tester's home shows them under the tag
  `TESTER K7Q2MU` and `FORM B` and Back returns home (Q170), while the owner's show no tag; with the
  play data, TEST DATA under them opens Test data, whose Back returns to them; each press changes
  its setting at once, which the save keeps and the play screen and the clocks take; at 25 and at
  150 percent the step that can go no further is faded, and a press on it or on a picked choice
  keeps nothing; every plate and the speed lie whole inside the column, a row apart, each as wide as
  its words need, in a release and in a development build, and so do a tester's tag over them and
  TEST DATA under them; on a display 360 x 373 units the settings scroll to TEST DATA, which then
  takes a press, with Back in view; the play screen offers no way to the settings; and settings
  a script changes before a fresh install's code, as the bot does as a leg begins, reach the play
  screen and the clocks at once, and the first save keeps them; on a phone without animations REDUCE
  MOTION shows ON and the clocks follow, with nothing kept, until the player turns it off, whatever
  the phone is set to then;
- the settings' foot (`SettingsFootTests`), over `AccountSamples`: its words, and for a player with
  nothing online no deletion and no code; PRIVACY POLICY opens its address; HELP opens the rules and
  CREDITS the credits, whose plate and Android's Back lead to the settings again; the slip asks
  before the servers are asked, KEEP IT puts it away, and once DELETE IT is pressed neither KEEP IT
  nor Back does anything until the answer comes, while the plate says ONE MOMENT after a while; once
  all is gone the foot has no code and no deletion any more; without an answer TRY AGAIN asks again
  and Back puts the slip away; the foot, each slip, a plate that waits and the credits lie whole in
  every window and on a phone with bars at both ends, no plate on the words of its ticket and the
  credits' lot on none; and an inner screen's fold runs along a tear line of the credits;
- reduced motion (`ReducedMotionTests`), each time beside full motion, where the same thing travels:
  a page only fades in and the one before it out, a toast shows as long as ever and fades where it
  stands, the fail card, the win card and the mark sheet fade in their places, the stars of a win
  come one after another at the design's pace, the star a level costs and its lot do not swing or
  shake, the pieces of a level fade in where they stand, a tapped piece and a struck one stay in
  their places, and the home's demo keeps its pace; and the clock (`MotionClockTests`): a motion
  that repeats plays until it is stopped, without keeping the clock from being idle, and rests with
  reduced motion, which cuts no pause short;
- the sounds (`SoundScreensTests`), in the same kind of panel with a speaker that writes down what
  it is given: a covered piece sounds its slide armed, its tarp, its colour, its way out and its
  landing, and with reduced motion, when nothing slides or flaps, neither slide nor tarp; a won
  level sounds a rise for each three, then the win and its stars, and a lost one its end once; a
  slide ticks as it arms and not as it goes back, and a blocked piece knocks; a mark sounds as it is
  put on and taken off, with no click of its plate beside it, and Insight the look under a tarp; a
  press on a plate and on printed paper clicks, and on a dull plate it does not; SOUND and MUSIC
  silence each its own, and the effects answer as they come back; the music plays on the pages and
  steps back over a lot; the home's demo lot plays in silence, and a watched try sounds its pieces;
- the phone's speaker (`PhoneSpeakerTests`), with the ears shut, so that a test run is not heard:
  every effect lies ready in memory, and the music is read as it plays; the music comes up by and
  by, steps back over a lot and falls silent, stays silent under another app's and comes back after
  it, fades without the focus, and stops at once in the background, to come back from silence;
- the stall clock's hooks (`StallHooksTests`), on a play clock the tests set: a touch the play
  screen tells (Mark switched on, a press on a piece that sends nothing out) touches the session in
  play; the Rules view over a level in play holds the play clock while it is open and touches the
  session as it opens, its closing's touch landing on the same play time; the rules opened from the
  list hold nothing;
- P13's timing run in Unity's runtime (`FailTimingRunTests`): the 232 staged fail positions read
  from Resources with the shipped forms' level texts, every one timed and none failing to fail,
  and a CSV row for each under a header; the times are the editor's, and the reference phone gives
  P13's once a development build runs it there;
- the par-path replay in the editor: every listed level of both forms, read through the Client's
  level host from Resources as a development build reads it, is won at its par along its par path
  on Unity's runtime, and the line reads `ParPathReplay: 182 of 182 levels won at their par along
  their par paths`;
- the play screen in the user's design, driven as a player drives it, in a panel of the UI Test
  Framework that no window shows, 360 x 800 units (the design's phone) with the game's own theme
  (Unity's default runtime theme, then `CoveredLot.uss`; each EditMode fixture that shows screens
  loads it through `GameTheme`), over form A's catalogue as `ResourcesLevelTexts` loads it, with the
  Example open. `DesignDriver` slides a piece out toward its nose (`LotScene.ScriptSlide`), taps or
  holds it, clicks a plate, and lets every motion of the screen host's clocks play out before a
  test reads the screen: the Example opens with its nine pieces, 3 and 7 under tarps, its plate
  `EXAMPLE`, `MOST BAYS USED 0` and `PAR 3`, `4 BAYS FREE`, the ledger's counts 1, 1 and 0, the tag
  row `not R` and cells of 55 units, its pieces dropping in from the top left a few frames after it
  opens; a new safe
  area lays the lot out again with smaller cells and the ledger highlight kept; a tap on piece 5 rings piece 4 as its blocker and toasts
  `Something is in its way.` until the next slide; a tap on a piece that could leave toasts `Drag it
  out the way its nose points.` and leaves it in the lot, while with the Tap setting a tap sends it
  out; the slides 0 and 3 toast `Cover lifted: blue.`, and 4 then `Three blue cleared.`, freeing the
  bays; the winning line slides up the win card with `CLEARED!`, `3 stars`, `Most bays used: 3 (par
  3)`, NEXT LEVEL and PLAY AGAIN, and NEXT LEVEL opens Level 1, a plain level of five bays with no
  ledger, tags, Insight, Mark or ghost; the failing line 0, 3, 1, 8 dims the screen and drops the
  fail card, `All bays are full.`, `Three of one colour leave the bays together.`, RETRY and LEVELS,
  and RETRY plays the Example again with every piece back under its tarp and its bays and free line
  emptied, while LEVELS returns to the list; on a panel 772 units wide the fail dim covers the
  whole width; in a catalogue of the Example alone the win card's first plate reads LEVELS, with no
  arrow, and leaves to the list; Rules and Back bring the level back as it was; the bump's ring
  stands round the blocker, piece 4, and the Example's pillar stands centred in its cell; once
  the tagged 3 has left, its ghost wears the badge 1 and the tags still read `not R`; form A's
  Levels 16 and 20 draw their Ahead link between the cells' centres, with the equals sign, struck
  through on Level 20; the yellow pill, at none, outlines no tarp and dims both; a long press on
  a tarp opens the mark sheet for its cells (C3 to C4), whose
  colours mark it, and DONE closes it, a long press that drifts 4 units first leaves the tarp at
  rest, and one on a piece without a tarp opens nothing; a tarp whose marks held its colour leaves a
  ghost with the tick, one whose marks missed none; Mark turns
  a tap on a tarp into its sheet; the owner's Insight picks a tarp, which then shows its colour, and
  is spent, while CANCEL, or Restart, stops its picking and leaves it unspent; a ledger pill outlines
  the tarps that could be its colour by their marks, dimming the others, a second tap clears it,
  Rules and Back keep it and Restart clears it; the development line names the Example, its par
  and its cell; and, ahead of the fade, the floor's veil paints its picture of the lot's top a band
  of whole rows a frame, byte for byte the picture painted at once, which the fail's fade then draws
  and RETRY keeps, while a fade that comes before the picture is whole finishes it as it first
  draws; the veil paints it again when it comes back to its panel, for a lot of another size over
  the same pixels, and for the same pixels with their corners elsewhere on the stage, but none
  while the play screen is hidden or grows in: it keeps its picture over the rules and Back, and
  paints it for the screen at rest once the screen is back from rules opened as the level is laid
  out, when the Example opens from the list, and after RETRY following a fail's rules and Back;
- the pencil marks (`PencilMarkScreenTests`), on the Example: the sheet offers exactly R, B and
  Y, none marked; a colour pressed marks the tarp, whose tape on the lot shows it, and pressed
  again takes it off; a tap on the blocked tarp 7 bumps it and opens no sheet; a press that slips
  off a tarp and back, through the panel's pointer events, opens nothing and taps nothing; and
  Restart closes an open sheet;
- the owner's Insight (`InsightScreenTests`), on the Example: while it picks, a press on an open
  piece does nothing; a peek leaves the other tarp covered; the level's Insight carries over
  Restart, the tarp still in its colour and the booster spent; and a tarp seen through the carried
  Insight still comes off its piece with its toast, and the ledger highlight dims it as after the
  peek;
- the player's Insight (`InsightCardTests`), over `InsightSamples`: the card that teaches it lies
  whole in every window, clear of the fold and of INSIGHT, which is lit exactly over the screen's
  own; it comes to rest at other pixel densities; TRY IT and the lit INSIGHT go on to picking a
  cover, NOT NOW and Android's Back put the card away for good; it waits until the lot lies still
  and nothing is open over it, and the board counts as covered while it shows; a greyed INSIGHT says
  why and lifts nothing; and a win's card has its ticket, with the charge, with the gold alone, or
  none;
- the card for a new kind of tag (`NewTagCardTests`), over `NewTagSamples`: it lies whole in every
  window, its words clear of its small lot and its plate, and its parts lie where they are drawn; it
  says what the lot's own tag says; the tag's row alone stays lit, on a square or a wide window, and
  what the card covers only in part comes back once it has been read; GOT IT and Android's Back put
  it away for good, and the book has its kind; each new kind on a lot has its card in turn, with
  Insight's after them; it waits while something is open over the lot, ends a press held there, and
  the board counts as covered while it shows; and it is laid out anew when the window turns, and
  comes to rest at other pixel densities;
- the play screen's touches (`PlayTouchTests`): taps, a long press and a slide through the panel's
  own pointer events; a cancelled press sends its piece back unsent, even once armed, while another
  pointer's cancel leaves the press going; every press on a piece in play is told once as a touch
  (`PlayView.PlayTouched`, which the stall clock's hooks take), whatever it does, and so are Mark
  and Insight's picking switched, a ledger pill, the sheet opened and closed with Done, none once
  the level is lost; and the top bar's Rules plate shows the rules, the host telling the level
  covered, then uncovered by Back (`ScreenHost.PlayCovered`), and lets go of a press or a slide
  another finger holds, which then opens no mark sheet and makes no move;
- the drawing kit (`DrawingTests`): the ink names each colour a sheet lacks and stays unresolved
  until none is missing; and a path's arc is drawn only when it is circular and unturned;
- the screens around it, in the same kind of panel: the owner's list, built from the design's parts,
  shows COVERED LOT, the culture plate and a cell for each entry, the Example's two wide; an owner's
  switches show whole on a phone, each as wide as its words need, a development build's wrapping
  SETTINGS under FORM and CULTURE, a release build's keeping one line; a tester's home bar holds
  SETTINGS and Rules, whole at 360 units, and neither the tester's tag nor TEST DATA (Q170); the
  owner's home bar holds LEVELS at its left, whole and as high as SETTINGS and Rules, and LEVELS
  shows the list, whose way back, left of the title, shows the home again, keeping no save (Q179);
  Level 1's cell opens slot 0, which the development line names; Home on the top bar returns to the
  list, and the Example opened again after a bump shows no blocker ring; Rules on the list shows the
  nine cards and Back returns to the list; the rules tell a player who set Slide by to a tap to tap a
  piece, and to drag it once that is set back (Q211); on a display 360 x 373 units, as short as a
  folding phone's inner screen held sideways, the cards scroll with Back in view; a catalogue that
  did not load shows the problem screen with a development line for each problem; a release build
  shows no development line, culture plate or problem line; the culture plate steps through tr-TR,
  sv-SE and the device's culture, the development line names each, and putting the cultures back
  restores each of four different ones to its own place; while the list fades out under a level it
  has opened it takes no touch; the rules opened from the list tell no level covered; and the
  screens read every colour of their ink from the game's sheet;
- a release build's start (`StoreStartTests`, P15 item 9), over a folder of the test's own: the
  campaign's home at Level 1, with no consent answered in the player's name and no save written yet;
  over the file that release 0.1.0 wrote, at its level with its gold and settings, and so at the
  next start, that file gone; a setting changed is there at the next start; past Level 20 there are
  still no lives, Insight, stats, shop, Daily Lot or duels; and of six saves that do not read, each
  is put aside under a name of its own, the sixth in the fifth's place;
- the first launch (P12), in the same kind of panel, with the screens of a release build over a save
  kept in memory (`MemorySaves`, which the EditMode tests share), the forms' catalogues as
  `ResourcesLevelTexts` loads them and an owner code of the test's own: without a save the code
  screen shows, titled COVERED LOT, without the wrong-code line; its six cells show what is typed,
  in capitals and without its dash; `K7Q2MV` and START keep the code screen, show `That is not a
  tester code. Check it and try again.` and write no save, and an edit takes that line away;
  `K7Q2MUU`, a key pressed twice, shows `7Q2MUU` in the cells and START finds no code, and the first
  Backspace brings `K7Q2MU` back; and `k7q2-mu` and START write one save, `covered-lot-greybox-save
  5`, `tester K7Q2MU`, `pack greybox-jam-1-b`, `next 1`, `gold 0`, `first-game in-progress`,
  `free-spares 0`, `stars 0`, `slide-by drag`, `motion-speed 100`, `motion phone`, `sound on` and
  `music on`, and show the home screen, with `LEVELS` and `LEVEL 1 OF 91`, form B's 91 levels; the
  owner's code, typed in lower case, writes the same save for `owner A` and `pack greybox-jam-1-a`
  and shows their home screen at form A's Level 1, whose LEVELS plate shows the level list (Q179);
- the save file (`FileTestSaves`), in a folder of the test's own: it gives no save before one is
  written, reads back the save it wrote and then the one that replaced it, holds that save's text
  in UTF-8 without a byte-order mark, and leaves no other file in the folder; a file that does
  not read as a save gives no save and a warning, one held shut by another stream gives no save
  and an error, and a save written to a folder that does not exist is logged as an error, and
  the folder is not made;
- a tester's screens (P12), in the same kind of panel, over a tester's save of `K7Q2MU`, whose form
  is B: the home screen's attract lot plays, pieces leaving it within five seconds, and paints no
  picture of its floor's veil ahead of a fade, as it only wins; at a launch onto the home screen its
  first cycle plays the lot once; at Level 5 the home screen shows `LEVELS` and `LEVEL 5 OF 91`, the
  cells 2 to 5, all of which a press reaches and of which 5 is the cream one, `LEVEL 5` under PLAY
  and no CAMPAIGN ticket, and PLAY opens Level 5 with Home, Rules and Restart on its top bar; a save
  keeping Level 4's two stars shows them in its cell from the launch, and Level 5 won at its par
  shows its three once home (P12 item 5); Level 5 won along the par search's winning order shows the
  win card with NEXT LEVEL and PLAY AGAIN, PLAY AGAIN plays Level 5 again with no card, and NEXT
  LEVEL after its second win opens Level 6 (Q212); on Level 1 the slides 0, 5, 6, 8 and 3 fill its
  five bays and show the fail card with RETRY and HOME, the top bar keeping Restart, RETRY plays
  Level 1 again with no card, and HOME returns home; the last level won shows HOME, with no arrow,
  and PLAY AGAIN; HOME leaves to the home screen, and on a wide window, as PlayMode's editor window
  is, to design C's menu with the note in the place of the ticket and
  PLAY (Q180); a covered level shows a tester Mark and leaves Insight's place empty; past the last
  level the home screen shows `You have played every level. Thank you for testing!` and
  `ALL 91 PLAYED`, without PLAY; and over the owner's save of form A the list their home's LEVELS
  shows has the form plate `FORM: A`, which switches to `FORM: B` and writes one save;
- the screens on the windows of Q173's designs (`ScreenFormsTests`, Q174), each at the pixels per
  unit of a device that shows it: Levels 76 and 83 open with the cells the designs measured, and
  the home's attract lot takes cells of 59, 56 and 63 on the cover screen, the split and a tablet
  upright, 90 and 101 on the inner screen upright and sideways, and 124 on a tablet sideways; on
  the inner screen design C's menu ends short of the fold's band upright and, sideways, its title,
  ticket and PLAY end over the band and its level cells start under it, with no plate on the band
  either way; its strip shows Levels 1 to 12 there and 1 to 16 on a tablet sideways at Level 5, the
  fifth cell cream; the CAMPAIGN ticket reads `5` and the nine stars of Levels 1 to 4 over a PLAY
  that reads PLAY alone; the bar runs across the inner screen and tops the menu on a tablet
  sideways; opening and closing the phone lays the home out again with four, twelve and four cells;
  past the last level the menu shows the note in the ticket's place and the last twelve levels, none
  cream, and on a tablet sideways and in PlayMode's editor window the last sixteen, its layout
  settled; and the owner's home bar holds LEVELS, SETTINGS and Rules whole and apart on every
  window, off the fold (Q179, Q180);
- the home's strip under a finger (`HomeStripTests`, Q181), a tester's with Level 5 next: on the
  cover screen a slide of 2.3 cells to the left moves it from Levels 2 to 5 to Levels 4 to 7, at
  rest on whole cells, Levels 6 and 7 locked; a flick of 90 units carries it at least three cells
  on, where a slow slide of the same length moves it one; past Level 1 it gives less than the finger
  and springs back once let go; a touch while it settles holds it and plays nothing; a slide that
  starts on the next level's cell plays nothing, and a tap on that cell then plays Level 5; a tap on
  the locked Level 6's cell plays nothing, and one on the passed Level 4's plays Level 4 (Q212); on
  the inner screen a sideways slide leaves Levels 1 to 12, and a slide of 1.4 rows up shows Levels 5
  to 16, the levels past 5 locked; and on the owner's home, with Levels 1 to 4 won, a slide that
  starts on Level 3's cell plays nothing, and a tap on Level 2's cell plays Level 2;
- how the Client makes Unity's floats whole and non-negative (`Whole`): rounded down or up, 0
  for a NaN, a negative value or zero, and the largest int for a value beyond it.

The PlayMode tests run the culture guard, and load the Main scene by name, each test with GameRoot's
save in a folder of the test's own under the system's temporary folder, which it deletes afterwards
(`GameRoot.SaveFolderForTests`, which the Client opens to the PlayMode tests alone), so that no test
touches a save of the editor's own play. Its Game object's UIDocument is then attached to a panel.
Without a save it shows the code screen alone, titled COVERED LOT, with one code field; with the
owner's save of form A and an answer on the play data kept, their home screen alone (Q179), with
`LEVEL 1 OF 91` and the LEVELS plate; with a tester's save of `K7Q2MU` with Level 3 next and an
answer kept, the home screen alone, with `LEVEL 3 OF 91` and PLAY and no LEVELS plate; and with a
save and no answer kept, the consent screen over the home screen, headed PLAY DATA, with its two
answers. Driven through the UI Test Framework on that document, over the owner's save of form A,
LEVELS on their home shows form A's level list alone, with the same title, a cell for the Example
and one for each of the form's 91 levels, and the form plate `FORM: A`, and the list's way back
shows the home again; the Example opens from the list's first cell, and a pointer slides its pieces
out along the winning line, each pressed at its centre, dragged 40 units toward its nose and let go,
the test waiting each time until the screens' motions have played out; the win card shows
`CLEARED!`, `3 stars` and `Most bays used: 3 (par 3)`, and PLAY AGAIN brings back all nine pieces
with both tarps on. After the slides 0 and 3, the document disabled and enabled again makes a new
root element, and the play screen comes back in it with the same session: the ledger 1, 0 and 0, and
every piece but 0 and 3. A piece's figure is found by its element name, `piece-3`, inside the play
screen, since the home's attract lot names its pieces the same way; these tests reference no engine
DLL. The game's panel settings expand the editor's 640 x 480 batch-mode screen to a panel 800 units
high, the design's phone's height. Play mode in the editor is a development build, so the debug
overlay (P12 item 10) shows the Example's line as it opens, `no grade | peak par 3 | slack 1`, and
once the slides 0, 3, 1 and 8 have filled its four bays, the reading of the fail that GameRoot takes
in from the worker: the near miss and the rewind reach, then the fail cause.

The EditMode runs also hold the shared client package's own tests, `Shared.Client.Tests`, staged
from the engine under `Assets/Generated/SharedClient/Tests/Editor`: the game-session and UTC-day
counters inside Unity, under the run's culture, which the package's own `[SetUpFixture]` applies
from `PUZZLE_TEST_CULTURE` (failing every test of the package when it names neither tr-TR nor
sv-SE), with a culture guard of its own, `SharedClient.Tests.CultureGuardTests`, that has the two
tests of the game's guard and writes the same line.

The PlayMode runs also check the play data in the Main scene (`PlayDataInMainTests`): GameRoot opens
it beside the save, in the folder each test points it at. With the owner's save and the choice to
send kept there, the launch begins the log, whose outbox holds the session's start under the owner's
id, and going to the background sends the batch to the sink tied to no destination, which keeps it
in `play-data/` under the batch's key; an exception in Unity's log goes into the outbox by its type,
without its words; without the choice, only the game-session counts are kept.

To run one mode by hand, with the editor closed:

    PUZZLE_TEST_CULTURE=tr-TR unity test . --mode EditMode --output "$(pwd -W)/artifacts/local/unity/EditMode-tr-TR.xml" --no-banner -- -logFile "$(pwd -W)/artifacts/local/unity/EditMode-tr-TR.log"

The editor exits 0 when no test ran, so the exit code alone proves nothing: UnityChecks reads
the report. To run the tests in the editor's Test Runner window, set `PUZZLE_TEST_CULTURE`
before starting the editor.

## Checks of Unity's builds

`dotnet/CoveredLot.UnityChecks` reads what the four Unity runs leave, and only
`tools/check.sh` runs it. Its assemblies are the CoveredLot assemblies and the shared client
package's two, `Shared.Client` and `Shared.Client.Tests`. It fails when one of their DLLs or PDBs,
a report or a log is missing, when Unity built a `CoveredLot*.dll` or `Shared.Client*.dll` that no asmdef names, when a DLL is older than the
newest `.cs`, asmdef or `csc.rsp` file of its assembly, when a DLL was not built
from exactly the `.cs` files its assembly's folder holds now, with their present content (the
PDB Unity writes with each DLL records every source it compiled with the SHA-256 of its bytes,
so a source added, moved, deleted or edited after the build is refused whatever its time), or
when a report or a log is older than the newest DLL. Unity compiles by content, so after a
touch or a checkout that changed no content, or after an editor session, run `tools/check.sh`
rather than UnityChecks alone. It checks, on Unity's own builds:

- every one of these assemblies, the tests' included: no generic or bare catch block, with or
  without a when-filter, no empty catch block, and no type reference to `System.Random` or
  `UnityEngine.Random`;
- that Unity built no `Assembly-CSharp` DLL, which it builds from a script outside the asmdef
  folders;
- Core, the Client and the Editor: no async state machine;
- Core: no catch block at all, no static field that can be reassigned, no floating point,
  nothing the Unity-bound API policy refuses, and no reference beyond netstandard and the two
  engine DLLs; and overflow-checked arithmetic (`add.ovf` and the like, not counting a
  `stackalloc`'s size check), which shows that Unity applied the `-checked+` of Core's
  `csc.rsp`, since no Core source holds the word `checked`;
- the Client and the Editor: none of the members that policy bans, no value it refuses and no
  enumeration in hash order, but for its one reviewed exemption (`ReviewedExemptions`), whose
  exact reads in Unity's build of `DevCultureSwitch` the checks pin; and no native-sized integer
  and no native call;
- the Client: no member of the engine's `JamRules`, `Attempt`, `LotLoader`, `LotText`,
  `LotSolver`, `LotPackBuilder` or `LotClues` (Core drives the engine; the Client does use other
  engine types, such as `PieceId` and `Option`), no `ToString`, `Parse` or `TryParse` of a
  number type, no number type handed as the value to `StringBuilder`'s `Append` or `Insert` or
  to `TextWriter`'s or `Console`'s `Write` and `WriteLine`, no `String.Format`, no
  `StringBuilder.AppendFormat` or `AppendJoin` (with or without a provider), no
  `FormattableStringFactory.Create`, no `String.Concat` overload, and no `TextWriter` or
  `Console` `Write` or `WriteLine` overload, that takes an object (a composite format's
  arguments, a boxed value), no `Convert.ToString`, and no `Color` or `Color32` constructed;
- each run's report: at least one test, every test passed, none skipped, the run's own result
  Passed and no suite failed outside its tests (Unity records a failed one-time tear-down on its
  fixture alone, so the counts stay whole and the editor still exits 0), every test from that
  mode's test assembly or, in EditMode, from the shared client package's, tests of each of them,
  and both tests of each one's culture guard, which wrote that it ran under the run's culture and
  no other;
- each run's log: a finished log of the editor the project pins, with no compiler warning
  about a file under `Assets/CoveredLot`, `Assets/Tests` or `Assets/Generated/SharedClient` (a
  compile that the same log shows Bee repeating does not count); and the four logs together show
  Unity compiling every one of these assemblies. A log holds compiler output only for what Unity
  compiled during the run, which is why `tools/check.sh` deletes Unity's build first. The
  `-warnaserror+` in each CoveredLot assembly's `csc.rsp` is what keeps warnings out of our code,
  and the log rule is a second line of defence; for the shared client package, which has no
  `csc.rsp`, the log rule is the line in Unity, and the engine's own build of the same files the
  first.

These rules name types and members, so they show that the code uses none of those, not that it
makes no culture-dependent text: the comments of `UnityBoundApiPolicy` and `ClientRules` in
`dotnet/Shared` list what passes them.
