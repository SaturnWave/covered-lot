using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// When the card for a new kind of tag comes (NavigatorTags): on a level's, the Daily Lot's or a duel's lot, before the first
    /// move of it, for a store's player and the owner alike, until it has been read; and never for a tester, nor in a game made
    /// without the desk.
    /// </summary>
    public sealed class NavigatorTagsTests
    {
        private const string TodayKey = "2026-12-17";

        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        private static readonly TesterCode ATesterCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        private readonly MemoryTagBooks _books = new();

        [Fact]
        public void The_first_covered_level_brings_the_first_card_and_once_read_it_never_comes_again()
        {
            Navigator navigator = OwnerBefore(10);
            bool atHome = navigator.NewTag.HasValue;
            navigator.Play();
            TagKind kind = CardOf(navigator).Kind;

            navigator.TagExplained(kind);
            bool onceRead = navigator.NewTag.HasValue;
            navigator.BackToList();
            navigator.Play();

            Assert.Equal((false, TagKind.NotAColour, false, false), (atHome, kind, onceRead, navigator.NewTag.HasValue));
            Assert.False(Opened(OwnerBefore(12)).NewTag.HasValue);
        }

        [Fact]
        public void A_card_that_was_not_read_comes_again_with_the_next_attempt()
        {
            Navigator navigator = Opened(OwnerBefore(10));
            navigator.BackToList();
            navigator.Play();

            Assert.Equal(TagKind.NotAColour, CardOf(navigator).Kind);
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void No_card_comes_once_a_move_was_made()
        {
            Navigator navigator = Opened(OwnerBefore(10));
            GameSession session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

            LotPlays.PlayTheFirst(1, session);

            Assert.False(navigator.NewTag.HasValue);
        }

        [Fact]
        public void Two_new_kinds_on_one_lot_come_one_after_the_other()
        {
            Navigator navigator = Opened(OwnerBefore(20));
            TagKind first = CardOf(navigator).Kind;
            navigator.TagExplained(first);
            TagKind second = CardOf(navigator).Kind;
            navigator.TagExplained(second);

            Assert.Equal((TagKind.NotAColour, TagKind.DiffersFromAhead), (first, second));
            Assert.False(navigator.NewTag.HasValue);
        }

        [Fact]
        public void A_store_s_player_gets_the_card_on_the_campaign_s_first_covered_level()
        {
            var phone = new MemoryCampaignFile();
            new CampaignSaves(phone, FakeLevelTexts.Shipped()).Write(TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(10)));

            Navigator navigator = Opened(Started(new CampaignSaves(phone, FakeLevelTexts.Shipped()), WithTheCards));

            Assert.Equal(TagKind.NotAColour, CardOf(navigator).Kind);
        }

        [Fact]
        public void The_Daily_Lot_and_a_duel_bring_it_too()
        {
            Assert.All(new[] { InTheDailyLot(), InADuel() }, navigator =>
            {
                GameSession session = navigator.Screen.SessionInPlay.TryGet(out GameSession? inPlay) ? inPlay : throw new XunitException("There is no game in play.");
                Assert.NotEmpty(session.Entry.Level.Clues);
                Assert.Equal(TagKinds.Of(session.Entry.Level.Clues[0]), CardOf(navigator).Kind);
            });
        }

        [Fact]
        public void A_tester_and_a_game_without_the_desk_have_no_cards()
        {
            Navigator tester = Opened(Started(TestSave.Of(new TestPlayer.Tester(ATesterCode), new LevelNumber(10)), Desks.None.With(new TagDesk(_books))));
            Navigator without = Opened(Started(OwnerSave(10), Desks.None));

            Assert.All(new[] { tester, without }, navigator =>
            {
                Assert.NotEmpty(Assert.IsType<AppScreen.Playing>(navigator.Screen).Session.Entry.Level.Clues);
                Assert.False(navigator.NewTag.HasValue);
                navigator.TagExplained(TagKind.NotAColour);
            });
            Assert.Empty(_books.Written);
        }

        private Desks WithTheCards => Desks.None.With(new TagDesk(_books));

        /// <summary>The owner at home on form A, every level before this one won.</summary>
        private Navigator OwnerBefore(int level) => Started(OwnerSave(level), WithTheCards);

        private static TestSave OwnerSave(int level) => Enumerable.Range(1, level - 1).Aggregate(
            TestSave.Start(new TestPlayer.Owner(TestForm.A)), (save, won) => save.WithLevelWon(new LevelNumber(won), StarRating.Three));

        private static Navigator Opened(Navigator navigator)
        {
            navigator.Play();

            return navigator;
        }

        /// <summary>The owner in their try at a Daily Lot whose board has tags.</summary>
        private Navigator InTheDailyLot()
        {
            var server = new ModuleDailyServer(Noon);
            server.Pool(TodayKey, PoolBoards.WithACover());
            var desk = new DailyDesk(new MemoryDailyBooks(), server, () => new UtcInstant(Noon.ToUnixTimeSeconds()), new ManualClock(0));
            Navigator navigator = Started(OwnerSave(21), WithTheCards.With(desk));
            navigator.ShowDaily();
            navigator.PlayDaily();
            Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen);

            return navigator;
        }

        /// <summary>The owner in a duel over a board that has tags.</summary>
        private Navigator InADuel()
        {
            var server = new ModuleDuelServer(Noon, new[] { PoolBoards.WithACover() });
            Navigator navigator = Started(OwnerSave(21), WithTheCards.With(DuelNavigators.DeskOver(server, new MemoryDuelBooks())));
            navigator.ShowDuels();
            navigator.StartDuel();
            Assert.IsType<AppScreen.PlayingDuel>(navigator.Screen);

            return navigator;
        }

        private static NewTagPicture CardOf(Navigator navigator) =>
            navigator.NewTag.TryGet(out NewTagPicture? card) ? card : throw new XunitException("No card is due.");

        private static Navigator Started(TestSave save, Desks desks) => Started(new MemorySaves(save), desks);

        private static Navigator Started(ITestSaves saves, Desks desks) => new(
            saves,
            pack => LevelCatalogue.Load(new DiskLevelTexts(), pack),
            OwnerCode.Shipped,
            new ManualClock(0),
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new LaterAnalyst(),
            desks);
    }
}
