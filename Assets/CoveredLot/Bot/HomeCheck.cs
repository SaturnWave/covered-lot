using System;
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
    /// What a tester's home screen shows, checked as a player reads it: the level it offers, with its line, "LEVEL 6 OF 91",
    /// and the navigator's next level behind it; or, once the form is played to its end, no level and the line "ALL 91
    /// PLAYED". Either is kept when the save holds it too and both hold after the app starts again.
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

            return ReadsTheLine(bot, Copy.Caps(Copy.HomeLine(level, home.Levels)), when);
        }

        /// <summary>
        /// Records a failed check unless the home screen shows every level of the form played: no level offered, and the
        /// line that says so; says whether it does.
        /// </summary>
        public static bool AllPlayed(BotPlayer bot, int levels, string when)
        {
            if (!bot.Expect(ShownScreen.Home) || !(bot.Game.Navigator.Screen is AppScreen.Home home))
            {
                return false;
            }

            if (home.Next.HasValue || home.Levels != levels)
            {
                bot.Fail("home", when + " the home screen offers " + LevelOf(home.Next) + " of " + Number(home.Levels) + ", not all " + Number(levels) + " levels played");
                return false;
            }

            return ReadsTheLine(bot, Copy.AllPlayedLine(levels), when);
        }

        /// <summary>The home screen offers the level, the save opens it, and both hold after the app starts again, with the save unchanged.</summary>
        public static IEnumerator OffersKept(BotPlayer bot, LevelNumber level, string when) =>
            Kept(bot, when, at => Offers(bot, level, at), save => save.Next.Value == level.Value, "the save does not open level " + Number(level.Value));

        /// <summary>The home screen shows every level played, the save opens none of the form, and both hold after the app starts again, with the save unchanged.</summary>
        public static IEnumerator AllPlayedKept(BotPlayer bot, int levels, string when) =>
            Kept(bot, when, at => AllPlayed(bot, levels, at), save => save.Next.Value > levels, "the save still opens a level of the form");

        /// <summary>
        /// The home screen shows what it should, the save holds what it should, and after the app starts again the home
        /// screen shows it again with the save unchanged.
        /// </summary>
        private static IEnumerator Kept(BotPlayer bot, string when, Func<string, bool> homeShows, Func<TestSave, bool> saveHolds, string saveDoesNot)
        {
            if (!homeShows(when))
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? kept) || !saveHolds(kept))
            {
                bot.Fail("save", when + " " + saveDoesNot);
                yield break;
            }

            yield return bot.Restart();
            if (!homeShows(when + ", after a restart,"))
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? restarted) || !restarted.Equals(kept))
            {
                bot.Fail("restart", when + " the save changed when the app started again");
            }
        }

        /// <summary>Records a failed check unless the home screen's levels head reads the line; says whether it does.</summary>
        private static bool ReadsTheLine(BotPlayer bot, string line, string when)
        {
            List<string> shown = bot.Game.TextsShown(StyleNames.LevelsHead);
            if (!shown.Contains(line))
            {
                bot.Fail("home", when + " the home screen's levels head reads \"" + string.Join(" | ", shown) + "\", not \"" + line + "\"");
                return false;
            }

            return true;
        }

        private static string LevelOf(Option<LevelNumber> level) => level.TryGet(out LevelNumber number) ? "level " + Number(number.Value) : "no level";

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
