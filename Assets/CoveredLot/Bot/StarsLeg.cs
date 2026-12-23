using System.Collections;
using System.Globalization;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The stars leg: the owner goes from their home to their level list (Q179), which replays any level, opens Level 1 and
    /// wins it three times, with Play again between the wins: with two stars, then three, then two again, each with moves
    /// the win planner finds. Each win's card must say its stars, its gold must be paid, in full for the first win and then
    /// only for the stars a win adds (Q125), and the save must keep the most stars Level 1 has earned: two, then three, and
    /// three still after the last win. After the app starts again, the save
    /// is unchanged and still holds three, and the owner's home plays Level 2, the first level not won.
    /// </summary>
    internal static class StarsLeg
    {
        private static readonly LevelNumber LevelOne = new(1);

        private static readonly LevelNumber LevelTwo = new(2);

        private static readonly (StarRating Won, StarRating Kept)[] Wins =
        {
            (StarRating.Two, StarRating.Two),
            (StarRating.Three, StarRating.Three),
            (StarRating.Two, StarRating.Three),
        };

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Stars, folder, BotStart.Owner);
            yield return bot.FromTheOwnersHomeToTheList();
            yield return bot.Press(Copy.LevelNumberText(LevelOne));
            for (int win = 0; win < Wins.Length && !bot.Stopped; win++)
            {
                if (win > 0)
                {
                    yield return bot.Press(Copy.Caps(Copy.PlayAgain));
                }

                Option<StarRating> before = win == 0 ? Option.None<StarRating>() : Option.Some(Wins[win - 1].Kept);
                yield return TheWin(bot, win + 1, before, Wins[win]);
            }

            yield return TheStarsAreKept(bot);
        }

        /// <summary>
        /// A win with the stars from the attempt's start, of a level whose wins had earned <paramref name="before"/>: the card
        /// says them, the gold is paid, and the save keeps the most stars.
        /// </summary>
        private static IEnumerator TheWin(BotPlayer bot, int attempt, Option<StarRating> before, (StarRating Won, StarRating Kept) win)
        {
            (StarRating won, StarRating kept) = win;
            if (!bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                bot.Fail("level", "the play screen shows while the game plays no level");
                yield break;
            }

            CatalogueEntry entry = playing.Session.Entry;
            Gold had = bot.Game.Navigator.Gold;
            yield return LevelPlay.ToAWin(bot, attempt, won);
            if (bot.Stopped)
            {
                yield break;
            }

            if (!(EndPicture.Of(playing.Session) is EndPicture.Cleared cleared) || cleared.Rating != won || !bot.Game.TextsShown(StyleNames.CardLine).Contains(cleared.StarsLine))
            {
                bot.Fail("win", "the win is not one with " + won.ToString() + ", or its card does not say its stars");
                yield break;
            }

            int gold = had.Value + TestGold.ForWin(entry, won, before).Value;
            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? save) || save.Gold.Value != gold || bot.Game.Navigator.Gold.Value != gold)
            {
                bot.Fail("gold", "after a win with " + won.ToString() + " the game or its save does not hold " + Number(gold) + " gold, what the player had and what the win pays");
                yield break;
            }

            if (!save.Stars.Of(LevelOne).TryGet(out StarRating held) || held != kept)
            {
                bot.Fail("stars", "after a win with " + won.ToString() + " the save keeps " + StarsOf(save) + " for Level 1, not " + kept.ToString());
            }
        }

        /// <summary>
        /// After the app starts again on the owner's home, the save is unchanged and still keeps three stars for Level 1, and
        /// the home plays Level 2, the first level not won (Q179).
        /// </summary>
        private static IEnumerator TheStarsAreKept(BotPlayer bot)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? before))
            {
                bot.Fail("save", "before the restart the leg's folder holds no save the game can read");
                yield break;
            }

            yield return bot.Restart();
            if (!bot.Expect(ShownScreen.Home))
            {
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? after) || !after.Equals(before) || !after.Stars.Of(LevelOne).TryGet(out StarRating held) || held != StarRating.Three)
            {
                bot.Fail("restart", "after the restart the save changed, or keeps no three stars for Level 1");
                yield break;
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.Home home) || !home.Next.Equals(Option.Some(LevelTwo)))
            {
                bot.Fail("home", "after the restart the owner's home does not play Level 2, the first level not won");
            }
        }

        private static string StarsOf(TestSave save) => save.Stars.Of(LevelOne).TryGet(out StarRating held) ? held.ToString() : "no stars";

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
