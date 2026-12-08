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
    /// The long run: a tester's install, past its code, plays the levels in turn from Level 1 as a player does, each until
    /// the bot wins it, with RETRY on each fail's card past whatever the card offers and NEXT LEVEL on each win's card. After
    /// the levels the run asks for, the top bar's Home and the leave card's HOME go home, which offers the next level, and
    /// the save keeps stars for each level played, before and after the app starts again.
    /// </summary>
    internal static class LongRunLeg
    {
        public static IEnumerator Play(BotPlayer bot, string folder, int levels)
        {
            yield return bot.BeginLeg(BotLeg.LongRun, folder, BotStart.Tester);
            if (!HomeCheck.Offers(bot, new LevelNumber(1), "at the start") || !TheFormHas(bot, levels))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            for (int level = 1; level <= levels && !bot.Stopped; level++)
            {
                yield return LevelPlay.UntilWon(bot);
                yield return bot.Press(Copy.Caps(Copy.NextLevel));
            }

            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            yield return bot.PressTheTopBarsHome();
            if (!bot.Expect(ShownScreen.LeaveCard))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Home));
            yield return HomeCheck.OffersKept(bot, new LevelNumber(levels + 1), "after " + Number(levels) + " levels were won,");
            EveryLevelHasStars(bot, levels);
        }

        /// <summary>Records a failed check unless the tester's form has a level after the ones the run asks for; says whether it has.</summary>
        private static bool TheFormHas(BotPlayer bot, int levels)
        {
            if (bot.Game.Navigator.Screen is AppScreen.Home home && levels < home.Levels)
            {
                return true;
            }

            bot.Fail("levels", "the run asks for " + Number(levels) + " levels, and the tester's form has no level after them");
            return false;
        }

        /// <summary>Records a failed check unless the save keeps stars for every level the run won.</summary>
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
