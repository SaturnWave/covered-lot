using CoveredLot.Core.Lives;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Records;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's lives on the phone (LivesDesk; Q102, Q104, Q223): six, one back every half hour from the moment they
    /// first hold fewer, with the game closed too. A level they have not begun waits while they hold none. The phone's clock
    /// may be put back or forward: nobody then waits longer than half an hour, and no life seen goes again. Three ads a UTC day
    /// give a life at most. The book is kept as each thing happens, and only then.
    /// </summary>
    public sealed class LivesDeskTests
    {
        private const long HalfAnHour = 30 * 60;

        /// <summary>2026-12-23 12:00 UTC, twelve hours before the UTC day ends.</summary>
        private const long Noon = 1_798_027_200;

        private static readonly LevelId LevelTwentyOne = FakeLevelTexts.Id("campaign-jam-0020");

        private static readonly LevelId LevelTwentyTwo = FakeLevelTexts.Id("campaign-jam-0021");

        private long _now = Noon;

        [Fact]
        public void A_player_starts_with_every_life_and_none_on_its_way()
        {
            var books = new MemoryLivesBooks();

            LivesDesk desk = DeskOver(books);

            Assert.Equal((6, Option.None<int>()), LivesOf(desk));
            Assert.Empty(books.Written);
        }

        [Fact]
        public void A_life_lost_is_back_half_an_hour_later()
        {
            LivesDesk desk = DeskOver(new MemoryLivesBooks());

            desk.TakeOne();
            (int, Option<int>) atOnce = LivesOf(desk);
            _now += HalfAnHour - 1;
            (int, Option<int>) aSecondBefore = LivesOf(desk);
            _now += 1;
            (int, Option<int>) onTime = LivesOf(desk);

            Assert.Equal((5, Option.Some(1800)), atOnce);
            Assert.Equal((5, Option.Some(1)), aSecondBefore);
            Assert.Equal((6, Option.None<int>()), onTime);
        }

        [Fact]
        public void The_life_on_its_way_keeps_its_time_while_another_goes()
        {
            LivesDesk desk = DeskOver(new MemoryLivesBooks());

            desk.TakeOne();
            _now += 600;
            desk.TakeOne();
            (int, Option<int>) afterTheSecond = LivesOf(desk);
            _now += 1200;
            (int, Option<int>) asTheFirstComesBack = LivesOf(desk);

            Assert.Equal((4, Option.Some(1200)), afterTheSecond);
            Assert.Equal((5, Option.Some(1800)), asTheFirstComesBack);
        }

        [Theory]
        [InlineData(0, 0, 60)]
        [InlineData(60, 1, 1800)]
        [InlineData(60 + 1800 + 10, 2, 1790)]
        [InlineData(60 + (4 * 1800), 5, 1800)]
        public void Lives_come_back_while_the_game_is_closed(long later, int held, int toTheNext)
        {
            _now += later;

            Assert.Equal((held, Option.Some(toTheNext)), LivesOf(DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60)))));
        }

        [Theory]
        [InlineData(60 + (5 * 1800))]
        [InlineData(400L * 24 * 60 * 60)]
        public void No_more_than_every_life_comes_back(long later)
        {
            _now += later;

            Assert.Equal((6, Option.None<int>()), LivesOf(DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60)))));
        }

        [Fact]
        public void A_fail_with_no_life_held_takes_none_and_keeps_the_time_of_the_next()
        {
            MemoryLivesBooks books = MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60));
            LivesDesk desk = DeskOver(books);

            desk.TakeOne();

            Assert.Equal((0, Option.Some(60)), LivesOf(desk));
            Assert.Empty(books.Written);
        }

        [Fact]
        public void A_life_that_came_back_unseen_is_there_to_be_taken()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon - 1700)));

            desk.TakeOne();

            Assert.Equal((0, Option.Some(100)), LivesOf(desk));
        }

        [Fact]
        public void A_clock_put_back_makes_nobody_wait_longer_than_half_an_hour()
        {
            MemoryLivesBooks books = MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60));
            LivesDesk desk = DeskOver(books);
            _now -= 10L * 24 * 60 * 60;

            (int, Option<int>) afterwards = LivesOf(desk);
            _now += 600;
            (int, Option<int>) tenMinutesLater = LivesOf(desk);

            Assert.Equal((0, Option.Some(1800)), afterwards);
            Assert.Equal((0, Option.Some(1200)), tenMinutesLater);
            Assert.Single(books.Written);
        }

        [Fact]
        public void A_life_the_player_has_seen_stays_theirs_when_the_clock_is_put_back()
        {
            MemoryLivesBooks books = MemoryLivesBooks.Keeping(NoLife(nextAt: Noon));
            (int, Option<int>) seen = LivesOf(DeskOver(books));
            _now -= 60 * 60;

            (int, Option<int>) afterwards = LivesOf(DeskOver(books));

            Assert.Equal((1, Option.Some(1800)), seen);
            Assert.Equal((1, Option.Some(1800)), afterwards);
        }

        [Fact]
        public void With_a_life_held_no_level_waits()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping("\"held\":1,\"nextAt\":1798027260,\"begun\":\"campaign-jam-0020\""));

            Assert.False(desk.MakesWait(LevelTwentyOne));
            Assert.False(desk.MakesWait(LevelTwentyTwo));
        }

        [Fact]
        public void With_no_life_a_level_waits_until_one_is_back_but_not_the_one_begun_last()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60) + ",\"begun\":\"campaign-jam-0020\""));

            bool begunWaits = desk.MakesWait(LevelTwentyOne);
            bool anotherWaits = desk.MakesWait(LevelTwentyTwo);
            _now += 60;

            Assert.False(begunWaits);
            Assert.True(anotherWaits);
            Assert.False(desk.MakesWait(LevelTwentyTwo));
        }

        [Fact]
        public void The_level_begun_is_kept_once()
        {
            var books = new MemoryLivesBooks();
            LivesDesk desk = DeskOver(books);

            desk.Begun(LevelTwentyOne);
            desk.Begun(LevelTwentyOne);
            desk.Begun(LevelTwentyTwo);

            Assert.Equal(new[] { Option.Some(LevelTwentyOne), Option.Some(LevelTwentyTwo) }, books.Written.ConvertAll(book => book.Begun));
        }

        [Fact]
        public void An_ad_may_give_a_life_only_while_none_is_held()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 60)));

            bool withNone = desk.MayGiveOneForAnAd();
            _now += 60;

            Assert.True(withNone);
            Assert.False(desk.MayGiveOneForAnAd());
        }

        [Fact]
        public void An_ad_s_life_is_one_more_and_leaves_the_time_of_the_next_as_it_is()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + 900)));

            desk.GiveOneForAnAd();

            Assert.Equal((1, Option.Some(900)), LivesOf(desk));
        }

        [Fact]
        public void An_ad_s_life_never_makes_more_than_every_life()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping("\"held\":5,\"nextAt\":1798028100"));

            desk.GiveOneForAnAd();
            (int, Option<int>) theLast = LivesOf(desk);
            desk.GiveOneForAnAd();

            Assert.Equal((6, Option.None<int>()), theLast);
            Assert.Equal((6, Option.None<int>()), LivesOf(desk));
        }

        [Fact]
        public void Three_ads_a_UTC_day_give_a_life_and_the_next_day_three_more()
        {
            LivesDesk desk = DeskOver(MemoryLivesBooks.Keeping(NoLife(nextAt: Noon + HalfAnHour)));
            for (int ad = 0; ad < LivesDesk.AdsPerUtcDay; ad++)
            {
                Assert.True(desk.MayGiveOneForAnAd());
                desk.GiveOneForAnAd();
                desk.TakeOne();
            }

            bool aFourth = desk.MayGiveOneForAnAd();
            _now += 12 * 60 * 60;
            while (LivesOf(desk).Held > 0)
            {
                desk.TakeOne();
            }

            Assert.False(aFourth);
            Assert.True(desk.MayGiveOneForAnAd());
        }

        [Fact]
        public void The_book_brings_everything_back_when_the_game_starts_again()
        {
            var books = new MemoryLivesBooks();
            LivesDesk before = DeskOver(books);
            before.Begun(LevelTwentyOne);
            for (int life = 0; life < LifeCounter.Most; life++)
            {
                before.TakeOne();
            }

            for (int ad = 0; ad < LivesDesk.AdsPerUtcDay; ad++)
            {
                before.GiveOneForAnAd();
                before.TakeOne();
            }

            LivesDesk after = DeskOver(books);

            Assert.Equal((0, Option.Some(1800)), LivesOf(after));
            Assert.False(after.MayGiveOneForAnAd());
            Assert.False(after.MakesWait(LevelTwentyOne));
            Assert.True(after.MakesWait(LevelTwentyTwo));
        }

        private LivesDesk DeskOver(ILivesBooks books) => new(books, () => new UtcInstant(_now));

        /// <summary>The members of a book with no life held and the next one back at this time.</summary>
        private static string NoLife(long nextAt) => "\"held\":0,\"nextAt\":" + nextAt;

        private static (int Held, Option<int> SecondsToNext) LivesOf(LivesDesk desk)
        {
            LivesInShort lives = desk.InShort();
            return (lives.Held, lives.SecondsToNext);
        }
    }
}
