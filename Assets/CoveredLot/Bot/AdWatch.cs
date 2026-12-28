using System;
using System.Collections;
using CoveredLot.Core;

namespace CoveredLot.Bot
{
    /// <summary>
    /// A rewarded ad watched to its reward as a player does, from the fail card or from the card of the lives: a press on its
    /// plate, the test ad over the whole game until it says that the reward is theirs, and CLOSE.
    /// </summary>
    internal static class AdWatch
    {
        /// <summary>Presses the one shown plate of these words, and watches the ad it plays.</summary>
        public static IEnumerator Watch(BotPlayer bot, string words)
        {
            yield return bot.Press(words);
            if (!bot.Expect(ShownScreen.TestAd))
            {
                yield break;
            }

            string says = bot.Game.WordsOfTheAd;
            if (!says.Contains(Copy.TestAdReward, StringComparison.Ordinal))
            {
                bot.Fail("ad", "the ad has played and says: " + says);
                yield break;
            }

            yield return bot.Press(Copy.CloseWord);
        }
    }
}
