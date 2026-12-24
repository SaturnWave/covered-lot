using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The bot at the game, for the legs of one run: its finger, its watch on Unity's log, the game it sees, the record of
    /// the leg it plays, and the steps the legs are made of: loading the Main scene over a leg's own save, waiting until the
    /// screens are still, pressing a plate, sliding a piece out, restarting. Every step ends once the screens are still,
    /// with the checks that hold after any step: nothing was logged as an error, something on the screen takes a press,
    /// and the save on disk is the player's the navigator plays as, with the gold it shows. A failed check is recorded with
    /// the move and the screen, and stops the leg: every later step of the leg does nothing. The frames of a press that
    /// opens a level, and of a move that fails, until the screens are still, are timed for the report.
    /// </summary>
    internal sealed class BotPlayer : IDisposable
    {
        private const string MainScene = "Main";

        /// <summary>How long a step may take until the screens are still, in seconds; the win's replay is the longest motion.</summary>
        private const float LongestWait = 30f;

        /// <summary>The frames the screens stay still on end before the bot reads them: a motion may begin the frame after one ends.</summary>
        private const int StillFrames = 3;

        /// <summary>The frames after each touch of a gesture: the Input System reads the queued touch, then UI Toolkit takes it.</summary>
        private const int FramesPerTouch = 2;

        /// <summary>How far a slide drags the piece toward its nose, in the stage's units: twice the 20 that arm a slide.</summary>
        private const float SlideLength = 40f;

        /// <summary>
        /// The drag's steps: the first, 10 units on, is past the 6 that make a press a drag, a few frames after the press,
        /// well within the half second after which a press on a tarp asks for its marks.
        /// </summary>
        private const int SlideSteps = 4;

        /// <summary>The runs of one seed: run = seed times RunsPerSeed, plus the attempt, so each attempt of each level has a stream of its own.</summary>
        private const int RunsPerSeed = 1000;

        private readonly BotFinger _finger;
        private readonly LogWatch _log;
        private readonly FrameClock _clock;
        private Option<LegRecord> _leg = Option.None<LegRecord>();
        private Option<GameOnScreen> _game = Option.None<GameOnScreen>();
        private string _folder = string.Empty;
        private bool _disposed;

        private BotPlayer(BotFinger finger, LogWatch log, FrameClock clock, int seed, BotProfileId profile, SlideBy slide, TesterCode tester)
        {
            _finger = finger;
            _log = log;
            _clock = clock;
            Seed = seed;
            Profile = profile;
            ControlMode = slide;
            Tester = tester;
        }

        public int Seed { get; }

        /// <summary>The engine's bot that chooses the moves.</summary>
        public BotProfileId Profile { get; }

        /// <summary>
        /// The control mode each leg begins in: when the leg's start slides by another, the bot sets it in the game's settings
        /// as the settings screen does, so the save keeps it and each later launch applies it, as a player's. The bot sends
        /// pieces out in the play screen's mode, whatever set it.
        /// </summary>
        public SlideBy ControlMode { get; }

        /// <summary>
        /// The tester the bot plays in every leg that plays one, of the run's form: the code it types at a first launch, and
        /// the player of the saves the other tester legs start from.
        /// </summary>
        public TesterCode Tester { get; }

        /// <summary>The move of the level in play the bot is at, which failed checks carry; None between levels.</summary>
        public Option<int> Move { get; set; } = Option.None<int>();

        public LegRecord Leg => _leg.TryGet(out LegRecord? leg) ? leg : throw new InvalidOperationException("The bot plays no leg now.");

        /// <summary>Whether a leg has begun and not ended.</summary>
        public bool PlaysALeg => _leg.HasValue;

        /// <summary>Whether a check of the leg failed, which stops it.</summary>
        public bool Stopped => !Leg.Passed;

        public GameOnScreen Game => _game.TryGet(out GameOnScreen? game) ? game : throw new InvalidOperationException("No game is loaded.");

        /// <summary>The game of the Main scene the bot loaded last; None while a load is under way, and after one that failed.</summary>
        public Option<GameOnScreen> LoadedGame => _game;

        /// <summary>The leg's own folder, where the game keeps its save and play data while the leg plays.</summary>
        public string Folder => _folder;

        public static BotPlayer Start(int seed, BotProfileId profile, SlideBy slide, TesterCode tester) =>
            new(BotFinger.Add(), LogWatch.Start(), FrameClock.Add(), seed, profile, slide, tester);

        /// <summary>The run number of an attempt, which keys the bot's stream for it.</summary>
        public int RunOf(int attempt) => checked((Seed * RunsPerSeed) + attempt);

        /// <summary>Starts the leg in its own new folder, with the files of the start and the run's tester, and loads the Main scene over them, in the run's control mode.</summary>
        public IEnumerator BeginLeg(BotLeg leg, string folder, BotStart start) => BeginLeg(leg, folder, BotSaves.FilesOf(start, Tester));

        /// <summary>Starts the leg in its own new folder, with the files given or none, and loads the Main scene over them, in the run's control mode.</summary>
        public IEnumerator BeginLeg(BotLeg leg, string folder, Option<LegFiles> files)
        {
            _leg = Option.Some(new LegRecord(leg));
            Move = Option.None<int>();
            _folder = folder;
            BotSaves.Prepare(folder, files);
            GameRoot.SaveFolderForTests = folder;
            yield return LoadMain();
            BeginInTheRunsControlMode();
        }

        /// <summary>Ends the leg, with a last look at the log, and gives its record, with who played it as the folder keeps them.</summary>
        public LegRecord EndLeg()
        {
            LegRecord leg = Leg;
            if (leg.Passed)
            {
                CheckTheLog();
            }

            Option<TestPlayer> player = BotSaves.Read(_folder).TryGet(out TestSave? save) ? Option.Some(save.Player) : Option.None<TestPlayer>();
            leg.PlayedBy(new LegPlayer(player, BotSaves.AnswerIn(_folder)));
            _leg = Option.None<LegRecord>();
            return leg;
        }

        /// <summary>Loads the Main scene again over the leg's folder, as the app starts again after it was closed.</summary>
        public IEnumerator Restart()
        {
            if (Stopped)
            {
                yield break;
            }

            yield return LoadMain();
        }

        /// <summary>Waits until the screens are still, then makes the checks that hold after any step.</summary>
        public IEnumerator UntilStill() => UntilStillWatching(() => { });

        /// <summary>
        /// Waits until the screens are still, with a look at them each frame, then makes the checks that hold after any step:
        /// what plays out meanwhile, as the simulated ad's countdown, is read while it plays.
        /// </summary>
        public IEnumerator UntilStillWatching(Action eachFrame)
        {
            if (Stopped)
            {
                yield break;
            }

            float waited = 0f;
            int still = 0;
            while (still < StillFrames)
            {
                yield return null;
                eachFrame();
                waited += Time.unscaledDeltaTime;
                still = Game.IsIdle ? still + 1 : 0;
                if (waited > LongestWait)
                {
                    Fail("still", "the screens were still moving after " + Number(LongestWait) + " seconds");
                    yield break;
                }
            }

            CheckTheStep();
        }

        /// <summary>Waits until the screen shows, as the fail card waits for the fail's analysis; then the screens must be still.</summary>
        public IEnumerator UntilShown(ShownScreen screen) => UntilShown("the " + screen.ToString() + " screen", () => Game.Shown() == screen);

        /// <summary>Waits until what is awaited shows, as a life that the time brings back; then the screens must be still.</summary>
        /// <param name="awaited">What must come, for the report: "the card with a life".</param>
        /// <param name="isShown">Whether it shows now, asked in each frame.</param>
        public IEnumerator UntilShown(string awaited, Func<bool> isShown)
        {
            if (Stopped)
            {
                yield break;
            }

            float waited = 0f;
            while (!isShown())
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
                if (waited > LongestWait)
                {
                    Fail("screen", awaited + " did not show within " + Number(LongestWait) + " seconds");
                    yield break;
                }
            }

            yield return UntilStill();
        }

        /// <summary>Records a failed check unless the screen shows; says whether it does.</summary>
        public bool Expect(ShownScreen screen)
        {
            if (Stopped)
            {
                return false;
            }

            ShownScreen shown = Game.Shown();
            if (shown != screen)
            {
                Fail("screen", "expected the " + screen.ToString() + " screen");
            }

            return !Stopped;
        }

        /// <summary>Presses the one shown plate whose words are the text, at its centre, and waits until the screens are still.</summary>
        public IEnumerator Press(string words)
        {
            if (Stopped)
            {
                yield break;
            }

            if (!Game.PlateReading(words).TryGet(out PlateButton? plate))
            {
                Fail("press", "no one plate reads \"" + words + "\"; the plates shown read: " + string.Join(" | ", Game.PlateWords()));
                yield break;
            }

            yield return PressAtItsCentre(plate);
        }

        /// <summary>Presses the plate of these words in the settings' row under this heading, and waits until the screens are still.</summary>
        public IEnumerator PressInTheSettings(string heading, string words)
        {
            if (Stopped)
            {
                yield break;
            }

            if (!Game.SettingsPlate(heading, words).TryGet(out PlateButton? plate))
            {
                Fail("press", "the settings show no " + words + " under " + heading + "; the plates shown read: " + string.Join(" | ", Game.PlateWords()));
                yield break;
            }

            yield return PressAtItsCentre(plate);
        }

        /// <summary>
        /// Presses the home's PLAY at its centre, the one plate of the home with PLAY's class, and waits until the screens are
        /// still. It is found by its class, as the bar's plates are: on a phone its words are PLAY over the next level's line
        /// (Q180), and in design C's menu PLAY alone.
        /// </summary>
        public IEnumerator PressPlay()
        {
            if (Stopped)
            {
                yield break;
            }

            if (!Game.HomesPlay().TryGet(out PlateButton? play))
            {
                Fail("press", "the home shows no one PLAY; the plates shown read: " + string.Join(" | ", Game.PlateWords()));
                yield break;
            }

            yield return PressAtItsCentre(play);
        }

        /// <summary>Presses the element at its centre, which a press there must reach, and waits until the screens are still.</summary>
        public IEnumerator PressAtItsCentre(VisualElement element) => PressWatching(element, () => { });

        /// <summary>
        /// Presses the element at its centre, which a press there must reach, and waits until the screens are still, with a
        /// look at the screens each frame of the wait (<see cref="UntilStillWatching"/>). When the press opened a level, its
        /// frames are timed as the level's open.
        /// </summary>
        public IEnumerator PressWatching(VisualElement element, Action eachFrame)
        {
            if (Stopped)
            {
                yield break;
            }

            Option<GameSession> before = SessionInPlay();
            _clock.Mark();
            yield return Tap(element, new PanelPoint(element.worldBound.center));
            yield return UntilStillWatching(eachFrame);
            if (!Stopped && Game.Navigator.Screen is AppScreen.Playing playing && !(before.TryGet(out GameSession? earlier) && ReferenceEquals(earlier, playing.Session)))
            {
                KeepTheFrames(FrameMoment.LevelOpen, playing.Index);
            }
        }

        /// <summary>
        /// From the owner's home screen, where their save starts (Q179), presses LEVELS at the left of its bar, after which
        /// the level list must show. Records a failed check when the home, the plate or the list does not show.
        /// </summary>
        public IEnumerator FromTheOwnersHomeToTheList()
        {
            if (!Expect(ShownScreen.Home))
            {
                yield break;
            }

            if (!Game.HomesLevelsPlate().TryGet(out PlateButton? levels))
            {
                Fail("press", "the owner's home shows no LEVELS plate; the plates shown read: " + string.Join(" | ", Game.PlateWords()));
                yield break;
            }

            yield return PressAtItsCentre(levels);
            Expect(ShownScreen.LevelList);
        }

        /// <summary>Presses the play screen's Home, at the left of its top bar: over a level the player can give up, the leave card comes.</summary>
        public IEnumerator PressTheTopBarsHome()
        {
            if (Stopped)
            {
                yield break;
            }

            if (!Game.TopBarPlates().TryGet(out IReadOnlyList<PlateButton>? plates))
            {
                Fail("press", "the play screen shows no top bar of Home, the level, the rules and Restart");
                yield break;
            }

            yield return PressAtItsCentre(plates[0]);
        }

        /// <summary>Presses the play screen's Restart, at the right of its top bar: the level starts again with a new attempt, in play.</summary>
        public IEnumerator PressTheTopBarsRestart()
        {
            if (Stopped)
            {
                yield break;
            }

            if (!Game.TopBarPlates().TryGet(out IReadOnlyList<PlateButton>? plates))
            {
                Fail("press", "the play screen shows no top bar of Home, the level, the rules and Restart");
                yield break;
            }

            yield return PressAtItsCentre(plates[plates.Count - 1]);
            if (Expect(ShownScreen.InPlay) && Game.Navigator.Screen is AppScreen.Playing playing && playing.Session.MovesMade.Value != 0)
            {
                Fail("restart", "the top bar's Restart left " + Number(playing.Session.MovesMade.Value) + " moves made, not a new attempt");
            }
        }

        /// <summary>
        /// Types the text into the field as the phone's keyboard leaves it: a tap on the field, which must reach it, then the
        /// field's value set to the text, as the keyboard's input sets it; then waits until the screens are still.
        /// </summary>
        public IEnumerator TypeInto(TextField field, string text)
        {
            if (Stopped)
            {
                yield break;
            }

            yield return Tap(field, new PanelPoint(field.worldBound.center));
            if (Stopped)
            {
                yield break;
            }

            field.value = text;
            yield return UntilStill();
        }

        /// <summary>
        /// Sends the piece out as a player does in the play screen's control mode: in Drag mode a press at its centre, dragged
        /// toward its nose past the slide's arming, and let go; in Tap mode a tap at its centre. Then waits until the screens
        /// are still.
        /// </summary>
        public IEnumerator Slide(PieceId piece, Facing facing)
        {
            if (Stopped)
            {
                yield break;
            }

            _clock.Mark();
            PlayView play = Game.Host.Play;
            LotScene scene = play.Scene;
            if (!(BoardCheck.FigureInTheLot(scene, piece) is { } figure))
            {
                Fail("move", "piece " + Number(piece.Value) + " is not in the lot to send out");
                yield break;
            }

            var centre = new Vector2(figure.X, figure.Y);
            var from = new PanelPoint(scene.LocalToWorld(centre));
            if (play.SlideBy == SlideBy.Tap)
            {
                yield return Tap(figure, from);
                yield return UntilStill();
                yield break;
            }

            if (!Reaches(figure, from))
            {
                yield break;
            }

            PanelAim aim = PanelAim.Of(Game.Panel);
            Vector2 toward = DirectionOf(facing);
            _finger.Down(aim.TouchAt(from));
            yield return Frames(FramesPerTouch);
            for (int step = 1; step <= SlideSteps; step++)
            {
                Vector2 along = centre + (toward * (SlideLength * step / SlideSteps));
                _finger.MoveTo(aim.TouchAt(new PanelPoint(scene.LocalToWorld(along))));
                yield return Frames(FramesPerTouch);
            }

            _finger.Up();
            yield return Frames(FramesPerTouch);
            yield return UntilStill();
        }

        /// <summary>Taps the piece at its centre, as a player picks the cover that Insight lifts, and waits until the screens are still.</summary>
        public IEnumerator TapThePiece(PieceId piece)
        {
            if (Stopped)
            {
                yield break;
            }

            LotScene scene = Game.Host.Play.Scene;
            if (!(BoardCheck.FigureInTheLot(scene, piece) is { } figure))
            {
                Fail("press", "piece " + Number(piece.Value) + " is not in the lot to press");
                yield break;
            }

            yield return Tap(figure, new PanelPoint(scene.LocalToWorld(new Vector2(figure.X, figure.Y))));
            yield return UntilStill();
        }

        /// <summary>
        /// The checks after a move of the level in play: the session's position is the one the bot's plan reached, the lot
        /// shows that position, and while the level is in play each piece in the lot takes a press at its centre. After the
        /// move that won, the lot shows no position: its win replay drops every piece back in under the win card.
        /// </summary>
        public void CheckTheMove(LotLevel level, LotState position, LotState expected, Outcome outcome)
        {
            if (Stopped)
            {
                return;
            }

            if (position != expected)
            {
                Fail("position", "the session's position is " + BoardCheck.Describe(level, position) + ", not the plan's " + BoardCheck.Describe(level, expected));
                return;
            }

            if (outcome is Outcome.Won)
            {
                return;
            }

            if (BoardCheck.Differences(Game.Host.Play.Scene, level, position).TryGet(out string? differences))
            {
                Fail("board", differences);
                return;
            }

            if (Game.Shown() == ShownScreen.InPlay)
            {
                CheckTheLotTakesPresses(level);
            }
        }

        /// <summary>Times the frames since the last move began as the level's fail: the move that failed, until the fail card was still.</summary>
        public void TimeTheFail(int level)
        {
            if (!Stopped)
            {
                KeepTheFrames(FrameMoment.Fail, level);
            }
        }

        public void Fail(string check, string what) =>
            Leg.Failed(new FailedCheck(check, Move, _game.TryGet(out GameOnScreen? game) ? Option.Some(game.Shown()) : Option.None<ShownScreen>(), what, Option.None<string>()));

        /// <summary>Gives the game its devices, its log and its own save folder back; a second call does nothing.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _finger.Dispose();
            _log.Dispose();
            _clock.Remove();
            GameRoot.SaveFolderForTests = null;
        }

        /// <summary>The direction the piece's nose points in the stage, y down, as the stage slides a piece.</summary>
        private static Vector2 DirectionOf(Facing facing) => facing switch
        {
            Facing.North => new Vector2(0f, -1f),
            Facing.South => new Vector2(0f, 1f),
            Facing.East => new Vector2(1f, 0f),
            Facing.West => new Vector2(-1f, 0f),
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "A piece faces no other way."),
        };

        private static IEnumerator Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                yield return null;
            }
        }

        private static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Describe(VisualElement? element) =>
            element is null ? "nothing" : element.GetType().Name + (element.GetClasses().Any() ? " (" + string.Join(" ", element.GetClasses()) + ")" : string.Empty);

        private IEnumerator LoadMain()
        {
            _game = Option.None<GameOnScreen>();
            AsyncOperation? loading = SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            if (loading is null)
            {
                Fail("load", "the " + MainScene + " scene could not be loaded");
                yield break;
            }

            yield return loading;
            yield return null;
            _game = GameOnScreen.InScene();
            if (!_game.HasValue)
            {
                Fail("load", "the " + MainScene + " scene holds no game screens");
                yield break;
            }

            yield return UntilStill();
        }

        /// <summary>
        /// Sets the run's control mode in the game's settings, as the settings screen does, when the leg's start slides by
        /// another. The save keeps it, a fresh install's in the first save its code screen writes, so each later launch
        /// applies it.
        /// </summary>
        private void BeginInTheRunsControlMode()
        {
            if (Stopped)
            {
                return;
            }

            PlaySettings settings = Game.Navigator.Settings;
            if (settings.SlideBy != ControlMode)
            {
                Game.Host.ScriptChangeSettings(settings.WithSlideBy(ControlMode));
            }
        }

        /// <summary>The session of the level in play; None on any other screen.</summary>
        private Option<GameSession> SessionInPlay() =>
            Game.Navigator.Screen is AppScreen.Playing playing ? Option.Some(playing.Session) : Option.None<GameSession>();

        /// <summary>Records the frames since the step began as the moment's on the level; a failed check when the clock timed none.</summary>
        private void KeepTheFrames(FrameMoment moment, int level)
        {
            IReadOnlyList<float> frames = _clock.Since();
            if (frames.Count == 0)
            {
                Fail("frames", "the clock timed no frame of the " + (moment == FrameMoment.Fail ? "fail" : "open") + " of level " + Number(level));
                return;
            }

            Leg.Timed(new TimedFrames(moment, level, frames));
        }

        /// <summary>A tap at the point, which must reach the element: down, and up where it went down.</summary>
        private IEnumerator Tap(VisualElement element, PanelPoint at)
        {
            if (!Reaches(element, at))
            {
                yield break;
            }

            _finger.Down(PanelAim.Of(Game.Panel).TouchAt(at));
            yield return Frames(FramesPerTouch);
            _finger.Up();
            yield return Frames(FramesPerTouch);
        }

        /// <summary>Records a failed check unless a press at the point reaches the element; says whether it does.</summary>
        private bool Reaches(VisualElement element, PanelPoint at)
        {
            VisualElement? picked = Game.Panel.Pick(at.Value);
            if (picked == element || (picked is not null && element.Contains(picked)))
            {
                return true;
            }

            Fail("press", "a press on " + Describe(element) + " at its centre reaches " + Describe(picked));
            return false;
        }

        private void CheckTheStep()
        {
            CheckTheLog();
            if (!Stopped)
            {
                CheckSomethingTakesAPress();
            }

            if (!Stopped)
            {
                CheckTheSave();
            }
        }

        private void CheckTheLog()
        {
            List<string> errors = _log.TakeErrors();
            if (errors.Count > 0)
            {
                Fail("log", string.Join(" | ", errors));
            }
        }

        /// <summary>No screen is left that takes no press, as a dim or a card left over everything would: some pressable takes one at its centre.</summary>
        private void CheckSomethingTakesAPress()
        {
            IPanel panel = Game.Panel;
            List<VisualElement> pressables = Elements.ShownWithClass(Game.Host, StyleNames.Pressable);
            pressables.AddRange(Elements.ShownWithClass(Game.Host, StyleNames.Tile));
            pressables.AddRange(Game.Host.Query<TextField>().ToList().Where(Elements.IsShown));
            if (!pressables.Any(element => Elements.TakesAPressAtItsCentre(element, panel)))
            {
                Fail("presses", "nothing shown takes a press: " + Number(pressables.Count) + " pressable elements are each covered at their centres");
            }
        }

        private void CheckTheLotTakesPresses(LotLevel level)
        {
            LotScene scene = Game.Host.Play.Scene;
            IPanel panel = Game.Panel;
            var covered = new List<string>();
            for (int index = 0; index < level.VehicleCount; index++)
            {
                if (BoardCheck.FigureInTheLot(scene, new PieceId((byte)index)) is { } figure)
                {
                    VisualElement? picked = panel.Pick(scene.LocalToWorld(new Vector2(figure.X, figure.Y)));
                    if (!(picked == figure || (picked is not null && figure.Contains(picked))))
                    {
                        covered.Add(Number(index) + " by " + Describe(picked));
                    }
                }
            }

            if (covered.Count > 0)
            {
                Fail("presses", "pieces in the lot do not take a press at their centres: " + string.Join(", ", covered));
            }
        }

        /// <summary>The save on disk is the one the navigator keeps: the same player and gold, once the navigator has a player.</summary>
        private void CheckTheSave()
        {
            if (!Game.Navigator.Player.TryGet(out TestPlayer? player))
            {
                return;
            }

            if (!BotSaves.Read(_folder).TryGet(out TestSave? save))
            {
                Fail("save", "the leg's folder holds no save the game can read, while the game plays for a " + (player is TestPlayer.Tester ? "tester" : "owner"));
                return;
            }

            if (!save.Player.Equals(player))
            {
                Fail("save", "the save is another player's than the one the game plays for");
                return;
            }

            if (!save.Gold.Equals(Game.Navigator.Gold))
            {
                Fail("save", "the save holds " + Number(save.Gold.Value) + " gold where the game shows " + Number(Game.Navigator.Gold.Value));
            }
        }
    }
}
