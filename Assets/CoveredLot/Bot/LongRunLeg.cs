using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The long run (P12's gate, P13 item 1): a tester who sends play data plays their form's levels in turn as a player
    /// does, from Level 1 or the level the run starts from to the form's last, each until the bot wins it, with RETRY on
    /// each fail's card past whatever the card offers and NEXT LEVEL on each win's card. The last level's win card offers
    /// HOME in its place, and home then shows every level played; home and the save keep that after the app starts again,
    /// and the save keeps stars for every level. The tester's play is logged to the outbox in the leg's own folder, from
    /// which tools/validate-records.sh reads the records.
    /// </summary>
    internal static class LongRunLeg
    {
        public static IEnumerator Play(BotPlayer bot, string folder, LevelNumber from)
        {
            yield return bot.BeginLeg(BotLeg.LongRun, folder, Option.Some(BotSaves.SendingTesterAt(bot.Tester, from)));
            if (!HomeCheck.Offers(bot, from, "at the start") || !(bot.Game.Navigator.Screen is AppScreen.Home home))
            {
                yield break;
            }

            int levels = home.Levels;
            yield return bot.Press(Copy.Caps(Copy.Play));
            for (int level = from.Value; level <= levels && !bot.Stopped; level++)
            {
                yield return LevelPlay.UntilWon(bot);
                yield return bot.Press(Copy.Caps(level < levels ? Copy.NextLevel : Copy.Home));
            }

            yield return HomeCheck.AllPlayedKept(bot, levels, "after the form's last level was won,");
            EveryLevelHasStars(bot, levels);
        }

        /// <summary>Records a failed check unless the save keeps stars for every level of the form.</summary>
        private static void EveryLevelHasStars(BotPlayer bot, int levels)
        {
            if (bot.Stopped)
            {
                return;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? save))
            {
                bot.Fail("save", "after the long run the leg's folder holds no save the game can read");
                return;
            }

            var missing = new List<string>();
            for (int level = 1; level <= levels; level++)
            {
                if (!save.Stars.Of(new LevelNumber(level)).HasValue)
                {
                    missing.Add(Number(level));
                }
            }

            if (missing.Count > 0)
            {
                bot.Fail("stars", "the save keeps no stars for levels " + string.Join(", ", missing));
            }
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
