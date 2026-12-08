using System;
using System.Collections;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLot.Bot
{
    /// <summary>
    /// Plays the listed level in play to its end through the screens, with the moves of the engine's bot: the bot plans the
    /// attempt from the session's position, and the finger plays each move of the plan on the lot. After each move the
    /// session must have reached the position the plan did, and the lot must show it; after the last, the card of the
    /// plan's end must come, the win card or the fail card. The level is recorded in the leg, won or failed, with its moves.
    /// </summary>
    internal static class LevelPlay
    {
        public static IEnumerator ToTheEnd(BotPlayer bot, int attempt)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing) || !playing.Session.Entry.Slot.HasValue)
            {
                bot.Fail("level", "no listed level is in play for the bot to play");
                yield break;
            }

            if (!bot.Game.Navigator.Player.TryGet(out TestPlayer? player))
            {
                bot.Fail("level", "a level is in play with no player");
                yield break;
            }

            GameSession session = playing.Session;
            LotLevel level = session.Entry.Level;
            int run = bot.RunOf(attempt);
            if (!LevelBot.For(session.Entry, TestForms.PackOf(player.Form), bot.Profile, run).TryGet(out LevelBot? levelBot))
            {
                bot.Fail("bot", BotNames.Of(bot.Profile) + " finds no par path to play on level " + Number(playing.Index));
                yield break;
            }

            BotRun<LotState, Exit, ExitRejection> plan = levelBot.PlanFrom(session.State);
            var expected = new Attempt<LotState, Exit, ExitRejection>(new JamRules(level), session.State, PlayMode.Campaign);
            for (int step = 0; step < plan.Steps.Count && !bot.Stopped; step++)
            {
                Exit move = plan.Steps[step].Move;
                bot.Move = Option.Some(session.MovesMade.Value + 1);
                yield return bot.Slide(move.Piece, level.VehicleOf(move.Piece).Facing);
                if (!(expected.Move(move) is StepResult<ExitRejection>.Done))
                {
                    bot.Fail("plan", "the plan's move of piece " + Number(move.Piece.Value) + " is not legal where the plan played it");
                    yield break;
                }

                bot.CheckTheMove(level, session.State, expected.Current, expected.Outcome);
            }

            if (!CardAtTheEnd(plan.EndReason).TryGet(out ShownScreen card))
            {
                bot.Fail("bot", BotNames.Of(bot.Profile) + " stopped with level " + Number(playing.Index) + " in play: " + BotNames.Of(plan.EndReason));
                yield break;
            }

            yield return bot.UntilShown(card);
            if (!bot.Stopped)
            {
                LevelEnd end = session.Outcome is Outcome.Won ? LevelEnd.Won : LevelEnd.Failed;
                bot.Leg.Played(new LevelPlayed(playing.Index, bot.Profile, run, end, session.MovesMade.Value));
            }

            bot.Move = Option.None<int>();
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
    }
}
