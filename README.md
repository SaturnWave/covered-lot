# Covered Lot

Covered Lot (working title) is a mobile puzzle game for Android and iOS.

This repository holds the game's Unity client. The rules engine it uses lives in
[SaturnWave/puzzle-engine](https://github.com/SaturnWave/puzzle-engine) and is copied
into the Unity project as DLLs.

Status: pre-production. The client has a simple, playable UI for P12's greybox test: a code
screen at the first launch, a tester's home screen that plays the levels of the tester's form
in order, the owner's level list of either form, the rules, the board, the bays, the covers,
the tags and the ledger, and a win or fail card. It has no money, offers or meta, and its look
is a placeholder until the designs arrive.

## The engine and the levels

`Assets/Generated/` is written only by `tools/sync-engine.sh`, apart from the `.meta` files
Unity adds (see the Unity project section); never edit its other files by hand. It holds,
from one engine commit:

- `PuzzleCore/PuzzleCore.dll`, `PuzzleCore/PuzzleCore.Jam.dll` and `PuzzleCore/PuzzleMeta.dll`,
  the engine's Release builds (the game's assemblies name the first two; the shared client
  package also names PuzzleMeta, for the gold and money its analytics events carry);
- `Resources/Levels/`: the greybox test's two forms (P12), each a pack of its own in a folder
  named by its pack id, `greybox-jam-1-a/` for form A and `greybox-jam-1-b/` for form B, which
  holds the form's `presentation.json` and one canonical level text per level that file lists,
  `<levelId>.txt`, 91 in each form, as the engine's `greybox` command writes them; and
  `six-by-six.txt`, the rules Example, beside the two folders;
- `Resources/Golden/`: the engine's golden records (`packs/jam/golden/*.pc-record.json`), which
  EngineSmokeTest replays (see Play and Unity tests below);
- `SharedClient/`: the shared client package's `Runtime/` and `Tests/Editor/` folders, as the engine
  holds them in `unity/shared-client`. Unity compiles them into `Shared.Client` (namespace
  `SharedClient`: today the game-session and UTC-day counters the fail offer reads) and its tests,
  `Shared.Client.Tests`. The package carries no `csc.rsp`; the engine builds and tests the same files
  under its own rules, and the log rule below keeps warnings in them out of Unity's build too;
- `engine-sync.txt`, which records the engine commit, the SDK, the greybox build and its plan, each
  form's level count and the folders of the golden records and the package, and
  `engine-sync.sha256`, the checksums of every staged file.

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
game ships exactly the forms the engine pins.

## Unity project

The Unity project sits at the repository root, on Unity 6000.3.29f1, the version
`ProjectSettings/ProjectVersion.txt` names. It was made from the editor's bundled Universal
2D template, without the template's sample scene and authoring packages. Open it with the
Unity CLI, `unity open .`, or with the editor itself: `<editor> -projectPath <repo>`.

- `Assets/CoveredLot/Core`, `Client` and `Editor` are the game's three assemblies, each with
  its own `csc.rsp`: warnings are errors and nullable is on, and Core also checks overflow.
  `Assets/Tests` holds the test assemblies (see Unity tests below), each with the same
  `csc.rsp` as the Client's.
- `Assets/CoveredLot/UI/CoveredLot.uss` holds the look: every colour, font size, border and
  spacing of the screens, but for the 2-unit gap between the lot's cells, which Core's
  `BoardGeometry` sets; `ProjectSetup` repeats the page colour for the camera.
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
(portrait, the product name, the Android development build's settings, and a domain reload
on entering Play mode) and writes the UI theme, the panel settings and the Main scene. The
committed files already hold its result, so run it only after changing `ProjectSetup`:

    unity run . --timeout 1800 -- -executeMethod CoveredLot.EditorTools.ProjectSetup.Apply -logFile "$(pwd -W)/artifacts/local/unity/setup.log"

The committed files are in the form Unity itself writes them, so a second setup run, a plain
open and a `unity test` run change none of them. A test run matters here because, unlike
`unity run`, it lets the editor go on after the import, and an asset that a package upgrades
on load is saved only then.

Without the CLI, start `<editor>` with `-batchmode -quit -projectPath <repo> -logFile <log>`,
plus the `-executeMethod` argument for the setup; from PowerShell, start it through
`Start-Process -Wait`, because the editor is a GUI program.

## Play

In the editor, open `Assets/CoveredLot/Scenes/Main.unity`, give the Game view a portrait size,
such as 1080x2400, and press Play: the panel is matched on the width, so a landscape view leaves
the lot little or no room. The game ships the two forms of P12's greybox test, and at its first
launch, with no save, it opens on the code screen: the title, "Type the tester code from your
invitation.", a field and Start. A tester's code is six characters of
`23456789ABCDEFGHJKMNPQRSTUVWXYZ`, the last a check character that catches any one wrong
character and any swap of two neighbours; it reads in any case, without the spaces, dashes and
invisible characters typed or pasted with it, and the place of its first character in that
alphabet picks the tester's form, A when even and B when odd. The owner's code, of which the
repository holds only the SHA-256 (`OwnerCode`), opens form A. Anything else shows "That is not
a tester code. Check it and try again." under Start and asks again. A code keeps the install's
save and opens its form.

A tester plays the form's levels in order and has no level list. The home screen shows the
title, the next level ("Level 12 of 91"), Play, which opens that level, and Rules. Winning the
level makes the one after it the next, which the save keeps at once and the win card's Next
level opens; a tester's win card has no Play again, and Restart, on the top bar, hides once the
level is won. Retry and Restart start the level again until it is won, and Home, in place of
each Levels button, goes back to the home screen. After the last level the home screen reads
"You have played every level. Thank you for testing!" and offers no Play.

The owner plays freely: the level list shows the title, Rules, the form button, which names the
form played now ("Form: A") and switches to the other form, then the Example (a covered 6x6
board) and Levels 1 to 91 in the order the form's `presentation.json` lists them. The save
keeps the other form only once its levels have loaded.

Rules ("How to play") opens from the list, the home screen and a level's top bar, and Back
returns to the list, the home screen or the level as it was. A level shows the lot and the bays
below it, and a covered level (the Example is one, Level 1 is not) also the covered vehicles'
counts by colour ("Still covered") and the tags. It ends with a win card (stars against the par,
Play again, Next level unless it is the last one, and Levels) or a fail card (Retry and Levels)
over the status line and the lot, with the full bays still in view; a tester's cards differ as
above. If a form's level texts do not load, a problem screen shows instead of its list or home
screen.

On a covered level the player has aids for the covers (P12 item 4). A press held for half a second
on a covered tile (a press that slips off the tile counts for nothing) opens the pencil-mark wheel
over the lot: "Mark the colours it could be.", a
button for each colour of the level, which marks it on the cover or takes the mark off, and Done.
A covered tile shows its marks' letters along its foot. On a tile lying across, where an 8x8
lot's cells are too short for two lines of text, the tag's badge, the label and the marks share
one row instead: the label keeps the width of its text beside the badge, and marks that do not
fit end in an ellipsis rather than cover it. When a cover lifts on a colour its marks held, its
outline shows a tick. The wheel's colours keep their swatch outlines when tapped: they take no
focus, whose blue outline the theme would draw, and their outline holds under the pointer, where
the theme's hover would turn it grey. Marks are free, and a retry clears them. A tap on a pill of
the ledger, a 48-unit target, fills it and outlines in white the covers that could still be its
colour, until a second tap: while some unseen cover has that colour, every cover with no pencil
marks or marked with that colour. This rule by pencil marks is the user's choice, over the
cover's own tags and no narrowing: it shows nothing the player has not worked out. The owner
alone also has Insight: the Insight button under the ledger ("Pick a cover to lift.", and
Cancel) and then a tap on a cover show that cover's colour, once per level; the cover stays shown
whenever the level is played again (a form switch starts the other form's levels afresh), and the
button stays in view, greyed, once it is spent, so the lot never moves. Testers have no Insight.

The save (`TestSave`, which the Client's `FileTestSaves` keeps) is `greybox-save.txt` in
Unity's `Application.persistentDataPath`: four lines, the format (`covered-lot-greybox-save 1`),
the player (`tester K7Q2MU`, or `owner A`), the pack whose levels it counts
(`pack greybox-jam-1-b`) and the next level (`next 12`), in UTF-8 without a byte-order mark,
written beside the file and put in its place once it has reached the disk. At each later launch
the game opens the save's form at once: a tester's home screen at the next level, or the
owner's level list. A save of a pack the game no longer ships starts its player again from
Level 1 of the shipped one, kept at once. A file that does not read as a save is logged as a
warning and one that cannot be read as an error, and the game starts on the code screen; a save
that cannot be written is logged as an error, and the game goes on without it.

A development build, and Play mode in the editor, replays the engine's golden records once at start
(EngineSmokeTest) and logs one line, `EngineSmokeTest: 3 of 3 golden records replay as the engine pins them`, or an error
naming each record that did not and the first difference found; on a phone, adb's logcat shows it
under the Unity tag. A release build does not run it.

A development build also makes, after it, the development run its launch names, if any (P12's
gate): `par-paths` replays every listed level of both forms (182, not the Example) along the par
path the engine's peak-par search finds, tap by tap through the game's session, and logs
`ParPathReplay: replaying every listed level of both forms along its par path`, then
`ParPathReplay: 182 of 182 levels won at their par along their par paths`, or an error naming
each form whose levels did not load and each level that failed, with how. On Android the launch
intent's extra `covered-lot-run` names the run; elsewhere the command line's `-covered-lot-run
par-paths`. It runs at start on the main thread, so the first screen waits for it.

A development build, and Play mode in the editor, adds a grey development line at the foot of
each screen: the culture, the screen in pixels and the safe area, and in a level, before them,
the slot (or `example`) and the par and, after them, the cell size in panel units once the lot
is laid out. It also adds, on the list, a culture button that steps through tr-TR, sv-SE and the
device's own culture, and, on the problem screen, a line for each problem. A release build shows
none of these.

### On an Android phone

`tools/build-android.sh` builds the development APK through the Unity CLI, with the editor
closed, from the committed state (the CLI refuses uncommitted changes). The editor needs its
Android Build Support module, with the SDK, NDK and OpenJDK:

    tools/build-android.sh

It writes `Builds/Android/CoveredLot-dev.apk` with the CLI's provenance manifest next to it, and
the editor's log to `artifacts/local/build/android.log`. It fails when the build fails, when the
APK is missing, when the log shows a compiler error or warning in our code, or when the build
changed what git sees. The first IL2CPP build compiles the C# for ARM64 and fills Unity's
Gradle cache, which took about half an hour; later builds take minutes. Unity's Gradle and Bee
caches follow `GRADLE_USER_HOME` and `BEE_CACHE_DIRECTORY`, so set those first to keep the caches
off a small system drive. The APK runs on ARM64 phones with Android 7.1 (API 25) or later, in
portrait, and targets API 36, Google Play's requirement since 2026-08-31, which `ProjectSetup`
pins. Its application id is `com.saturnwave.deduce.dev`: the game's package name,
`com.saturnwave.deduce`, with `.dev`, so a development build installs beside the build Google Play
delivers; the release build (below) takes the package name itself.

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

    adb shell am start -S -W -n com.saturnwave.deduce.dev/com.unity3d.player.UnityPlayerGameActivity -e covered-lot-run par-paths
    adb logcat -d -s Unity | grep ParPathReplay

### The release build

`tools/build-release.sh` builds the Android App Bundle for Google Play's internal testing track
(P12 item 9): package `com.saturnwave.deduce`, IL2CPP, ARM64 alone, API 25 to 36, with no
development player. Unity builds it signed with the debug key, through `ReleaseBuild` in the Editor
assembly, which puts the release's package and version in place for its own run and the
development build's back afterwards, so `ProjectSettings.asset` never keeps them. The script then
checks the bundle with the bundletool Unity ships (the package, the version's name and code, no
debuggable flag), checks that its native libraries are for arm64-v8a alone with each load segment
aligned to 16 KB, takes the debug key's signature off (`tools/StripSignature.java`) and signs the
bundle with the upload key through `jarsigner`, which asks for the passwords itself, in the
terminal: they pass through neither the script, Unity, a file nor a log. The upload keystore lives
outside every repository and synced folder; the script refuses one inside a git work tree and
never makes one. `--check` builds and checks a bundle that keeps the debug key's signature, which
Play refuses, to try the pipeline without the key:

    tools/build-release.sh 0.12.1 1 --check
    tools/build-release.sh 0.12.1 1 --keystore <path> --alias <alias>

The version name is the build the play data is sent under, and the version code must be higher
than that of every bundle uploaded before. The bundle comes from a commit: Unity's CLI refuses
uncommitted changes. The editor's log and the CLI's output stay in the ignored
`artifacts/local/build/`, as they hold the CLI's access token, and the script never prints them.

### Play data beside the save

The game keeps its play data (P12 item 8) in files beside the save, in
`Application.persistentDataPath`, through the Client's `PlayDataKeeper`, which GameRoot opens first
at the launch:

- `greybox-counters.txt`: the game-session counts, kept whatever the player chose; a game session
  runs from the app coming to the front until it has been 30 minutes in the background;
- `greybox-consent.txt`: the player's answer on the consent screen, which comes with the design:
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
sink to delete everything it was sent. The navigator's sessions read the keeper's play clock
(`FrontPlayClock`), which runs only while the game is in front and focused with the board in view.
A level in play left untouched for more than 20 seconds of that time logs one `stall` for each idle
spell. The views tell the session of each touch of the play screen that is no move
(`GameSession.Touched`) and the clock whether a view such as the Rules view covers the board
(`FrontPlayClock.BoardCovered`); those calls come with the design's merge. A failed attempt's
`level_end` is followed by `fail_detail`, what the engine's fail analysis finds: the near miss, the
rewind reach, the cause and the share of vehicles out. On a slow phone the analysis can take a few
hundred milliseconds, so it runs on a worker thread while the fail plays out: the end is logged on
the first frame after it is done, and any later happening of the log waits for it first. An analysis
that throws leaves its end unlogged and rethrows at the next frame, so no tap or button fails with
the log.

## Checks

Run these from the repository root in Git Bash:

- `tools/check.sh` runs the repository, .NET and Unity checks, but not the push scan or its
  self-test (both below), and reports each step:
  `tools/check-repo.sh`, `tools/check-dotnet.sh`, the Unity tests in EditMode and in PlayMode,
  each under tr-TR and under sv-SE, and then `dotnet/CoveredLot.UnityChecks` under both
  cultures. It needs the Unity CLI (`unity`) and the .NET SDK, and the Unity editor closed: it
  refuses to start while `Temp/UnityLockfile` exists. Once the project is imported, a run takes
  two to four minutes. In a fresh clone the first Unity run imports the whole project first,
  which takes about seven minutes on a quiet machine and took more than half an hour while
  another Unity build ran, so the CLI stops the first run after an hour and each other run
  after half an hour; a run stopped so is reported as one that reached its timeout, which only
  the CLI's own output (`artifacts/local/unity/<run>.cli.txt`) records, not the editor's log.
  Before the Unity runs it deletes their old reports and logs in
  `artifacts/local/unity/`, Unity's build of the CoveredLot assemblies and of the shared client
  package's two (in `Library/ScriptAssemblies/` and Bee's copies in `Library/Bee/artifacts/`) and
  any `Assembly-CSharp` DLL, so the first run compiles every one of those assemblies and everything
  UnityChecks reads comes from this run. After them it fails if a `.meta` file is untracked,
  or if the runs changed git status, the diff against HEAD or an untracked file; while it runs
  it keeps what it compares in `artifacts/local/check/`. It exits 1 when any step failed.
- `tools/check-repo.sh` checks the ignore and line-ending rules against a fixed table, and
  that every script is executable and fixes its locale, and that `.editorconfig` leaves the
  bytes of the level texts and of Unity's own files alone.
- Run `tools/scan-before-push.sh` before every push, with the branch you push checked out; no
  hook runs it for you. The repository is public, so it refuses the secrets it knows by their
  form (private keys, GitHub, Slack, AWS, Google and Stripe live keys or tokens, password
  assignments, keystore, signing and `.env` files), drive-letter paths, user, cloud-drive and
  app-data folders, the home folder and user name of whoever runs it and any non-noreply email,
  in HEAD and in the commits HEAD has that the remote does not. It does not read author or
  committer names.
- `tools/scan-self-test.sh` proves six of these catches (a private key header, a GitHub token, a
  drive-letter path, the user name, an outside author email and a signing file's name) and that
  a clean repository passes; it plants none of the others.

GitHub Actions runs `tools/check-repo.sh` and `tools/check-dotnet.sh` on every push
(`.github/workflows/dotnet-checks.yml`, on Windows, with the SDK `dotnet/global.json` pins). The
Unity checks need a Unity licence on the runner, so they stay local.

## .NET checks

`tools/check-dotnet.sh` needs the .NET SDK that `dotnet/global.json` pins, and no Unity
editor. It builds `dotnet/CoveredLot.Core`, the .NET build of the files Unity compiles from
`Assets/CoveredLot/Core`, against the engine DLLs in `Assets/Generated` and against
`dotnet/Shared.Client`, the shared client package's staged sources built as their own assembly
as Unity builds them (so Core sees the package's public types only), and runs
`dotnet/CoveredLot.Core.Tests` in Release twice: under tr-TR, then under sv-SE. The tests
check:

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
- the catalogue's copy: the problem screen's sentence and the exact development line of each
  kind of problem (`slot 0003: line 1, wrong header`, `presentation: another form's pack`), with
  words for every `LotTextProblem` and `LoadProblem` value the engine declares, all printable
  ASCII without a banned word;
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
  `Level n`; the rules (`How to play`) read exactly their eight lines, one of which tells how to
  mark a cover and what a tap on the ledger does. Along the winning order
  of every shipped level and in the seeded runs, every
  string of the board, the HUD and the end card, found by walking the pictures, is printable
  ASCII and holds none of the banned words (`TextRules`: jam, parking, bus, tray, board and
  block, in any letter case); in the seeded runs, after every tap, the HUD's bays also hold
  what the state's bays hold, its ledger counts the vehicles the engine's rules call covered,
  and each tile lies over exactly its vehicle's footprint;
- the greybox test's own words (`Copy.HomeLine`, `Copy.FormButton`, P12): the home screen's line
  reads `Level 1 of 91`, `Level 12 of 91` and `Level 1234 of 5678`, and the owner's form button
  `Form: A` and `Form: B`, while any other form throws;
- the screen flow, the board's geometry, the safe area and the development line
  (`Navigator`, `BoardGeometry`, `SafeInsets`, `DevFacts`). A navigator made over a catalogue
  that loads starts on the level list, and one over a broken catalogue on the problem screen,
  which no action leaves; `Open` plays
  the entry at its index with a new session, and an index outside the list changes nothing;
  `Next` from the Example plays Level 1, and after the last entry it is None and changes
  nothing; `Again` plays the level once more with a fresh session, at peak 0 with its covers
  back; and `BackToList` shows the list again. For each of the 16 lot sizes, 5x5 to 8x8, in a
  phone's frame of 344x420 units, a short one of 344x300 and a wide one of 760x600, the cells
  are square, 2 units apart and the largest that fit, the board is centred in the frame, and
  each tile's rectangle spans exactly its vehicle's cells; in the phone frame the square lots
  get cells of 67, 55, 47 and 41 units. On a 1080x2400 screen a safe area 63 pixels up and
  2247 high pads the 360x800 panel 30 units at the top and 21 at the bottom, part of a unit
  takes the whole unit, a safe area past a screen edge pads nothing on that side, and a screen
  with no pixels pads nothing at all. In Level 13 the development line reads, exactly,
  `slot 0012 | par 4 | tr-TR |
  1080x2400 | safe 0 63 1080 2247 | cell 47`, and the culture button cycles the device's
  culture, tr-TR and sv-SE;
- the game's navigator over the install's save (`Navigator(saves, catalogueOf, owner)`, P12),
  with a save kept in memory, the forms' shipped catalogues and an owner code of the tests' own.
  Without a save it starts on the code screen, which `Open`, `Next`, `Again` and `BackToList`
  do not leave, with no catalogue loaded and no save written; a wrong code (`K7Q2MV`) asks again
  and keeps nothing; a tester's code typed as `k7q2-mu` keeps a save of `K7Q2MU` with Level 1
  next, loads form B alone and shows its home screen at Level 1 of 91; the owner's code, typed
  in lower case, keeps an owner's save of form A and shows form A's level list; and a tester's
  code whose form does not load keeps its save and shows the problem screen. With a tester's
  save at Level 5 it shows form B's home screen at Level 5 at once, where a code changes
  nothing; with a save of a pack the game no longer ships (`greybox-jam-0-b`, Level 40) the
  tester starts again from Level 1 of the shipped pack, kept at once; and with the owner's save
  of form B it shows form B's level list;
- a tester's play in order: Play opens the save's next level, Level 5, and leaving it goes home,
  where `Open` changes nothing; until the level is won there is no `Next`, and `Again` starts it
  again with a fresh session, a failed one too (Level 1 after the taps 0, 5, 6, 8 and 3 fill its
  five bays), with no save written; winning it keeps Level 6 in the save at once, after which
  `Next` opens Level 6 and `Again` changes nothing; and after the last level the save keeps
  Level 92 next and the home screen has no next level, so Play opens nothing. The owner's wins
  keep no save, and a won level plays again; the owner's form switch, back and forth, keeps
  each form in the save, while a tester's changes nothing; and a switch to a form that does not
  load shows the problem screen and leaves the form before in the save, which the next launch
  opens;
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
- the save (`TestSave`, `TestSaveText`, P12): a tester's save with Level 12 next writes exactly
  the four lines `covered-lot-greybox-save 1`, `tester K7Q2MU`, `pack greybox-jam-1-b` and
  `next 12`, each ending with LF, and reads back the same, as an owner's save does with
  `owner A` and `pack greybox-jam-1-a` or `owner B` and `pack greybox-jam-1-b`; a new save has
  Level 1 of the shipped pack of the player's form next; a save of another pack
  (`pack greybox-jam-0-b`, `next 40`) reads back with that pack and does not count the shipped
  pack's levels, nor does one of form A's pack for a tester of form B; 22 other texts read as no
  save, among them the four lines without the last LF, with more after it or with CRLF line
  ends, format 2, a code with a wrong check character or in lower case, `owner C`, no pack line,
  a pack id in capitals, the pack line after the next one, and `next 0`, `next 012`,
  `next 12345`, `next -1` and an empty `next`; and saves and players are equal by what they hold;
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
  owner's switch to form B, the Example, entry 0 of both forms, opens with its Insight unused; and
  a tester on form B's covered Level 13 has none at all;
- the ledger highlight (`LedgerHighlight`, P12 item 4), on the Example: the pills carry the
  colours R, B and Y; blue outlines both covers and yellow none; once Insight has shown the blue
  3, or it has lifted, blue outlines none and red the red 7 alone; with the blue 3 marked red, blue
  outlines the red 7 alone and red both, and with the red 7 marked yellow too, blue none and red
  the blue 3 alone (the rule by pencil marks); and the board marks the tiles the
  highlight gives, and none without one;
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
  `fail_detail` right after the attempt's `level_end`, a fail's end refused without its facts and
  any other end with them, and none for the Example;
- P13's timing run (`FailTimingTests`): the staged positions file reads, all 232 positions (182
  greybox first fails and 50 bench fails), each replaying to a fail; its reader refuses another
  format, an unknown member, a record that does not read, a level whose fingerprint is not the
  record's, an id that is not plain or comes twice, and another rules version; the run times the
  fail screen's two solves and the cause with the ticks given, in a cold pass and a warm one,
  counting the garbage collections in each window; and the report's percentiles, in milliseconds
  rounded up, and its CSV;
- the navigator's attempt log (`IAttemptLog`): it hears each attempt start and how each ends, a
  win or a fail at the tap, a Retry or Restart as `retry`, and the level left for the list,
  home, the next level, another level or the other form as `quit`, each attempt once and after
  the screen has changed; a session the screen has left is no longer logged; a tester's in-order
  play is logged from level to level;
- the development runs a launch names (`DevRuns`): `par-paths` under the key `covered-lot-run`,
  and no run for any other name; on a command line, the argument after the first
  `-covered-lot-run`, and none when nothing follows it or the flag is missing;
- the closed sets Core switches over or makes, pinned case by case: the values of the engine's
  `LotTextProblem`, `LoadProblem`, `FailKind`, `InvalidReason`, `Facing` and `AheadRelation`,
  the cases of its `LotTextResult`, `LoadResult`, `PresentationReadResult`, `PeakParResult`,
  `StepResult<ExitRejection>`, `ExitRejection`, `Blocker`, `Outcome`, `PuzzleEvent` and
  `LotClue`, and Core's own variant classes, `CatalogueProblem` with `AnotherPack`, `AppScreen`
  with `FirstLaunch` and `Home`, `CodeEntry` and `TestPlayer` among them, and its `TileMark`,
  `Swatch`, `DevCulture`, `SmokeFailure`, `DevRun`, `ParPathFailure` and `TestForm` enums (not `IgnoredTap` or
  `StarRating`), `TestForm` with exactly A and B, whose pack ids `TestForms.PackOf` gives as
  `greybox-jam-1-a` and `greybox-jam-1-b`, throwing for any other value;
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
- the Unity project's files: the editor version, the Input System as the only input
  handling, the Android minimum API level 25, which Unity's own API cannot show below that
  floor, the domain reload on entering Play mode, the engine DLLs' import settings, the
  URP asset saved in the pinned URP's form, the package manifest, and that every `Assets/`
  path a project setting names exists;
- what the public repository must not hold: a Unity Cloud link, a keystore of its own, a
  package policy other than the reviewed default, or a drive-letter path, network share or
  user folder in a text file under `Assets/`, `Packages/` or `ProjectSettings/`
  (`MachinePathsTests` proves the two path patterns);
- `Assets/Generated` against its checksums and record, and every shipped level text.

The script fails if either run fails, runs no test or skips one, and writes TRX results to
`artifacts/local/dotnet/<culture>/`. To run the tests by hand, run
`dotnet test CoveredLot.Core.Tests -c Release` from `dotnet/`, so that its `global.json`
picks the SDK, with `PUZZLE_TEST_CULTURE` set to `tr-TR` or `sv-SE`; without it the run fails,
as the culture guard fails and names the variable.

## Unity tests

`Assets/Tests` holds three assemblies that Unity builds only with the tests: `Support`, with
`[HostileCulture]`, `TestCulture`, the culture guard that both test assemblies run and
`ShownElements`, which reads what a screen shows, then `EditMode` and `PlayMode`. Every fixture runs under `[HostileCulture]`: before each test's
set-up it applies the culture `PUZZLE_TEST_CULTURE` names, tr-TR or sv-SE, to the current, UI
and default-thread cultures, and after the teardown it puts back each culture it found. When
the variable is unset or names another culture, every test fails and names it. The EditMode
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
- the settings that Unity reads through its own APIs: portrait, the product name
  `Covered Lot`, which is also the title the game shows, the Android application id
  (`com.saturnwave.deduce.dev`), IL2CPP,
  ARM64 only, API level 25 (Unity reads a lower saved level as 25, so the .NET checks pin the
  saved value), the Game category, .NET Standard 2.1, minimal stripping, editor 6000.3.29f1,
  and Main as the only scene in the build;
- that every fixture of the test assemblies carries `[HostileCulture]`;
- EngineSmokeTest: the engine's golden records, read through the Client's hosts from Resources as
  a development build reads them at start, each replay to the verdict, the number of events and
  the final state the engine pins, and the line reads `EngineSmokeTest: 3 of 3 golden records
  replay as the engine pins them`;
- the play data on the phone (`PlayDataKeeperTests`, P12 item 8), in a folder of each test's own,
  on clocks the tests set and with a sink that writes down what it is given: before the player
  chooses to send, only the counts are kept; once the player sends and the save names who plays,
  the outbox's file holds each attempt's events and record at once; going to the background sends
  every pending batch, and a return after half an hour ends the session; a write not done keeps
  its batch for the next time; at most twenty writes start on a UTC day; a stall is logged once for
  each idle spell, on a play clock that stands still in the background; a fail is logged once its
  analysis is done, with `fail_detail` after its end, and an attempt started, or the app going to
  the background, while the analysis runs waits for it; an analysis that threw rethrows at the
  next frame, its end unlogged, and play goes on; an outbox file that cannot be read is never
  written over; the counts outlive the app; choosing to send during a run begins the log at once;
  withdrawal deletes the play data on the phone and asks the sink to delete everything, once no
  write is out and again at each launch while it is owed, and is final; and the sink tied to no
  destination keeps each batch under its key, a later write in place of the earlier;
- the release build's request (`ReleaseRequestTests`, P12 item 9): the bundle's path and the
  version's name and code that `tools/build-release.sh` passes to the editor, and no key or
  password; a path that is no `.aab`, a version name or code out of form, or one missing is a
  problem;
- P13's timing run in Unity's runtime (`FailTimingRunTests`): the 232 staged fail positions read
  from Resources with the shipped forms' level texts, every one timed and none failing to fail,
  and a CSV row for each under a header; the times are the editor's, and the reference phone gives
  P13's once a development build runs it there;
- the par-path replay in the editor: every listed level of both forms, read through the Client's
  level host from Resources as a development build reads it, is won at its par along its par path
  on Unity's runtime, and the line reads `ParPathReplay: 182 of 182 levels won at their par along
  their par paths`;
- the play screen, clicked as a player clicks it, in a panel of the UI Test Framework that no
  window shows, 360 x 800 units with the game's own theme (Unity's default runtime theme, then
  `CoveredLot.uss`; each EditMode fixture that shows screens loads it through `GameTheme`),
  over form A's catalogue as `ResourcesLevelTexts` loads it, with the Example open:
  clicking tile 5 outlines tile 4 alone and the status reads `Something is in its way.` until
  the next tap; the winning line shows the win card with `Cleared!`, `3 stars` and `Most bays
  used: 3 (par 3)`, and Play again, Next level and Levels; Next level then opens Level 1, a
  plain level of nine vehicles and 5 bays, where, once its vehicle 8 has left, 8 tiles show,
  the bays read Y and four empty ones with `4 bays free` and `Most bays used: 1 (par 3)`, and
  no ledger, tags list, badge, covered tile, ghost or card shows; the taps 0,3,1,8 show the
  fail card, `All bays are full.` and, on one line, `Three of one colour leave the bays
  together.`, with Retry and Levels, over the status line and the lot alone, so the full bays
  stay in view under it, and filled with the page colour, so nothing shows through it and a
  click at the centre of each of the 5 tiles left reaches the card; a heading or a line wider
  than the card wraps inside it;
  where the fail left the bays B, B, R and Y with `0 bays free`, Retry then
  shows four empty bays with `4 bays free` and `Most bays used: 0 (par 3)`, nine tiles, tile 3
  covered as `?v`, the ledger `R 1`, `B 1`, `Y 0`, no blocker outline and no card; a bump
  followed by Restart leaves no blocker outline and an empty status line; after the taps 0 and
  3 the ghosts of 0 and 3 show, the ghost of 3 reading `Bv` with badge 1, and the tags list
  keeps its row `1`, `not R`; an entry made from the variant text tagged
  `Not(3,R);Not(3,Y);Ahead(7,Same);Touch(7,Y,2)` shows one link, from cell 27 to cell 24,
  and draws its arrow; in play and with each card, every button shown is at least 48 x 48 units
  and every label's font at least 14, a badge's or the development line's at least 12, with the
  counts of buttons and labels pinned; and the title, the status line, the HUD's lines, the
  headings, the pills and the tags show the ink of `CoveredLot.uss`, not a colour of the default
  theme;
- also on the play screen: a bump or the longest status line leaves the lot where it was; the
  last entry's win card offers no Next level; Levels on either card returns to the list; and
  Rules on the top bar shows the rules, and Back brings the level back as it was;
- the screens around it, in the same kind of panel: form A's list shows the title, Rules, the
  culture button and a button for each entry, the Example first, and Level 1 opens slot 0,
  which the development line names; Levels on the top bar returns to the list, and the Example
  opened again after a bump shows no blocker outline; Rules on the list shows the rules and
  Back returns to the list; a catalogue that did not load shows the problem screen with a
  development line for each problem; a release build shows no development line, culture
  button or problem line; the culture button steps through tr-TR, sv-SE and the device's
  culture, the development line names each, and putting the cultures back restores each of
  four different ones to its own place; the entries' buttons centre under the title and scroll
  under a thin bar on the right edge, whose track stays clear and whose thumb keeps its fill
  under a pointer, and in a panel as short as a folding phone's inner screen (360 x 373 units)
  the list's thumb keeps at least 24 units and the rules scroll under the same bar with Back in
  view; and a button keeps its fill under the pointer and shows the pressed fill while pressed;
- the first launch (P12), in the same kind of panel, with the screens of a release build over a
  save kept in memory (`MemorySaves`, which the EditMode tests share), the forms' catalogues as
  `ResourcesLevelTexts` loads them and an owner code of the test's own: without a save the code
  screen shows alone, without the wrong-code line; `K7Q2MV` and Start keep the code screen, show
  `That is not a tester code. Check it and try again.` and write no save; and `k7q2-mu` and
  Start write one save, `covered-lot-greybox-save 1`, `tester K7Q2MU`, `pack greybox-jam-1-b`
  and `next 1`, and show the home screen alone, with no code screen or level list, its lines the
  title and `Level 1 of 91`, form B's 91 levels;
- the save file (`FileTestSaves`), in a folder of the test's own: it gives no save before one is
  written, reads back the save it wrote and then the one that replaced it, holds that save's text
  in UTF-8 without a byte-order mark, and leaves no other file in the folder; a file that does
  not read as a save gives no save and a warning, one held shut by another stream gives no save
  and an error, and a save written to a folder that does not exist is logged as an error, and
  the folder is not made;
- a tester's screens (P12), in the same kind of panel, over a tester's save of `K7Q2MU`, whose
  form is B: at Level 5 the home screen shows alone, its lines the title and `Level 5 of 91`
  and its buttons Play and Rules, and Play opens Level 5 with Home in place of Levels; Level 5
  won by clicks along the par search's winning order shows the win card with Next level and
  Home alone and no Restart, and Next level opens Level 6, with Restart back; on Level 1 the
  taps 0, 5, 6, 8 and 3 fill its five bays and show the fail card with Retry and Home, Restart
  still shown and no button reading Levels, and Retry plays Level 1 again with no card; with
  Level 92 next, past the last level, the home screen's lines are the title and
  `You have played every level. Thank you for testing!`, with Rules its only button; and over
  the owner's save of form A the list shows the form button `Form: A`, which switches to
  `Form: B` and writes one save;
- the pencil marks (P12 item 4), in the same kind of panel, on the Example of form A: a press held
  600 ms on the covered tile 3 opens the wheel alone, `Mark the colours it could be.` with R, B, Y,
  none marked, and Done; B, then Y twice, leave B marked; Done closes it, and tile 3 shows `B`, all
  nine tiles stay and the status line is empty, as the press drove nothing out; a press held on
  the open tile 0 opens nothing and drives vehicle 0 out; a click on the blocked red 7 bumps it
  and opens no wheel later; a press on tile 3 that slips off to tile 0 and back opens nothing and
  drives nothing out; Restart closes the wheel; and with the blue 3 marked blue, its ghost shows
  the tick once the taps 0 and 3 have lifted it, with `Cover lifted: blue.`: the tick sits beside
  the ghost, nothing above it dims it, and it is drawn in `--cl-tick`, #8CE99A; a click on R in
  the wheel marks it and leaves its outline in `--cl-red`, #D55E00, under the pointer and once the
  pointer has moved to the heading; with the red 7, which lies across, marked R and B and the
  upright blue 3 marked B, the red 7's marks `R B` sit right of its label, within its tile, while
  the blue 3's span its tile's width along its foot; and on form A's Level 40, the phone check's
  8x8 lot with three tags, whose covered pink 6 lies across with tag 3, the pink 6 marked with all
  five colours, more than its row has room for, shows its badge, then its label at the full width
  of its text, then its marks on one line, narrower than their text, ending in an ellipsis within
  the tile;
- Insight (P12 item 4), on the Example as the owner plays it: the Insight button reads Insight;
  clicked, the status line reads `Pick a cover to lift.` and the button Cancel; a click on the
  open tile 0 then drives nothing out, and one on tile 3 shows it as `Bv`, tile 7 still `?<`, the
  button greyed and the status line empty; after Restart tile 3 still reads `Bv` and the button
  stays greyed; Restart while picking stops it; Cancel stops picking, so tile 3 then drives out
  with `Cover lifted: blue.` and
  Insight stays usable on the red 7; and Level 1 and a tester's covered Level 13 of form B show no
  Insight button;
- the ledger highlight (P12 item 4), on the Example: a click on `B 1` fills it and outlines tiles 3
  and 7, and a second click clears both; `Y 0` outlines none; Restart clears the highlight, while
  Rules and Back keep it; a bump of the yellow 2 into the highlighted blue 3 outlines tile 3 in the
  blocker's yellow; the blue 3 marked red alone on the wheel is not outlined for blue; and each of
  the three pills is at least 48 x 48 units;
- how the Client makes Unity's floats whole and non-negative (`Whole`): rounded down or up, 0
  for a NaN, a negative value or zero, and the largest int for a value beyond it.

The PlayMode tests run the culture guard, and load the Main scene by name, each test with
GameRoot's save in a folder of the test's own under the system's temporary folder, which it
deletes afterwards (`GameRoot.SaveFolderForTests`, which the Client opens to the PlayMode tests
alone), so that no test touches a save of the editor's own play. Its Game object's UIDocument
is then attached to a panel. Without a save it shows the code screen alone, with the title and
one code field; with the owner's save of form A, form A's level list alone, with the title, a
button for the Example and one for each of the form's 91 levels, and the form button `Form: A`;
and with a tester's save of `K7Q2MU` with Level 3 next, the home screen alone, whose line reads
`Level 3 of 91`. Clicked through the UI Test Framework on that document, over the owner's save
of form A, the Example opens from the list, its winning line shows the
win card, and Play again brings back all nine tiles, with vehicles 3 and 7 covered again. After
the taps 0 and 3, the document disabled and enabled again makes a new root element, and the
play screen comes back in it with the same session: the status `Cover lifted: blue.`, seven
tiles, and the ghosts of 0 and 3. The editor's batch-mode screen is 640 x 480 pixels, a panel
of 360 x 270 units with the game's panel settings, which are matched on the width, and a
runtime panel drops a click below its bottom edge; so these click tests give the document a
copy of its panel settings matched on the height, a panel 800 units high, and give it its own
back afterwards.

The EditMode runs also hold the shared client package's own tests, `Shared.Client.Tests`, staged
from the engine under `Assets/Generated/SharedClient/Tests/Editor`: the game-session and UTC-day
counters inside Unity, under the run's culture, which the package's own `[SetUpFixture]` applies
from `PUZZLE_TEST_CULTURE` (failing every test of the package when it names neither tr-TR nor
sv-SE), with a culture guard of its own, `SharedClient.Tests.CultureGuardTests`, that has the two
tests of the game's guard and writes the same line.

The PlayMode runs also check the play data in the Main scene (`PlayDataInMainTests`): GameRoot
opens it beside the save, in the folder each test points it at. With the owner's save and the
choice to send kept there, the launch begins the log, whose outbox holds the session's start under
the owner's id, and going to the background sends the batch to the sink tied to no destination,
which keeps it in `play-data/` under the batch's key; without the choice, only the game-session
counts are kept.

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
