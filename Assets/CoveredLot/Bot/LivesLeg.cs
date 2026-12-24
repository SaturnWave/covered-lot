using System;
using System.Collections;
using System.Globalization;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The lives leg: the owner at Level 21 with two lives plays until none is left, and goes on, once by the ad and once by
    /// the time (Q102, Q104, Q123, Q223).
    /// <list type="number">
    /// <item>Level 21 fails twice, and each attempt's fail takes a life. RETRY needs none, and with none left the level is
    /// won.</item>
    /// <item>NEXT LEVEL leads to the home and its card: Level 22 waits for a life. Level 21, a passed level now, plays from
    /// its cell all the same.</item>
    /// <item>The card's ad gives a life, and its PLAY begins Level 22, the first lot with tags that this player meets: each kind
    /// on it has its card (Q234). Its fail takes the life. Left there, the level is one the player has begun: the home's PLAY
    /// goes back to it with no life, and the tags' cards do not come again.</item>
    /// <item>As it is a covered level and they failed on it, the game teaches them Insight (Q105): TRY IT, and a press on a
    /// covered piece lifts its cover for one of the three charges. The level is won.</item>
    /// <item>Level 23 waits, too. The app is closed until the next life is seconds away; started again, the home counts
    /// none, and its card says when the life is back. Its PLAY begins Level 23, which takes no life.</item>
    /// </list>
    /// After each step the player holds the lives it leaves them, in the game and in the book on the phone.
    /// </summary>
    internal static class LivesLeg
    {
        /// <summary>
        /// How far away the next life is when the app starts again, in seconds: far enough that the home still has none to
        /// show after a slow start, and nearer than the longest the bot waits for a screen.
        /// </summary>
        private const int NextLifeIn = 25;

        private static readonly LevelNumber TwentyOne = new(21);

        private static readonly LevelNumber TwentyTwo = new(22);

        private static readonly LevelNumber TwentyThree = new(23);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Lives, folder, BotStart.OwnerAtLevelTwentyOne);
            if (!HomeCheck.Offers(bot, TwentyOne, "at the start"))
            {
                yield break;
            }

            Holds(bot, BotSaves.LivesAtLevelTwentyOne, "at the start");
            yield return bot.PressPlay();
            yield return FailUntilNoneIsLeft(bot);
            yield return LevelPlay.UntilWon(bot);

            yield return NextLevelWaits(bot, TwentyTwo);
            yield return PlayAPassedLevel(bot, TwentyOne);
            yield return TakeTheAdsLife(bot, TwentyTwo);

            yield return LevelPlay.ToAFail(bot, 1, WantedFail.Any);
            Holds(bot, 0, "after Level 22's fail");
            yield return FailCardChoices.Leave(bot);
            yield return bot.Press(Copy.Caps(Copy.Home));
            if (!HomeCheck.Offers(bot, TwentyTwo, "after Level 22 failed and was left"))
            {
                yield break;
            }

            yield return bot.PressPlay();
            yield return LearnInsight(bot);
            yield return LevelPlay.UntilWon(bot);

            yield return NextLevelWaits(bot, TwentyThree);
            yield return StartAgainAsALifeComesBack(bot, TwentyThree);
        }

        /// <summary>A fail for each life, each of an attempt of its own, and RETRY after each, the last one with no life left.</summary>
        private static IEnumerator FailUntilNoneIsLeft(BotPlayer bot)
        {
            for (int attempt = 1; attempt <= BotSaves.LivesAtLevelTwentyOne; attempt++)
            {
                yield return LevelPlay.ToAFail(bot, attempt, WantedFail.Any);
                Holds(bot, BotSaves.LivesAtLevelTwentyOne - attempt, "after fail " + Number(attempt) + " of Level 21");
                yield return FailCardChoices.Retry(bot, SelfBlameAnswer.MyMistake);
            }
        }

        /// <summary>From a win's card with no life left, NEXT LEVEL: the home says that the level waits, and BACK puts its card away.</summary>
        private static IEnumerator NextLevelWaits(BotPlayer bot, LevelNumber level)
        {
            yield return bot.Press(Copy.Caps(Copy.NextLevel));
            yield return TheCardSaysThatNoneIsHeld(bot);
            yield return bot.Press(Copy.Caps(Copy.Back));
            _ = HomeCheck.Offers(bot, level, "with the card of the lives put away");
        }

        /// <summary>The home's cell of a level the player has passed opens it with no life; the leave card's HOME leads back.</summary>
        private static IEnumerator PlayAPassedLevel(BotPlayer bot, LevelNumber level)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!bot.Game.HomesCell(level).TryGet(out PlateButton? cell))
            {
                bot.Fail("press", "the home shows no cell of Level " + Number(level.Value));
                yield break;
            }

            yield return bot.PressAtItsCentre(cell);
            IsInPlay(bot, level, "after a press on the cell of a passed level");
            yield return bot.PressTheTopBarsHome();
            yield return bot.Press(Copy.Caps(Copy.Home));
            Holds(bot, 0, "after a passed level was opened and left");
        }

        /// <summary>PLAY brings the card again; the ad it offers gives a life, and the card's own PLAY begins the level.</summary>
        private static IEnumerator TakeTheAdsLife(BotPlayer bot, LevelNumber level)
        {
            yield return bot.PressPlay();
            yield return TheCardSaysThatNoneIsHeld(bot);
            yield return AdWatch.Watch(bot, Copy.WatchForALife);
            yield return PlayFromTheCard(bot, level);
        }

        /// <summary>The app closed until the next life is near, and started again: the home counts none, and the card tells of the life that comes.</summary>
        private static IEnumerator StartAgainAsALifeComesBack(BotPlayer bot, LevelNumber level)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            BotLives.BringTheNextWithin(bot.Folder, NextLifeIn);
            yield return bot.Restart();
            if (!HomeCheck.Offers(bot, level, "after the app started again"))
            {
                yield break;
            }

            Holds(bot, 0, "after the app started again");
            yield return bot.PressPlay();
            yield return TheCardSaysThatNoneIsHeld(bot);
            yield return PlayFromTheCard(bot, level);
        }

        /// <summary>The card shows while the player holds no life, in the words the game has for it: the minutes until the next.</summary>
        private static IEnumerator TheCardSaysThatNoneIsHeld(BotPlayer bot)
        {
            _ = bot.Expect(ShownScreen.LivesCard);
            yield return bot.UntilShown("the card of a player with no life", () => IsPrinted(bot, card => card is LivesCard.NoneHeld));
            Holds(bot, 0, "at the card of the lives");
        }

        /// <summary>
        /// The card says that a life is back, and its PLAY begins the level that waited, which keeps the life until it fails and
        /// first explains the tags that are new to the player.
        /// </summary>
        private static IEnumerator PlayFromTheCard(BotPlayer bot, LevelNumber level)
        {
            yield return bot.UntilShown("the card of a player with a life", () => IsPrinted(bot, card => card is LivesCard.SomeHeld));
            Holds(bot, 1, "with a life back");
            if (bot.Stopped)
            {
                yield break;
            }

            if (!bot.Game.LivesCardsPlay().TryGet(out PlateButton? play))
            {
                bot.Fail("press", "the card of the lives has no one PLAY; the plates shown read: " + string.Join(" | ", bot.Game.PlateWords()));
                yield break;
            }

            yield return bot.PressAtItsCentre(play);
            yield return NewTagCards.Read(bot);
            IsInPlay(bot, level, "after the card's PLAY");
            Holds(bot, 1, "as the level begins");
        }

        /// <summary>
        /// The card that teaches Insight comes over the level; after its TRY IT a press on a covered piece lifts the cover, and
        /// one of the charges the teaching gave is spent.
        /// </summary>
        private static IEnumerator LearnInsight(BotPlayer bot)
        {
            yield return bot.UntilShown(ShownScreen.InsightCard);
            yield return bot.Press(Copy.TryIt);
            if (!bot.Expect(ShownScreen.InPlay) || !(bot.Game.Navigator.Screen is AppScreen.Playing playing))
            {
                yield break;
            }

            if (!CoveredPieceOf(playing.Session).TryGet(out PieceId piece))
            {
                bot.Fail("insight", "Insight was taught on a level that shows no covered piece");
                yield break;
            }

            yield return bot.TapThePiece(piece);
            if (bot.Stopped)
            {
                yield break;
            }

            int charges = bot.Game.Navigator.InsightCharges.Or(0);
            if (playing.Session.IsShownCovered(piece) || charges != InsightStock.WhenTaught.Charges - 1)
            {
                bot.Fail("insight", "after TRY IT and a press on piece " + Number(piece.Value) + " its cover is not lifted for one charge: " + Number(charges) + " are left");
            }
        }

        /// <summary>
        /// Whether the card over the home is of this kind and prints what the game's picture of it holds: its heading, its
        /// figure and what that counts. The card follows the time a moment behind, so the bot asks until it does.
        /// </summary>
        private static bool IsPrinted(BotPlayer bot, Func<LivesCard, bool> isWanted)
        {
            if (bot.Game.Shown() != ShownScreen.LivesCard || !bot.Game.Navigator.LivesCardNow().TryGet(out LivesCard? card) || !isWanted(card))
            {
                return false;
            }

            LivesCardPicture picture = LivesCardPicture.Of(card);

            return bot.Game.TextShown(StyleNames.LivesHeading) == Option.Some(picture.Heading)
                && bot.Game.TextShown(StyleNames.LivesFigure) == Option.Some(picture.Figure)
                && bot.Game.TextShown(StyleNames.LivesUnit) == Option.Some(picture.Unit);
        }

        /// <summary>Records a failed check unless the player holds so many lives: in the game, in the book on the phone, and beside their gold while the home shows.</summary>
        private static void Holds(BotPlayer bot, int lives, string when)
        {
            if (bot.Stopped)
            {
                return;
            }

            int held = bot.Game.Navigator.LivesNow().TryGet(out LivesInShort? now) ? now.Held : -1;
            int kept = BotLives.HeldIn(bot.Folder).Or(-1);
            if (held != lives || kept != lives)
            {
                bot.Fail("lives", when + " the player holds " + Number(held) + " lives and the book " + Number(kept) + ", not " + Number(lives));
                return;
            }

            if (bot.Game.Navigator.Screen is AppScreen.Home && bot.Game.TextShown(StyleNames.LivesHeld) != Option.Some(Number(lives)))
            {
                bot.Fail("lives", when + " the home counts " + bot.Game.TextShown(StyleNames.LivesHeld).Or("no") + " lives, not " + Number(lives));
            }
        }

        /// <summary>Records a failed check unless this level is in play.</summary>
        private static void IsInPlay(BotPlayer bot, LevelNumber level, string when)
        {
            if (bot.Expect(ShownScreen.InPlay) && !(bot.Game.Navigator.Screen is AppScreen.Playing playing && playing.Index == level.Value))
            {
                bot.Fail("level", when + " Level " + Number(level.Value) + " is not in play");
            }
        }

        private static Option<PieceId> CoveredPieceOf(GameSession session)
        {
            for (int index = 0; index < session.Entry.Level.VehicleCount; index++)
            {
                var piece = new PieceId((byte)index);
                if (session.IsShownCovered(piece))
                {
                    return Option.Some(piece);
                }
            }

            return Option.None<PieceId>();
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
