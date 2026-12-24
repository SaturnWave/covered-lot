using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleMeta;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The choices on a fail's card, as a player makes them, each through its plate, and what each must do. A rescue's plate
    /// reads as the game's own picture of the card words it (FailCardPicture), so the bot presses what the navigator offers;
    /// the leg checks first that the card offers what it planned the fail for. When the survey asks whose fault the fail was,
    /// which it does for a player whose play data is logged, the choice waits for its answer, and the bot gives it.
    /// </summary>
    internal static class FailCardChoices
    {
        /// <summary>The bot's answer when the survey asks as it takes an offer: My mistake.</summary>
        public const SelfBlameAnswer AnswerAtAnOffer = SelfBlameAnswer.MyMistake;

        /// <summary>RETRY: the level again from its start, in a new session.</summary>
        public static IEnumerator Retry(BotPlayer bot, SelfBlameAnswer answer)
        {
            yield return bot.Press(RetryWords(bot));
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
            yield return bot.Press(RetryWords(bot));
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

            yield return TakeTheBay(bot, Option.None<PaidOption>());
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

            yield return TakeTheBay(bot, Option.Some(option));
        }

        /// <summary>
        /// A rewind the fail screen sells, of the moves given, for gold or for the ad: taken, the gold goes down by its
        /// price, or the ad plays its countdown first and the card comes again with the rewind it brought; the attempt goes
        /// on in play at the position the moves back left.
        /// </summary>
        public static IEnumerator TakeTheRewind(BotPlayer bot, PaidOption option, MoveCount moves)
        {
            if (!Sells(bot, option) || !(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                yield break;
            }

            Gold gold = bot.Game.Navigator.Gold;
            if (IsAd(option))
            {
                yield return WatchTheAd(bot);
                if (!TheAdBroughtARewind(bot))
                {
                    yield break;
                }
            }

            if (!PlateOfTheRewind(bot, moves).TryGet(out PlateButton? plate))
            {
                yield break;
            }

            GameSession session = playing.Session;
            int movesMade = session.MovesMade.Value;
            yield return bot.PressAtItsCentre(plate);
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
                FailChoices.EarnedRewind => "the rewind an ad brought",
                FailChoices.Screen screen => "a fail screen selling " + (screen.Paid.Count == 0 ? "nothing" : string.Join(", ", screen.Paid.Select(option => option.ToString()))),
                _ => "choices of no kind the bot knows",
            }
            : "no choices shown";

        /// <summary>The longest rewind that the card on show offers, up to the moves given.</summary>
        public static MoveCount LongestRewindUpTo(BotPlayer bot, MoveCount moves) =>
            RescueOf<RescuePicture.Rewind>(bot).TryGet(out RescuePicture.Rewind? rewind)
                ? rewind.Lengths.Select(length => length.Moves).Last(length => length.Value <= moves.Value)
                : moves;

        private static IEnumerator TakeTheBay(BotPlayer bot, Option<PaidOption> option)
        {
            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                yield break;
            }

            GameSession session = playing.Session;
            int bays = session.State.Capacity.Value;
            Gold gold = bot.Game.Navigator.Gold;
            yield return option.TryGet(out PaidOption paid) && IsAd(paid) ? WatchTheAd(bot) : PressTheBay(bot);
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

        private static IEnumerator PressTheBay(BotPlayer bot)
        {
            if (TheCardHas(bot, out RescuePicture.OneMoreBay? bay))
            {
                yield return bot.Press(string.Join(" ", bay.OneMore, bay.Bay, WordsOf(bay.Terms)));
            }
        }

        private static IEnumerator WatchTheAd(BotPlayer bot)
        {
            if (TheCardHas(bot, out RescuePicture.WatchAnAd? ad))
            {
                yield return AdWatch.Watch(bot, string.Join(" ", ad.Watch, ad.AnAd, ad.Brings));
            }
        }

        /// <summary>Whether the fail card came again after an ad with the rewind that it brought; a failed check unless it did.</summary>
        private static bool TheAdBroughtARewind(BotPlayer bot)
        {
            if (!bot.Expect(ShownScreen.FailCard))
            {
                return false;
            }

            if (bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.EarnedRewind)
            {
                return true;
            }

            bot.Fail("ad", "the ad for a rewind left the card with " + ChoicesOf(bot.Game.Navigator.FailShown));
            return false;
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

        /// <summary>The rescue of this kind, as the game's picture of the card on show has it; None where the card has none.</summary>
        private static Option<TRescue> RescueOf<TRescue>(BotPlayer bot)
            where TRescue : RescuePicture
        {
            if (FailCardPicture.Of(bot.Game.Navigator).TryGet(out FailCardPicture? picture))
            {
                foreach (TRescue rescue in picture.Rescues.OfType<TRescue>())
                {
                    return Option.Some(rescue);
                }
            }

            return Option.None<TRescue>();
        }

        /// <summary>Records a failed check unless the card on show has a rescue of this kind; says whether it does.</summary>
        private static bool TheCardHas<TRescue>(BotPlayer bot, [NotNullWhen(true)] out TRescue? rescue)
            where TRescue : RescuePicture
        {
            bool has = RescueOf<TRescue>(bot).TryGet(out rescue);
            if (!has)
            {
                bot.Fail("offer", "the fail card's picture has no " + typeof(TRescue).Name);
            }

            return has;
        }

        /// <summary>The plate of the rewind's length: the card shows a plate for each length of its picture, in the picture's order.</summary>
        private static Option<PlateButton> PlateOfTheRewind(BotPlayer bot, MoveCount moves)
        {
            if (!TheCardHas(bot, out RescuePicture.Rewind? rewind))
            {
                return Option.None<PlateButton>();
            }

            List<PlateButton> plates = bot.Game.RewindLengthPlates();
            string shown = string.Join(" ", plates.Select(plate => Elements.WordsOf(plate.Face)));
            string expected = string.Join(" ", rewind.Lengths.Select(length => length.Label));
            int place = rewind.Lengths.Select(length => length.Moves.Value).ToList().IndexOf(moves.Value);
            if (shown != expected || place < 0)
            {
                bot.Fail("offer", "the rewind's plates read \"" + shown + "\" where the card's picture has \"" + expected + "\", and one of " + Number(moves.Value) + " was wanted");
                return Option.None<PlateButton>();
            }

            return Option.Some(plates[place]);
        }

        /// <summary>The words of RETRY's plate, which beside a rescue says that it is free.</summary>
        private static string RetryWords(BotPlayer bot) =>
            FailCardPicture.Of(bot.Game.Navigator).TryGet(out FailCardPicture? picture) && picture.Rescues.Count > 0
                ? picture.Retry + " " + picture.RetryCost
                : Copy.Caps(Copy.Retry);

        private static string WordsOf(RescueTerms terms) => terms switch
        {
            RescueTerms.Free free => free.Words,
            RescueTerms.ForGold forGold => forGold.Worth.TryGet(out string? worth) ? forGold.Price + " " + worth : forGold.Price,
            _ => throw new System.ArgumentOutOfRangeException(nameof(terms), "The fail card has no other terms."),
        };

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
