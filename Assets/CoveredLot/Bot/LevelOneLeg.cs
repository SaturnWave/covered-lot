using System.Collections;
using System.Globalization;
using System.Linq;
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
    /// The level-one leg: a tester's install, past its code, plays Level 1 from the home screen until the bot wins it,
    /// with RETRY on each fail's card. The win must be kept at once: the save opens Level 2 and holds the stars the win
    /// earned. After the app starts again, the home screen offers Level 2 with those stars, and the save is unchanged.
    /// </summary>
    internal static class LevelOneLeg
    {
        /// <summary>The attempts the bot may take at Level 1 before the leg records that it never won: a bot that plans wins it in one or two.</summary>
        private const int MostAttempts = 10;

        private static readonly LevelNumber LevelOne = new(1);

        private static readonly LevelNumber LevelTwo = new(2);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.LevelOne, folder, BotStart.Tester);
            if (!bot.Expect(ShownScreen.Home))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            for (int attempt = 1; !bot.Stopped && !LastLevelWon(bot); attempt++)
            {
                if (attempt > MostAttempts)
                {
                    bot.Fail("win", "the bot did not win Level 1 in " + MostAttempts.ToString(CultureInfo.InvariantCulture) + " attempts");
                    yield break;
                }

                if (attempt > 1)
                {
                    yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);
                }

                if (bot.Expect(ShownScreen.InPlay))
                {
                    yield return LevelPlay.ToTheEnd(bot, attempt);
                }
            }

            yield return TheWinIsKept(bot);
        }

        private static bool LastLevelWon(BotPlayer bot) => bot.Leg.Levels.Count > 0 && bot.Leg.Levels.Last().End == LevelEnd.Won;

        /// <summary>
        /// The win card's win is kept at once and after the app starts again: the save opens Level 2 and holds the stars of
        /// the win's peak against the level's par, and the home screen the app starts on shows that save.
        /// </summary>
        private static IEnumerator TheWinIsKept(BotPlayer bot)
        {
            if (bot.Stopped || !(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                yield break;
            }

            StarRating earned = Stars.For(playing.Session.Peak, playing.Session.Entry.PeakPar);
            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? won))
            {
                bot.Fail("save", "the leg's folder holds no save the game can read after the win");
                yield break;
            }

            if (won.Next.Value != LevelTwo.Value || !Holds(won.Stars, LevelOne, earned))
            {
                bot.Fail("save", "after the win the save opens level " + Number(won.Next.Value) + " and holds " + StarsOf(won.Stars, LevelOne) + " for Level 1, not level 2 and " + earned.ToString());
                yield break;
            }

            yield return bot.Restart();
            if (!bot.Expect(ShownScreen.Home) || !(bot.Game.Navigator.Screen is AppScreen.Home home))
            {
                yield break;
            }

            if (!home.Next.TryGet(out LevelNumber next) || next.Value != LevelTwo.Value || !Holds(home.Stars, LevelOne, earned) || !home.Stars.Equals(won.Stars))
            {
                bot.Fail("restart", "after the restart the home screen offers " + (home.Next.TryGet(out LevelNumber offered) ? "level " + Number(offered.Value) : "no level") + " with " + StarsOf(home.Stars, LevelOne) + " for Level 1, not the saved level 2 and " + earned.ToString());
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? restarted) || !restarted.Equals(won))
            {
                bot.Fail("restart", "the save changed when the app started again");
            }
        }

        private static bool Holds(LevelStars stars, LevelNumber level, StarRating rating) => stars.Of(level).TryGet(out StarRating held) && held == rating;

        private static string StarsOf(LevelStars stars, LevelNumber level) => stars.Of(level).TryGet(out StarRating held) ? held.ToString() : "no stars";

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
