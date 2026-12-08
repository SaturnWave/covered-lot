using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// Plays the listed level in play through the screens: to the attempt's end with the moves of the engine's bot, which
    /// plans from the session's position, or from the attempt's start to a fail of the kind a leg wants, or to a win with
    /// the stars it wants, with the moves the fail planner or the win planner finds. The finger plays each move on the lot;
    /// after each the session must have reached the position the moves did, and the lot must show it; after the last, the
    /// card of the end must come, the win card or the fail card. The level is recorded in the leg, won or failed, with the
    /// moves made.
    /// </summary>
    internal static class LevelPlay
    {
        /// <summary>The attempts the bot may take at a level before the leg records that it never won: a bot that plans wins a listed level in one or two.</summary>
        public const int MostAttempts = 10;

        /// <summary>
        /// Plays the level in play until the bot wins it: each attempt to its end with the attempt's run of the bot, and
        /// RETRY on each fail's card, the survey answered with My mistake when it asks. The win card shows at the end; the leg
        /// fails when the bot has not won in <see cref="MostAttempts"/> attempts.
        /// </summary>
        public static IEnumerator UntilWon(BotPlayer bot)
        {
            for (int attempt = 1; !bot.Stopped; attempt++)
            {
                if (attempt > MostAttempts)
                {
                    bot.Fail("win", "the bot did not win " + LevelNamed(bot) + " in " + Number(MostAttempts) + " attempts");
                    yield break;
                }

                if (attempt > 1)
                {
                    yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);
                }

                if (!bot.Expect(ShownScreen.InPlay))
                {
                    yield break;
                }

                yield return ToTheEnd(bot, attempt);
                if (bot.Leg.Levels.Count > 0 && bot.Leg.Levels[bot.Leg.Levels.Count - 1].End == LevelEnd.Won)
                {
                    yield break;
                }
            }
        }

        /// <summary>
        /// Plays, from the start of the attempt in play, moves that win it with the stars the leg wants, which the win planner
        /// finds with the attempt's run of the bot's stream; the win card must come.
        /// </summary>
        public static IEnumerator ToAWin(BotPlayer bot, int attempt, StarRating wanted)
        {
            if (!LevelAtItsStart(bot).TryGet(out LevelInPlayNow? now))
            {
                yield break;
            }

            int run = bot.RunOf(attempt);
            if (!WinPlanner.Plan(now.Session.Entry, now.Pack, bot.Profile, run, now.Session.State, wanted).TryGet(out IReadOnlyList<Exit>? moves))
            {
                bot.Fail("plan", "no " + WinPlanner.NameOf(wanted) + " lies within " + Number(LineSearch.MostPositions) + " positions of level " + Number(now.Index));
                yield break;
            }

            yield return TheMoves(bot, now, moves);
            yield return TheEnd(bot, now, run, ShownScreen.WinCard);
        }

        /// <summary>The level in play as the report names it: "level 4", or "the level" while none is listed in play.</summary>
        public static string LevelNamed(BotPlayer bot) =>
            bot.Game.Navigator.Screen is AppScreen.Playing playing && playing.Session.Entry.Slot.HasValue ? "level " + Number(playing.Index) : "the level";

        /// <summary>Plays the bot's moves from the position the attempt is in to its end, for the attempt's run of the bot.</summary>
        public static IEnumerator ToTheEnd(BotPlayer bot, int attempt)
        {
            if (!LevelInPlay(bot).TryGet(out LevelInPlayNow? now))
            {
                yield break;
            }

            int run = bot.RunOf(attempt);
            if (!LevelBot.For(now.Session.Entry, now.Pack, bot.Profile, run).TryGet(out LevelBot? levelBot))
            {
                bot.Fail("bot", BotNames.Of(bot.Profile) + " finds no par path to play on level " + Number(now.Index));
                yield break;
            }

            BotRun<LotState, Exit, ExitRejection> plan = levelBot.PlanFrom(now.Session.State);
            var moves = new List<Exit>();
            for (int step = 0; step < plan.Steps.Count; step++)
            {
                moves.Add(plan.Steps[step].Move);
            }

            yield return TheMoves(bot, now, moves);
            if (!CardAtTheEnd(plan.EndReason).TryGet(out ShownScreen card))
            {
                bot.Fail("bot", BotNames.Of(bot.Profile) + " stopped with level " + Number(now.Index) + " in play: " + BotNames.Of(plan.EndReason));
                yield break;
            }

            yield return TheEnd(bot, now, run, card);
        }

        /// <summary>
        /// Plays, from the start of the attempt in play, moves that fail it as the leg wants, which the fail planner finds
        /// with the attempt's run of the bot's stream; the fail card must come.
        /// </summary>
        public static IEnumerator ToAFail(BotPlayer bot, int attempt, WantedFail wanted)
        {
            if (!LevelAtItsStart(bot).TryGet(out LevelInPlayNow? now))
            {
                yield break;
            }

            int run = bot.RunOf(attempt);
            if (!FailPlanner.Plan(now.Session.Entry, now.Pack, bot.Profile, run, now.Session.State, wanted).TryGet(out IReadOnlyList<Exit>? moves))
            {
                bot.Fail("plan", "no fail of the kind " + FailPlanner.NameOf(wanted) + " lies within " + Number(LineSearch.MostPositions) + " positions of level " + Number(now.Index));
                yield break;
            }

            yield return TheMoves(bot, now, moves);
            yield return TheEnd(bot, now, run, ShownScreen.FailCard);
        }

        /// <summary>
        /// The first move of the bot's plan from the position the attempt is in, when the level stays in play after it: an
        /// attempt that went on after a spare or a rewind must take a move on the lot laid out again. Nothing is played when
        /// that move would end the attempt, so a leg that goes on from here meets no card it did not plan.
        /// </summary>
        public static IEnumerator OneMoveOn(BotPlayer bot, int attempt)
        {
            if (!LevelInPlay(bot).TryGet(out LevelInPlayNow? now))
            {
                yield break;
            }

            if (!LevelBot.For(now.Session.Entry, now.Pack, bot.Profile, bot.RunOf(attempt)).TryGet(out LevelBot? levelBot))
            {
                bot.Fail("bot", BotNames.Of(bot.Profile) + " finds no par path to play on level " + Number(now.Index));
                yield break;
            }

            BotRun<LotState, Exit, ExitRejection> plan = levelBot.PlanFrom(now.Session.State);
            if (plan.Steps.Count == 0)
            {
                yield break;
            }

            Exit move = plan.Steps[0].Move;
            var rules = new JamRules(now.Session.Entry.Level);
            if (rules.TryApply(now.Session.State, move) is MoveResult<LotState, ExitRejection>.Applied applied && rules.Evaluate(applied.Next) is Outcome.InPlay)
            {
                yield return TheMoves(bot, now, new[] { move });
            }

            bot.Move = Option.None<int>();
        }

        /// <summary>Plays the moves on the lot one by one, each checked against the attempt the moves make from the session's position.</summary>
        private static IEnumerator TheMoves(BotPlayer bot, LevelInPlayNow now, IReadOnlyList<Exit> moves)
        {
            LotLevel level = now.Session.Entry.Level;
            var expected = new Attempt<LotState, Exit, ExitRejection>(new JamRules(level), now.Session.State, PlayMode.Campaign);
            for (int step = 0; step < moves.Count && !bot.Stopped; step++)
            {
                Exit move = moves[step];
                bot.Move = Option.Some(now.Session.MovesMade.Value + 1);
                yield return bot.Slide(move.Piece, level.VehicleOf(move.Piece).Facing);
                if (!(expected.Move(move) is StepResult<ExitRejection>.Done))
                {
                    bot.Fail("plan", "the planned move of piece " + Number(move.Piece.Value) + " is not legal where it was played");
                    yield break;
                }

                bot.CheckTheMove(level, now.Session.State, expected.Current, expected.Outcome);
            }
        }

        /// <summary>
        /// The card of the end must come; then the level is recorded in the leg, won or failed, with its moves, and a fail's
        /// frames are timed.
        /// </summary>
        private static IEnumerator TheEnd(BotPlayer bot, LevelInPlayNow now, int run, ShownScreen card)
        {
            yield return bot.UntilShown(card);
            if (!bot.Stopped)
            {
                LevelEnd end = now.Session.Outcome is Outcome.Won ? LevelEnd.Won : LevelEnd.Failed;
                bot.Leg.Played(new LevelPlayed(now.Index, bot.Profile, run, end, now.Session.MovesMade.Value));
                if (end == LevelEnd.Failed)
                {
                    bot.TimeTheFail(now.Index);
                }
            }

            bot.Move = Option.None<int>();
        }

        /// <summary>The listed level in play at the start of an attempt, for a plan from there; None, with a failed check, otherwise.</summary>
        private static Option<LevelInPlayNow> LevelAtItsStart(BotPlayer bot)
        {
            if (!LevelInPlay(bot).TryGet(out LevelInPlayNow? now))
            {
                return Option.None<LevelInPlayNow>();
            }

            if (now.Session.MovesMade.Value != 0)
            {
                bot.Fail("level", "a plan starts at the attempt's start, but " + Number(now.Session.MovesMade.Value) + " moves are made on level " + Number(now.Index));
                return Option.None<LevelInPlayNow>();
            }

            return Option.Some(now);
        }

        /// <summary>The listed level in play and the pack its player plays; None, with a failed check, when there is none.</summary>
        private static Option<LevelInPlayNow> LevelInPlay(BotPlayer bot)
        {
            if (bot.Stopped)
            {
                return Option.None<LevelInPlayNow>();
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing) || !playing.Session.Entry.Slot.HasValue)
            {
                bot.Fail("level", "no listed level is in play for the bot to play");
                return Option.None<LevelInPlayNow>();
            }

            if (!bot.Game.Navigator.Player.TryGet(out TestPlayer? player))
            {
                bot.Fail("level", "a level is in play with no player");
                return Option.None<LevelInPlayNow>();
            }

            return Option.Some(new LevelInPlayNow(playing.Index, playing.Session, TestForms.PackOf(player.Form)));
        }

        /// <summary>The card the play screen shows at the end of the bot's run; None for a run the bot stopped with the level in play, at a cycle or its move cap.</summary>
        private static Option<ShownScreen> CardAtTheEnd(BotEndReason reason) => reason switch
        {
            BotEndReason.Won => Option.Some(ShownScreen.WinCard),
            BotEndReason.NoLegalMove or BotEndReason.SlotsFull => Option.Some(ShownScreen.FailCard),
            BotEndReason.Cycle or BotEndReason.StepCap => Option.None<ShownScreen>(),
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "A bot run ends in no other way."),
        };

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>The listed level in play: its index, its session, and the pack of the player's form, which keys the bot's streams.</summary>
        private sealed class LevelInPlayNow
        {
            public LevelInPlayNow(int index, GameSession session, PackId pack)
            {
                Index = index;
                Session = session;
                Pack = pack;
            }

            public int Index { get; }

            public GameSession Session { get; }

            public PackId Pack { get; }
        }
    }
}
