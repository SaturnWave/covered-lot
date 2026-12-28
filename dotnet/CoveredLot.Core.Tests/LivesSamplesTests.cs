using System;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the lives show what the approved drawings show (docs/design-q198/STATES-Q228.md, 2.1, and
    /// pick/home.html): the count on home's bar, and the words, the strip and the plates of the card in each of its states.
    /// </summary>
    public sealed class LivesSamplesTests
    {
        private const string NoneHeld = "NEXT LIFE IN 25 MIN, 0 held: One comes back+every 30 minutes. Passed levels and the+Daily Lot need no life.";

        [Theory]
        [InlineData(LivesSample.FourHeld, "4")]
        [InlineData(LivesSample.NoneHeld, "0, an outline")]
        [InlineData(LivesSample.NoAdLeft, "0, an outline")]
        [InlineData(LivesSample.OneBack, "1")]
        public void The_bar_counts_the_lives(LivesSample sample, string says)
        {
            LivesCountPicture count = LivesCountPicture.Of(LivesOf(Opened(sample)));

            Assert.Equal(says, count.Held + (count.HoldsNone ? ", an outline" : string.Empty));
        }

        [Fact]
        public void No_card_is_open_until_the_player_asks_for_a_level_that_waits() =>
            Assert.False(Opened(LivesSample.FourHeld).LivesCardNow().HasValue);

        [Theory]
        [InlineData(LivesSample.NoneHeld, NoneHeld, "WatchForALife Main WATCH AN AD: +1 LIFE, GoToTheDailyLot Plain DAILY LOT, Back Plain BACK")]
        [InlineData(LivesSample.NoAdLeft, NoneHeld, "GoToTheDailyLot Main DAILY LOT, Back Plain BACK")]
        [InlineData(LivesSample.OneBack, "YOU HAVE 1 LIFE, 1 held: Only a failed new level takes one.", "PlayTheLevel Main Play PLAY (LEVEL 34), Back Plain BACK")]
        public void The_card_says_what_the_design_s_says(LivesSample sample, string says, string plates)
        {
            LivesCardPicture card = CardOf(Opened(sample));

            Assert.Equal(says, WordsOf(card));
            Assert.Equal(plates, DuelWords.PlatesOf(card.Plates));
        }

        [Fact]
        public void More_lives_than_one_are_counted_as_lives()
        {
            UtcInstant now = DailySamples.Noon;
            Navigator navigator = SamplePlayers.WithLives(LivesSamples.DeskOf(LivesSample.NoneHeld, () => now));
            navigator.Play();
            now = new UtcInstant(DailySamples.Noon.UnixSeconds + 3_600);

            Assert.Equal("YOU HAVE 2 LIVES, 2 held: Only a failed new level takes one.", WordsOf(CardOf(navigator)));
        }

        [Fact]
        public void Only_a_figure_of_one_digit_leaves_its_unit_room_to_be_printed_large()
        {
            Assert.False(CardOf(Opened(LivesSample.NoneHeld)).HasOneDigit);
            Assert.True(CardOf(Opened(LivesSample.OneBack)).HasOneDigit);
        }

        [Fact]
        public void A_narrow_window_prints_each_sentence_in_one_piece()
        {
            Assert.Equal(
                new[] { "One comes back every 30 minutes.", "Passed levels and the Daily Lot need no life." },
                CardOf(Opened(LivesSample.NoneHeld)).Sentences.Select(LivesCardPicture.Whole));
        }

        [Fact]
        public void Every_word_of_the_lives_keeps_the_rules_of_the_game_s_text()
        {
            object[] pictures = Enum.GetValues<LivesSample>().Select(Opened)
                .SelectMany(navigator => new object[] { LivesCountPicture.Of(LivesOf(navigator)), navigator.LivesCardNow().TryGet(out LivesCard? card) ? LivesCardPicture.Of(card) : "" })
                .ToArray();

            Assert.All(PictureStrings.Of(pictures), text => Assert.Empty(CopyRules.BrokenBy(text)));
        }

        private static Navigator Opened(LivesSample sample)
        {
            Navigator navigator = SamplePlayers.WithLives(sample);
            LivesSamples.Open(sample, navigator);
            return navigator;
        }

        private static LivesInShort LivesOf(Navigator navigator) =>
            navigator.LivesNow().TryGet(out LivesInShort? lives) ? lives : throw new XunitException("The player's lives do not count.");

        private static LivesCardPicture CardOf(Navigator navigator) =>
            navigator.LivesCardNow().TryGet(out LivesCard? card) ? LivesCardPicture.Of(card) : throw new XunitException("No card is open.");

        /// <summary>"YOU HAVE 1 LIFE, 1 held: Only a failed new level takes one."</summary>
        private static string WordsOf(LivesCardPicture card) =>
            card.Heading + " " + card.Figure + " " + card.Unit + ", " + DuelWords.Number(card.Held) + " held: "
            + string.Join(" ", card.Sentences.Select(sentence => string.Join("+", sentence)));
    }
}
