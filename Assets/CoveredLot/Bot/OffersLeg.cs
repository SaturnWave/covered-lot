using System.Collections;
using System.Globalization;
using System.Linq;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The offers leg: the tester at Level 12 with 1000 gold, both free spares had and the first game over, whose fails show
    /// the fail screen (P12 item 5), takes each of its options in turn, each from a fail planned for it. After each the
    /// attempt goes on and takes a move, and the top bar's Restart starts the level again, so that every fail is the first
    /// of its attempt and shows a screen of its own.
    /// <list type="number">
    /// <item>A near miss a rewind also wins: the screen sells the spare and the rewind for gold, and the ad grants the
    /// spare. The spare is bought for its 150 gold: one more bay.</item>
    /// <item>A fail only a rewind wins: the screen sells the rewind, and the ad grants it. The ad is watched, its card
    /// counting down from five, and the attempt goes one move back, for no gold.</item>
    /// <item>Another such fail: the rewind is bought for its 50 gold, two moves back where the attempt allows two.</item>
    /// <item>A near miss: the ad grants the spare, the game session's second ad.</item>
    /// <item>A fifth fail: the session has shown its four fail screens, so the card offers RETRY only.</item>
    /// </list>
    /// After the app starts again, the save keeps the gold the leg came down to: 800.
    /// </summary>
    internal static class OffersLeg
    {
        private static readonly LevelNumber Twelve = new(12);

        /// <summary>The gold the leg leaves: the start's, less a spare and a rewind bought for gold.</summary>
        private static readonly int GoldLeft = BotSaves.GoldAtLevelTwelve - TestGold.SparePrice.Value - TestGold.RewindPrice.Value;

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Offers, folder, BotStart.TesterAtLevelTwelve);
            if (!HomeCheck.Offers(bot, Twelve, "at the start"))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            yield return LevelPlay.ToAFail(bot, 1, WantedFail.NearMissAndRewind);
            Sells(bot, "a near miss a rewind wins too", PaidOption.SpareForGold, PaidOption.RewindForGold, PaidOption.AdForSpare);
            yield return FailCardChoices.TakeTheSpare(bot, PaidOption.SpareForGold);
            yield return OnThenAgain(bot, 1);

            yield return LevelPlay.ToAFail(bot, 2, WantedFail.RewindOnly);
            Sells(bot, "a fail only a rewind wins", PaidOption.RewindForGold, PaidOption.AdForRewind);
            yield return FailCardChoices.TakeTheRewind(bot, PaidOption.AdForRewind, new MoveCount(1));
            yield return OnThenAgain(bot, 2);

            yield return LevelPlay.ToAFail(bot, 3, WantedFail.RewindOnly);
            Sells(bot, "a second fail only a rewind wins", PaidOption.RewindForGold, PaidOption.AdForRewind);
            yield return FailCardChoices.TakeTheRewind(bot, PaidOption.RewindForGold, RewindUpTo(bot, 2));
            yield return OnThenAgain(bot, 3);

            yield return LevelPlay.ToAFail(bot, 4, WantedFail.NearMiss);
            SellsTheAdForTheSpare(bot);
            yield return FailCardChoices.TakeTheSpare(bot, PaidOption.AdForSpare);
            yield return OnThenAgain(bot, 4);

            yield return LevelPlay.ToAFail(bot, 5, WantedFail.Any);
            if (!bot.Stopped && !(bot.Game.Navigator.FailShown.TryGet(out FailChoices? fifth) && fifth is FailChoices.RetryOnly))
            {
                bot.Fail("offer", "the session's fifth fail shows " + FailCardChoices.ChoicesOf(bot.Game.Navigator.FailShown) + ", not RETRY only");
            }

            yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);
            yield return bot.Restart();
            yield return TheGoldIsKept(bot);
        }

        /// <summary>Records a failed check unless the fail card is a fail screen that sells the options, in order, and shows the player's gold.</summary>
        private static void Sells(BotPlayer bot, string fail, params PaidOption[] options)
        {
            if (bot.Stopped)
            {
                return;
            }

            if (!(bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.Screen screen && screen.Paid.SequenceEqual(options)))
            {
                bot.Fail("offer", "the card of " + fail + " shows " + FailCardChoices.ChoicesOf(bot.Game.Navigator.FailShown) + ", not a fail screen selling " + string.Join(", ", options.Select(option => option.ToString())));
                return;
            }

            ShowsTheGold(bot);
        }

        /// <summary>Records a failed check unless the fail card is a fail screen whose ad grants the spare.</summary>
        private static void SellsTheAdForTheSpare(BotPlayer bot)
        {
            if (!bot.Stopped && !(bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.Screen screen && screen.Paid.Contains(PaidOption.AdForSpare)))
            {
                bot.Fail("offer", "the card of a near miss, with an ad left in the session, shows " + FailCardChoices.ChoicesOf(bot.Game.Navigator.FailShown) + " and no ad for the spare");
                return;
            }

            ShowsTheGold(bot);
        }

        /// <summary>Records a failed check unless the fail screen's gold line reads the player's gold, as the game's picture of the card words it.</summary>
        private static void ShowsTheGold(BotPlayer bot)
        {
            if (!(FailCardPicture.Of(bot.Game.Navigator).TryGet(out FailCardPicture? picture) && picture.GoldLine.TryGet(out string? line)))
            {
                bot.Fail("gold", "the fail screen's picture has no gold line");
                return;
            }

            string expected = Copy.Caps(line);
            if (!bot.Game.TextShown(StyleNames.FailGold).TryGet(out string? shown) || shown != expected)
            {
                bot.Fail("gold", "the fail screen reads \"" + bot.Game.TextShown(StyleNames.FailGold).Or("no gold") + "\", not \"" + expected + "\"");
            }
        }

        /// <summary>The longest rewind the screen on show allows, up to the moves given.</summary>
        private static MoveCount RewindUpTo(BotPlayer bot, int moves) =>
            bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && choices is FailChoices.Screen screen
                ? new MoveCount(System.Math.Min(moves, screen.RewindLimit.Value))
                : new MoveCount(moves);

        /// <summary>The attempt the option let go on takes a move, and the top bar's Restart starts the level again.</summary>
        private static IEnumerator OnThenAgain(BotPlayer bot, int attempt)
        {
            yield return LevelPlay.OneMoveOn(bot, attempt);
            yield return bot.PressTheTopBarsRestart();
        }

        /// <summary>After the restart the home screen offers Level 12, and the game and its save keep the gold the leg left.</summary>
        private static IEnumerator TheGoldIsKept(BotPlayer bot)
        {
            if (!HomeCheck.Offers(bot, Twelve, "after the offers and a restart"))
            {
                yield break;
            }

            if (bot.Game.Navigator.Gold.Value != GoldLeft || !BotSaves.Read(bot.Folder).TryGet(out TestSave? save) || save.Gold.Value != GoldLeft)
            {
                bot.Fail("gold", "after a restart the game shows " + bot.Game.Navigator.Gold.Value.ToString(CultureInfo.InvariantCulture) + " gold, not the " + GoldLeft.ToString(CultureInfo.InvariantCulture) + " the leg left, or the save keeps other gold");
            }
        }
    }
}
