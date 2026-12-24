using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Bot;

namespace CoveredLot.Bot
{
    /// <summary>How a level the bot played ended.</summary>
    internal enum LevelEnd
    {
        Won,
        Failed,
    }

    /// <summary>A level the bot played: its number, the bot and the run that chose the moves, how it ended, and the moves made.</summary>
    internal sealed class LevelPlayed
    {
        public LevelPlayed(int level, BotProfileId bot, int run, LevelEnd end, int moves)
        {
            Level = level;
            Bot = bot;
            Run = run;
            End = end;
            Moves = moves;
        }

        public int Level { get; }

        public BotProfileId Bot { get; }

        public int Run { get; }

        public LevelEnd End { get; }

        public int Moves { get; }
    }

    /// <summary>
    /// When the bot times the frames: as a level opens, from the press that opens it until it is still in play; and at a
    /// fail, from the move that fails until the fail card is still.
    /// </summary>
    internal enum FrameMoment
    {
        LevelOpen,
        Fail,
    }

    /// <summary>
    /// The frames of one moment the bot timed: which moment, on which level, and the time of each frame in milliseconds, at
    /// least one. On the phone they show the hitches a player sees; in the editor they say little.
    /// </summary>
    internal sealed class TimedFrames
    {
        /// <summary>A frame longer than two of the game's 60 a second, which a player sees as a hitch.</summary>
        public const float LongFrame = 2000f / 60f;

        public TimedFrames(FrameMoment moment, int level, IReadOnlyList<float> milliseconds)
        {
            if (milliseconds.Count == 0)
            {
                throw new ArgumentException("A timed moment has one frame at least.", nameof(milliseconds));
            }

            Moment = moment;
            Level = level;
            Milliseconds = milliseconds;
        }

        public FrameMoment Moment { get; }

        public int Level { get; }

        public IReadOnlyList<float> Milliseconds { get; }

        public float Longest => Milliseconds.Max();

        /// <summary>The frames longer than <see cref="LongFrame"/>.</summary>
        public int LongFrames => Milliseconds.Count(time => time > LongFrame);
    }

    /// <summary>
    /// A check that failed: which, at which move of the level in play (None between levels), on which screen (None when no
    /// game was loaded), what was wrong, and the screenshot taken then, if any.
    /// </summary>
    internal sealed class FailedCheck
    {
        public FailedCheck(string check, Option<int> move, Option<ShownScreen> screen, string what, Option<string> picture)
        {
            Check = check;
            Move = move;
            Screen = screen;
            What = what;
            Picture = picture;
        }

        public string Check { get; }

        public Option<int> Move { get; }

        public Option<ShownScreen> Screen { get; }

        public string What { get; }

        public Option<string> Picture { get; }

        /// <summary>The same failed check with the screenshot taken of it.</summary>
        public FailedCheck WithPicture(string picture) => new(Check, Move, Screen, What, Option.Some(picture));
    }

    /// <summary>
    /// Who played a leg, as its folder kept them when it ended: the save's player, a tester by their code or the owner,
    /// with the form; and the play data's answer, which says whether their play was logged to the outbox in the leg's
    /// folder, which nothing sends on.
    /// </summary>
    internal sealed class LegPlayer
    {
        public LegPlayer(Option<TestPlayer> player, Option<PlayDataConsent> answer)
        {
            Player = player;
            Answer = answer;
        }

        /// <summary>The save's player; None when the folder kept no save the game can read.</summary>
        public Option<TestPlayer> Player { get; }

        /// <summary>The play data's answer; None when the folder kept none the game can read.</summary>
        public Option<PlayDataConsent> Answer { get; }

        /// <summary>Whether the player answered "Send my play data", so the game logged their play to the folder's outbox.</summary>
        public bool Sends => Answer.TryGet(out PlayDataConsent? answer) && answer is PlayDataConsent.Sending;

        /// <summary>The player as the report names them: "tester K7Q2MU on form B, sends play data (kept in the leg's folder)".</summary>
        public string Text() => PlayerText() + ", " + AnswerText();

        private static string PackName(ShippedPack pack) => pack switch
        {
            ShippedPack.FormA => "form A",
            ShippedPack.FormB => "form B",
            ShippedPack.Campaign => "the campaign",
            _ => throw new ArgumentOutOfRangeException(nameof(pack), pack, "The game ships no other pack."),
        };

        private string PlayerText()
        {
            if (!Player.TryGet(out TestPlayer? player))
            {
                return "no save";
            }

            return player switch
            {
                TestPlayer.Tester tester => "tester " + tester.Code.Text + " on " + PackName(tester.Pack),
                TestPlayer.Owner owner => "the owner on " + PackName(owner.Pack),
                TestPlayer.StorePlayer => "a player of the store's version",
                _ => throw new ArgumentOutOfRangeException(nameof(player), player, "Unknown player: the family is closed."),
            };
        }

        private string AnswerText()
        {
            if (!Answer.TryGet(out PlayDataConsent? answer))
            {
                return "no answer to the play data's question";
            }

            return answer switch
            {
                PlayDataConsent.Sending => "sends play data (kept in the leg's folder)",
                PlayDataConsent.NotSending => "plays without sending",
                PlayDataConsent.Withdrawn => "withdrew from sending",
                _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "The play data's question has no other answer."),
            };
        }
    }

    /// <summary>
    /// What one leg did: the levels it played, the frames it timed as levels opened and at fails, every check that failed,
    /// and, once it ended, who played it. A leg stops at its first failed check.
    /// </summary>
    internal sealed class LegRecord
    {
        private readonly List<LevelPlayed> _levels = new();
        private readonly List<TimedFrames> _frames = new();
        private readonly List<FailedCheck> _failures = new();
        private Option<LegPlayer> _player = Option.None<LegPlayer>();

        public LegRecord(BotLeg leg) => Leg = leg;

        public BotLeg Leg { get; }

        /// <summary>Who played the leg, as its folder kept them when it ended; a leg not ended yet has none to give.</summary>
        public LegPlayer Player => _player.TryGet(out LegPlayer? player) ? player : throw new InvalidOperationException("The leg has not ended.");

        public IReadOnlyList<LevelPlayed> Levels => _levels;

        public IReadOnlyList<TimedFrames> Frames => _frames;

        public IReadOnlyList<FailedCheck> Failures => _failures;

        public bool Passed => _failures.Count == 0;

        public void Played(LevelPlayed level) => _levels.Add(level);

        public void Timed(TimedFrames frames) => _frames.Add(frames);

        public void Failed(FailedCheck check) => _failures.Add(check);

        /// <summary>Ends the record with who played the leg.</summary>
        public void PlayedBy(LegPlayer player) => _player = Option.Some(player);

        /// <summary>Gives the leg's first failed check, the one that stopped it, the screenshot taken of the screen it left.</summary>
        public void PictureTheStop(string picture)
        {
            if (_failures.Count == 0)
            {
                throw new InvalidOperationException("A leg that passed has no stop to picture.");
            }

            _failures[0] = _failures[0].WithPicture(picture);
        }
    }

    /// <summary>
    /// The bot run's report: the settings line that repeats the run and the build it played in, then each leg with who
    /// played it, the levels it played, its wins and fails by bot, its frame times as levels opened and at fails, and every
    /// failed check with its move and screen, and last the exception that ended the run, if one did. It passes when every
    /// leg passed and none did; the run's exit code says so.
    /// </summary>
    internal sealed class BotReport
    {
        private readonly List<LegRecord> _legs = new();

        /// <summary>The exception that ended the run, with its stack; None while none has.</summary>
        private Option<string> _thrown = Option.None<string>();

        public BotReport(BotRunSettings settings, string build)
        {
            Settings = settings;
            Build = build;
        }

        public BotRunSettings Settings { get; }

        /// <summary>The build the run played in: the game's version, and the editor or a development build with Unity's id for it.</summary>
        public string Build { get; }

        /// <summary>The legs that ended, in the order played.</summary>
        public IReadOnlyList<LegRecord> Legs => _legs;

        public bool Passed => _legs.Count > 0 && _legs.All(leg => leg.Passed) && !_thrown.HasValue;

        public BotExit Exit => Passed ? BotExit.Passed : BotExit.CheckFailed;

        /// <summary>Adds a leg that has ended.</summary>
        public void Add(LegRecord leg) => _legs.Add(leg);

        /// <summary>Records the exception that ended the run where it was, which fails it.</summary>
        public void Threw(string exception) => _thrown = Option.Some(exception);

        public string Text()
        {
            var text = new StringBuilder();
            text.Append("Covered Lot bot run: ").Append(Settings.Line()).Append('\n');
            text.Append("build: ").Append(Build).Append('\n');
            foreach (LegRecord leg in _legs)
            {
                AppendLeg(text, leg);
            }

            if (_thrown.TryGet(out string? exception))
            {
                text.Append("the run ended on an exception: ").Append(exception).Append('\n');
            }

            int failures = _legs.Sum(leg => leg.Failures.Count);
            text.Append("result: ").Append(Passed ? "PASSED" : "FAILED").Append(", ").Append(Counted(_legs.Count, "leg", "legs")).Append(", ")
                .Append(Counted(failures, "failed check", "failed checks")).Append('\n');
            return text.ToString();
        }

        private static void AppendLeg(StringBuilder text, LegRecord leg)
        {
            text.Append("leg ").Append(BotLegs.NameOf(leg.Leg)).Append(": ").Append(leg.Passed ? "passed" : "FAILED").Append('\n');
            text.Append("  player: ").Append(leg.Player.Text()).Append('\n');
            foreach (IGrouping<BotProfileId, LevelPlayed> byBot in leg.Levels.GroupBy(level => level.Bot))
            {
                text.Append("  ").Append(BotNames.Of(byBot.Key)).Append(": ").Append(Counted(byBot.Count(), "level played", "levels played")).Append(", ")
                    .Append(Number(byBot.Count(level => level.End == LevelEnd.Won))).Append(" won, ")
                    .Append(Number(byBot.Count(level => level.End == LevelEnd.Failed))).Append(" failed\n");
            }

            foreach (LevelPlayed level in leg.Levels)
            {
                text.Append("  Level ").Append(Number(level.Level)).Append(", ").Append(BotNames.Of(level.Bot)).Append(" run ")
                    .Append(Number(level.Run)).Append(": ").Append(EndOf(level.End)).Append(" after ").Append(Counted(level.Moves, "move", "moves")).Append('\n');
            }

            AppendFrames(text, leg, FrameMoment.LevelOpen);
            AppendFrames(text, leg, FrameMoment.Fail);
            foreach (FailedCheck check in leg.Failures)
            {
                text.Append("  failed check ").Append(check.Check)
                    .Append(check.Move.TryGet(out int move) ? ", move " + Number(move) : string.Empty)
                    .Append(", screen ").Append(check.Screen.TryGet(out ShownScreen screen) ? screen.ToString() : "none loaded").Append(": ").Append(check.What)
                    .Append(check.Picture.TryGet(out string? picture) ? " (screenshot " + picture + ")" : string.Empty)
                    .Append('\n');
            }
        }

        /// <summary>
        /// The frames timed at the moment: a line with how many moments were timed, the longest frame and its level, and
        /// the long frames in all; then a line for each moment that had a long frame.
        /// </summary>
        private static void AppendFrames(StringBuilder text, LegRecord leg, FrameMoment moment)
        {
            List<TimedFrames> timed = leg.Frames.Where(frames => frames.Moment == moment).ToList();
            if (timed.Count == 0)
            {
                return;
            }

            TimedFrames slowest = timed.OrderByDescending(frames => frames.Longest).First();
            text.Append("  frames ").Append(MomentsOf(moment)).Append(": ").Append(Number(timed.Count)).Append(" timed, the longest ")
                .Append(Milliseconds(slowest.Longest)).Append(" (Level ").Append(Number(slowest.Level)).Append("), ")
                .Append(Counted(timed.Sum(frames => frames.LongFrames), "frame", "frames")).Append(" over ").Append(Milliseconds(TimedFrames.LongFrame)).Append('\n');
            foreach (TimedFrames frames in timed.Where(frames => frames.LongFrames > 0))
            {
                text.Append("    Level ").Append(Number(frames.Level)).Append(' ').Append(MomentOf(moment)).Append(": ").Append(Number(frames.LongFrames))
                    .Append(" of ").Append(Counted(frames.Milliseconds.Count, "frame", "frames")).Append(" over ").Append(Milliseconds(TimedFrames.LongFrame))
                    .Append(", the longest ").Append(Milliseconds(frames.Longest)).Append('\n');
            }
        }

        private static string MomentsOf(FrameMoment moment) => moment switch
        {
            FrameMoment.LevelOpen => "as levels open",
            FrameMoment.Fail => "at fails",
            _ => throw new ArgumentOutOfRangeException(nameof(moment), moment, "The bot times frames at no other moment."),
        };

        private static string MomentOf(FrameMoment moment) => moment switch
        {
            FrameMoment.LevelOpen => "open",
            FrameMoment.Fail => "fail",
            _ => throw new ArgumentOutOfRangeException(nameof(moment), moment, "The bot times frames at no other moment."),
        };

        private static string Milliseconds(float value) => value.ToString("0.0", CultureInfo.InvariantCulture) + " ms";

        private static string EndOf(LevelEnd end) => end switch
        {
            LevelEnd.Won => "won",
            LevelEnd.Failed => "failed",
            _ => throw new ArgumentOutOfRangeException(nameof(end), end, "A level the bot played ends in no other way."),
        };

        /// <summary>The count and its noun, the singular when the count is one.</summary>
        private static string Counted(int count, string one, string many) => Number(count) + " " + (count == 1 ? one : many);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The bot run's exit code: 0 when every check passed, 1 when one failed, 2 when the run was asked for wrongly.</summary>
    internal enum BotExit
    {
        Passed = 0,
        CheckFailed = 1,
        UsageError = 2,
    }
}
