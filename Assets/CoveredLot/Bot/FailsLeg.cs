using System;
using System.Collections;
using System.Globalization;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The fails leg: the tester at Level 5, whose fails show the onboarding's cards (P10), plays for each card in turn.
    /// <list type="number">
    /// <item>A near miss offers the free spare, which the save counts at once. Taken, the attempt goes on with one more bay
    /// and takes a move; the top bar's Restart then starts the level again.</item>
    /// <item>A fail one more bay would not win offers RETRY only. Its HOME brings the leave card, saying that Give up opens
    /// the next level; BACK brings the same card again, and RETRY starts a new attempt.</item>
    /// <item>A second near miss offers the second free spare, which the save counts; RETRY passes it by.</item>
    /// <item>A third near miss offers RETRY only, as the onboarding gives two spares. HOME and the leave card's GIVE UP give
    /// the level up: the home screen offers Level 6, at once and after the app starts again.</item>
    /// </list>
    /// </summary>
    internal static class FailsLeg
    {
        private static readonly LevelNumber Five = new(5);

        private static readonly LevelNumber Six = new(6);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Fails, folder, BotStart.TesterAtLevelFive);
            if (!HomeCheck.Offers(bot, Five, "at the start"))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            yield return LevelPlay.ToAFail(bot, 1, WantedFail.NearMiss);
            FreeSparesHad(bot, 1);
            yield return FailCardChoices.TakeTheFreeSpare(bot);
            yield return LevelPlay.OneMoveOn(bot, 1);
            yield return bot.PressTheTopBarsRestart();

            yield return LevelPlay.ToAFail(bot, 2, WantedFail.NoNearMiss);
            Offers(bot, "a fail one more bay would not win", choices => choices is FailChoices.RetryOnly);
            yield return FailCardChoices.Leave(bot);
            if (!bot.Stopped && !bot.Game.WordsOfTheCard(ShownScreen.LeaveCard).Contains(Copy.GiveUpLine))
            {
                bot.Fail("leave", "the leave card over the tester's next level does not say \"" + Copy.GiveUpLine + "\"");
            }

            yield return FailCardChoices.BackToTheFail(bot);
            yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);

            yield return LevelPlay.ToAFail(bot, 3, WantedFail.NearMiss);
            Offers(bot, "the second near miss", choices => choices is FailChoices.FreeSpare);
            FreeSparesHad(bot, 2);
            yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);

            yield return LevelPlay.ToAFail(bot, 4, WantedFail.NearMiss);
            Offers(bot, "a near miss after the two free spares", choices => choices is FailChoices.RetryOnly);
            yield return FailCardChoices.Leave(bot);
            yield return bot.Press(Copy.Caps(Copy.GiveUp));
            yield return HomeCheck.OffersKept(bot, Six, "after the fail of Level 5 was given up,");
        }

        /// <summary>Records a failed check unless the fail card offers the choices the fail was planned for.</summary>
        private static void Offers(BotPlayer bot, string fail, Func<FailChoices, bool> expected)
        {
            if (!bot.Stopped && !(bot.Game.Navigator.FailShown.TryGet(out FailChoices? choices) && expected(choices)))
            {
                bot.Fail("offer", "the card of " + fail + " shows " + FailCardChoices.ChoicesOf(bot.Game.Navigator.FailShown));
            }
        }

        /// <summary>The save keeps the free spares the cards have shown: the onboarding counts one as soon as its card shows.</summary>
        private static void FreeSparesHad(BotPlayer bot, int count)
        {
            if (bot.Stopped)
            {
                return;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? save))
            {
                bot.Fail("save", "the leg's folder holds no save the game can read after the card of a near miss");
                return;
            }

            if (save.FreeSpares != count)
            {
                bot.Fail("save", "the save keeps " + Number(save.FreeSpares) + " free spares had, not " + Number(count));
            }
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
