using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The level a tester's home screen offers, checked as a player reads it: its line, "LEVEL 6 OF 91", and the navigator's
    /// next level behind it; and kept, when the save opens the same level and both hold after the app starts again.
    /// </summary>
    internal static class HomeCheck
    {
        /// <summary>Records a failed check unless the home screen shows and offers the level; says whether it does.</summary>
        public static bool Offers(BotPlayer bot, LevelNumber level, string when)
        {
            if (!bot.Expect(ShownScreen.Home) || !(bot.Game.Navigator.Screen is AppScreen.Home home))
            {
                return false;
            }

            if (!home.Next.TryGet(out LevelNumber next) || next.Value != level.Value)
            {
                bot.Fail("home", when + " the home screen offers " + LevelOf(home.Next) + ", not level " + Number(level.Value));
                return false;
            }

            string line = Copy.Caps(Copy.HomeLine(level, home.Levels));
            List<string> shown = bot.Game.TextsShown(StyleNames.LevelsHead);
            if (!shown.Contains(line))
            {
                bot.Fail("home", when + " the home screen's levels head reads \"" + string.Join(" | ", shown) + "\", not \"" + line + "\"");
                return false;
            }

            return true;
        }

        /// <summary>The home screen offers the level, the save opens it, and both hold after the app starts again, with the save unchanged.</summary>
        public static IEnumerator OffersKept(BotPlayer bot, LevelNumber level, string when)
        {
            if (!Offers(bot, level, when))
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? kept) || kept.Next.Value != level.Value)
            {
                bot.Fail("save", when + " the save does not open level " + Number(level.Value));
                yield break;
            }

            yield return bot.Restart();
            if (!Offers(bot, level, when + ", after a restart,"))
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? restarted) || !restarted.Equals(kept))
            {
                bot.Fail("restart", when + " the save changed when the app started again");
            }
        }

        private static string LevelOf(Option<LevelNumber> level) => level.TryGet(out LevelNumber number) ? "level " + Number(number.Value) : "no level";

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
