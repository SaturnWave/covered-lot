using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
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
    /// the move and the screen, and stops the leg: every later step of the leg does nothing.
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
        private Option<LegRecord> _leg = Option.None<LegRecord>();
        private Option<GameOnScreen> _game = Option.None<GameOnScreen>();
        private string _folder = string.Empty;

        private BotPlayer(BotFinger finger, LogWatch log, int seed, BotProfileId profile)
        {
            _finger = finger;
            _log = log;
            Seed = seed;
            Profile = profile;
        }

        public int Seed { get; }

        /// <summary>The engine's bot that chooses the moves.</summary>
        public BotProfileId Profile { get; }

        /// <summary>The move of the level in play the bot is at, which failed checks carry; None between levels.</summary>
        public Option<int> Move { get; set; } = Option.None<int>();

        public LegRecord Leg => _leg.TryGet(out LegRecord? leg) ? leg : throw new InvalidOperationException("The bot plays no leg now.");

        /// <summary>Whether a check of the leg failed, which stops it.</summary>
        public bool Stopped => !Leg.Passed;

        public GameOnScreen Game => _game.TryGet(out GameOnScreen? game) ? game : throw new InvalidOperationException("No game is loaded.");

        /// <summary>The game of the Main scene the bot loaded last; None while a load is under way, and after one that failed.</summary>
        public Option<GameOnScreen> LoadedGame => _game;

        /// <summary>The leg's own folder, where the game keeps its save and play data while the leg plays.</summary>
        public string Folder => _folder;

        public static BotPlayer Start(int seed, BotProfileId profile) => new(BotFinger.Add(), LogWatch.Start(), seed, profile);

        /// <summary>The run number of an attempt, which keys the bot's stream for it.</summary>
        public int RunOf(int attempt) => checked((Seed * RunsPerSeed) + attempt);

        /// <summary>Starts the leg in its own new folder, with the files of the start, and loads the Main scene over them.</summary>
        public IEnumerator BeginLeg(BotLeg leg, string folder, BotStart start)
        {
            _leg = Option.Some(new LegRecord(leg));
            Move = Option.None<int>();
            _folder = folder;
            BotSaves.Prepare(folder, start);
            GameRoot.SaveFolderForTests = folder;
            yield return LoadMain();
        }

        /// <summary>Ends the leg, with a last look at the log, and gives its record.</summary>
        public LegRecord EndLeg()
        {
            LegRecord leg = Leg;
            if (leg.Passed)
            {
                CheckTheLog();
            }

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
        public IEnumerator UntilStill()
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
        public IEnumerator UntilShown(ShownScreen screen)
        {
            if (Stopped)
            {
                yield break;
            }

            float waited = 0f;
            while (Game.Shown() != screen)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
                if (waited > LongestWait)
                {
                    Fail("screen", "the " + screen.ToString() + " screen did not show within " + Number(LongestWait) + " seconds");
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

            yield return Tap(plate, new PanelPoint(plate.worldBound.center));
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

        public void Fail(string check, string what) =>
            Leg.Failed(new FailedCheck(check, Move, _game.TryGet(out GameOnScreen? game) ? Option.Some(game.Shown()) : Option.None<ShownScreen>(), what, Option.None<string>()));

        public void Dispose()
        {
            _finger.Dispose();
            _log.Dispose();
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
