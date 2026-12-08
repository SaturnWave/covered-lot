using System.Collections;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The concede leg (P12 item 6's checks 3 and 4): the tester at Level 5 opens the leave card with the top bar's Home while
    /// the level is in play, the card saying that Give up opens the next level, and gives the level up there: the home
    /// screen offers Level 6 at once, the save opens it, and both hold after the app starts again. Then Level 6 fails, and
    /// the fail card's HOME, then the leave card's HOME, keep it for later: the home screen offers Level 6 again, at once
    /// and after a restart.
    /// </summary>
    internal static class ConcedeLeg
    {
        private static readonly LevelNumber Five = new(5);

        private static readonly LevelNumber Six = new(6);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Concede, folder, BotStart.TesterAtLevelFive);
            if (!HomeCheck.Offers(bot, Five, "at the start"))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            yield return bot.PressTheTopBarsHome();
            if (!bot.Expect(ShownScreen.LeaveCard))
            {
                yield break;
            }

            if (!bot.Game.WordsOfTheCard(ShownScreen.LeaveCard).Contains(Copy.GiveUpLine))
            {
                bot.Fail("leave", "the leave card over the tester's next level does not say \"" + Copy.GiveUpLine + "\"");
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.GiveUp));
            yield return HomeCheck.OffersKept(bot, Six, "after Level 5 was given up,");
            yield return bot.Press(Copy.Caps(Copy.Play));
            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            yield return LevelPlay.ToAFail(bot, 1, WantedFail.Any);
            yield return FailCardChoices.Leave(bot);
            yield return bot.Press(Copy.Caps(Copy.Home));
            yield return HomeCheck.OffersKept(bot, Six, "after Level 6 failed and was left for later,");
        }
    }
}
