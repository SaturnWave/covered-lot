using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleMeta;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The choices on a fail's card, as a player makes them, each through its plate, and what each must do. A row's plate
    /// reads as the game's own picture of the card words it (FailCardPicture), so the bot presses the row the navigator
    /// offers; the leg checks first that the card offers what it planned the fail for. When the survey asks whose fault the
    /// fail was, which it does for a player whose play data is logged, the choice waits for its answer, and the bot gives it.
    /// </summary>
    internal static class FailCardChoices
    {
        /// <summary>The bot's answer when the survey asks as it takes an offer: My mistake.</summary>
        public const SelfBlameAnswer AnswerAtAnOffer = SelfBlameAnswer.MyMistake;

        /// <summary>The seconds the simulated ad counts down, as its card shows them, one a second.</summary>
        private static readonly string[] AdCountdown = { "5", "4", "3", "2", "1" };

        /// <summary>RETRY: the level again from its start, in a new session.</summary>
        public static IEnumerator Retry(BotPlayer bot, SelfBlameAnswer answer)
        {
            yield return bot.Press(Copy.Caps(Copy.Retry));
            yield return AnswerTheSurvey(bot, answer);
            if (!bot.Stopped && bot.Expect(ShownScreen.InPlay) && bot.Game.Navigator.Screen is AppScreen.Playing playing && playing.Session.MovesMade.Value != 0)
            {
                bot.Fail("retry", "RETRY left " + Number(playing.Session.MovesMade.Value) + " moves made, not a new attempt");
            }
        }

        /// <summary>
        /// RETRY for a player whose play is logged: the survey must ask, and the reply's plate, an answer's or SKIP's,
        /// makes the choice it waited on: a new attempt in play.
        /// </summary>
        public static IEnumerator RetryReplying(BotPlayer bot, string reply)
        {
            yield return bot.Press(Copy.Caps(Copy.Retry));
            if (!bot.Expect(ShownScreen.SurveyCard))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(reply));
            if (bot.Expect(ShownScreen.InPlay) && bot.Game.Navigator.Screen is AppScreen.Playing playing && playing.Session.MovesMade.Value != 0)
            {
                bot.Fail("retry", "RETRY with the reply \"" + reply + "\" left " + Number(playing.Session.MovesMade.Value) + " moves made, not a new attempt");
            }
        }

        /// <summary>HOME on the fail card: the leave card comes in its place.</summary>
        public static IEnumerator Leave(BotPlayer bot)
        {
            yield return bot.Press(Copy.Caps(Copy.Home));
            bot.Expect(ShownScreen.LeaveCard);
        }

        /// <summary>BACK on the leave card over a fail: the fail card comes again, with the same choices.</summary>
        public static IEnumerator BackToTheFail(BotPlayer bot)
        {
            Option<FailChoices> before = bot.Game.Navigator.FailShown;
            yield return bot.Press(Copy.Caps(Copy.Back));
            if (bot.Expect(ShownScreen.FailCard) && !SameChoices(before, bot.Game.Navigator.FailShown))
            {
                bot.Fail("leave", "BACK brought the fail card again with other choices than it showed");
            }
        }

        /// <summary>
        /// The free spare of the onboarding: the card must offer it; taken, the attempt goes on in play with one more bay,
        /// and the bays the lot shows are checked with the next move.
        /// </summary>
        public static IEnumerator TakeTheFreeSpare(BotPlayer bot)
        {
            if (!(bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.FreeSpare))
            {
                bot.Fail("offer", "the fail card offers no free spare: " + ChoicesOf(bot.Game.Navigator.FailShown));
                yield break;
            }

            yield return TakeTheSpareRow(bot, Option.None<PaidOption>());
        }

        /// <summary>
        /// A spare the fail screen sells, for gold or for the ad: taken, the gold goes down by its price, or the ad plays
        /// its countdown first; the attempt goes on in play with one more bay.
        /// </summary>
        public static IEnumerator TakeTheSpare(BotPlayer bot, PaidOption option)
        {
            if (!Sells(bot, option))
            {
                yield break;
            }

            yield return TakeTheSpareRow(bot, Option.Some(option));
        }

        /// <summary>
        /// A rewind the fail screen sells, of the moves given, for gold or for the ad: taken, the gold goes down by its
        /// price, or the ad plays its countdown first; the attempt goes on in play at the position the moves back left.
        /// </summary>
        public static IEnumerator TakeTheRewind(BotPlayer bot, PaidOption option, MoveCount moves)
        {
            if (!Sells(bot, option) || !(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                yield break;
            }

            if (!PlateOfTheRewind(bot, option, moves).TryGet(out PlateButton? plate))
            {
                yield break;
            }

            GameSession session = playing.Session;
            int movesMade = session.MovesMade.Value;
            Gold gold = bot.Game.Navigator.Gold;
            yield return PressTheOffer(bot, plate, option);
            yield return AnswerTheSurvey(bot, AnswerAtAnOffer);
            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            if (session.MovesMade.Value != movesMade - moves.Value)
            {
                bot.Fail("rewind", "a rewind of " + Number(moves.Value) + " took the attempt from " + Number(movesMade) + " moves made to " + Number(session.MovesMade.Value));
                yield break;
            }

            PaidFor(bot, option, gold);
        }

        /// <summary>Whether the survey asks now; if it does, the bot's answer, which makes the choice it waited on.</summary>
        public static IEnumerator AnswerTheSurvey(BotPlayer bot, SelfBlameAnswer answer)
        {
            if (!bot.Stopped && bot.Game.Shown() == ShownScreen.SurveyCard)
            {
                yield return bot.Press(Copy.Caps(Copy.SurveyAnswer(answer)));
            }
        }

        /// <summary>The words of the fail's choices, for the report.</summary>
        public static string ChoicesOf(Option<FailChoices> shown) => shown.TryGet(out FailChoices? choices)
            ? choices switch
            {
                FailChoices.RetryOnly => "RETRY only",
                FailChoices.FreeSpare => "the free spare",
                FailChoices.Screen screen => "a fail screen selling " + (screen.Paid.Count == 0 ? "nothing" : string.Join(", ", screen.Paid.Select(option => option.ToString()))),
                _ => "choices of no kind the bot knows",
            }
            : "no choices shown";

        private static IEnumerator TakeTheSpareRow(BotPlayer bot, Option<PaidOption> option)
        {
            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing) || !RowOf(bot, option).TryGet(out OfferRowPicture? row))
            {
                yield break;
            }

            GameSession session = playing.Session;
            int bays = session.State.Capacity.Value;
            Gold gold = bot.Game.Navigator.Gold;
            yield return option.TryGet(out PaidOption paid)
                ? PressTheOffer(bot, row, paid)
                : bot.Press(PlateWordsOf(row));
            yield return AnswerTheSurvey(bot, AnswerAtAnOffer);
            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            if (session.State.Capacity.Value != bays + 1)
            {
                bot.Fail("spare", "the spare left the attempt " + Number(session.State.Capacity.Value) + " bays, not " + Number(bays + 1));
                yield break;
            }

            if (option.TryGet(out PaidOption bought))
            {
                PaidFor(bot, bought, gold);
            }
        }

        /// <summary>Presses an offer's plate; an ad's countdown is read while it plays, and must count the ad's seconds down.</summary>
        private static IEnumerator PressTheOffer(BotPlayer bot, OfferRowPicture row, PaidOption option)
        {
            if (!bot.Game.PlateReading(PlateWordsOf(row)).TryGet(out PlateButton? plate))
            {
                bot.Fail("press", "no one plate reads \"" + PlateWordsOf(row) + "\"; the plates shown read: " + string.Join(" | ", bot.Game.PlateWords()));
                yield break;
            }

            yield return PressTheOffer(bot, plate, option);
        }

        private static IEnumerator PressTheOffer(BotPlayer bot, PlateButton plate, PaidOption option)
        {
            if (!IsAd(option))
            {
                yield return bot.PressAtItsCentre(plate);
                yield break;
            }

            var counted = new List<string>();
            yield return bot.PressWatching(plate, () =>
            {
                if (bot.Game.TextShown(StyleNames.AdCountdown).TryGet(out string? shown) && (counted.Count == 0 || counted[counted.Count - 1] != shown))
                {
                    counted.Add(shown);
                }
            });
            if (!bot.Stopped && !counted.SequenceEqual(AdCountdown))
            {
                bot.Fail("ad", "the ad's card counted " + string.Join(" ", counted) + ", not " + string.Join(" ", AdCountdown));
            }
        }

        /// <summary>The gold after an option was taken: its price less for gold, the same for an ad; the save keeps it either way.</summary>
        private static void PaidFor(BotPlayer bot, PaidOption option, Gold before)
        {
            long price = option switch
            {
                PaidOption.SpareForGold => TestGold.SparePrice.Value,
                PaidOption.RewindForGold => TestGold.RewindPrice.Value,
                PaidOption.AdForSpare or PaidOption.AdForRewind => 0,
                _ => throw new System.ArgumentOutOfRangeException(nameof(option), option, "The fail screen sells no other option."),
            };
            Gold after = bot.Game.Navigator.Gold;
            if (after.Value != before.Value - price)
            {
                bot.Fail("gold", option.ToString() + " took the gold from " + before.Value.ToString(CultureInfo.InvariantCulture) + " to " + after.Value.ToString(CultureInfo.InvariantCulture) + ", not " + (before.Value - price).ToString(CultureInfo.InvariantCulture) + " less");
            }
        }

        /// <summary>Records a failed check unless the fail screen on show sells the option; says whether it does.</summary>
        private static bool Sells(BotPlayer bot, PaidOption option)
        {
            if (bot.Stopped)
            {
                return false;
            }

            if (bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.Screen screen && screen.Paid.Contains(option))
            {
                return true;
            }

            bot.Fail("offer", "the fail card does not sell " + option.ToString() + ": it shows " + ChoicesOf(bot.Game.Navigator.FailShown));
            return false;
        }

        /// <summary>The card's row of the option, or of the free spare for None, as the game's picture of the card has it.</summary>
        private static Option<OfferRowPicture> RowOf(BotPlayer bot, Option<PaidOption> option)
        {
            if (FailCardPicture.Of(bot.Game.Navigator).TryGet(out FailCardPicture? picture))
            {
                foreach (OfferRowPicture row in picture.Rows)
                {
                    if (row.Paid.Equals(option))
                    {
                        return Option.Some(row);
                    }
                }
            }

            bot.Fail("offer", "the fail card's picture has no row for " + (option.TryGet(out PaidOption paid) ? paid.ToString() : "the free spare"));
            return Option.None<OfferRowPicture>();
        }

        /// <summary>The plate of the rewind's length in the option's row: the rewind rows' lengths stand in the card's order.</summary>
        private static Option<PlateButton> PlateOfTheRewind(BotPlayer bot, PaidOption option, MoveCount moves)
        {
            if (!FailCardPicture.Of(bot.Game.Navigator).TryGet(out FailCardPicture? picture))
            {
                bot.Fail("offer", "no fail card's picture to find the rewind in");
                return Option.None<PlateButton>();
            }

            List<OfferRowPicture> rewinds = picture.Rows.Where(row => row.Lengths.Count > 0).ToList();
            int index = rewinds.FindIndex(row => row.Paid.Equals(Option.Some(option)));
            List<List<PlateButton>> shown = bot.Game.RewindLengthPlates();
            if (index < 0 || shown.Count != rewinds.Count || moves.Value < 1 || moves.Value > shown[index].Count)
            {
                bot.Fail("offer", "the card shows " + Number(shown.Count) + " rewind rows where its picture has " + Number(rewinds.Count) + ", or none of " + Number(moves.Value) + " moves for " + option.ToString());
                return Option.None<PlateButton>();
            }

            PlateButton plate = shown[index][moves.Value - 1];
            string words = Elements.WordsOf(plate.Face);
            string expected = rewinds[index].Lengths[moves.Value - 1].Label;
            if (words != expected)
            {
                bot.Fail("offer", "the rewind's plate for " + Number(moves.Value) + " moves reads \"" + words + "\", not \"" + expected + "\"");
                return Option.None<PlateButton>();
            }

            return Option.Some(plate);
        }

        /// <summary>A spare row's plate words: its words, and its price when it has one, as the card writes them.</summary>
        private static string PlateWordsOf(OfferRowPicture row) => Copy.Caps(row.Label) + (row.Price.Length > 0 ? " " + Copy.Caps(row.Price) : string.Empty);

        private static bool IsAd(PaidOption option) => option switch
        {
            PaidOption.AdForSpare or PaidOption.AdForRewind => true,
            PaidOption.SpareForGold or PaidOption.RewindForGold => false,
            _ => throw new System.ArgumentOutOfRangeException(nameof(option), option, "The fail screen sells no other option."),
        };

        private static bool SameChoices(Option<FailChoices> before, Option<FailChoices> after) => ChoicesOf(before) == ChoicesOf(after);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
