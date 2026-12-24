using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Pictures;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The simulated rewarded ad, watched to its end as a player does, on the fail card or on the card of the lives: a press
    /// on its plate, then its card, which must count the ad's seconds down.
    /// </summary>
    internal static class AdWatch
    {
        /// <summary>The seconds the ad counts down, as its card shows them, one a second.</summary>
        private static readonly string[] Countdown = { "5", "4", "3", "2", "1" };

        /// <summary>Presses the one shown plate of these words, and watches the ad it plays.</summary>
        public static IEnumerator Watch(BotPlayer bot, string words)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!bot.Game.PlateReading(words).TryGet(out PlateButton? plate))
            {
                bot.Fail("press", "no one plate reads \"" + words + "\"; the plates shown read: " + string.Join(" | ", bot.Game.PlateWords()));
                yield break;
            }

            yield return Watch(bot, plate);
        }

        /// <summary>Presses the plate, and watches the ad it plays.</summary>
        public static IEnumerator Watch(BotPlayer bot, PlateButton plate)
        {
            var counted = new List<string>();
            yield return bot.PressWatching(plate, () =>
            {
                if (bot.Game.TextShown(StyleNames.AdCountdown).TryGet(out string? shown) && (counted.Count == 0 || counted[counted.Count - 1] != shown))
                {
                    counted.Add(shown);
                }
            });
            if (!bot.Stopped && !counted.SequenceEqual(Countdown))
            {
                bot.Fail("ad", "the ad's card counted " + string.Join(" ", counted) + ", not " + string.Join(" ", Countdown));
            }
        }
    }
}
