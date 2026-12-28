using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Surveys;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Whose fault the fail was, through the navigator (P12 item 8, Q98, Q121): the play screen asks once a fail of a
    /// level has shown its card, of a player whose play is logged, and never at the Example nor before the card. The
    /// answer is kept with the fail, only the first, and the book hears it at the survey's rate after the choice's own
    /// events: after the offer's result for a paid option, which an ad's reward comes before, and as the attempt goes
    /// on for the free spare, after the attempt's end for a retry, before the retry's attempt starts, and for leaving;
    /// never for a concede. A skip (Q98) tells nothing and ends the survey as an answer does: whichever choice the player
    /// made, the book and the attempt log hear only the choice's own events from the card on. A fail is asked once: an
    /// answer after a skip is not kept, nor a skip after an answer, and a skip while no survey asks keeps nothing. A
    /// second fail of the attempt asks again, after a skip as after an answer. All that is the greybox test's, which asks
    /// after every fail; a player of the store's version is asked after the fails that the survey's desk draws alone
    /// (<see cref="SurveyDeskTests"/>), and only while their play is logged.
    /// </summary>
    public sealed class NavigatorSurveyTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        [Fact]
        public void The_survey_rate_asks_every_fail_in_the_greybox()
        {
            Assert.Equal(1000, OwnerAt(FirstPlainFrom(12), new Gold(0)).Navigator.SurveyRate.Value);
        }

        [Fact]
        public void The_greybox_asks_after_every_fail_whatever_the_survey_s_desk_would_draw()
        {
            var books = new MemorySurveyBooks();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), desks: SurveyAt(Moment(drawn: false), books));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            Assert.True(fixture.Navigator.AsksWhoseFault);
            Assert.Empty(books.Written);
        }

        [Fact]
        public void A_player_of_the_store_s_version_is_asked_after_a_fail_that_is_drawn_and_the_answer_goes_with_that_rate()
        {
            var books = new MemorySurveyBooks();
            Fixture fixture = PlayerAtLevel13(SurveyAt(Moment(drawn: true), books));
            Lose(fixture.Playing);
            int writtenBeforeTheCard = books.Written.Count;
            fixture.Navigator.FailCardShown();
            bool asked = fixture.Navigator.AsksWhoseFault;

            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            bool askedOnceAnswered = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.Again();

            Assert.Equal((0, true, false), (writtenBeforeTheCard, asked, askedOnceAnswered));
            Assert.Single(books.Written);
            Assert.Equal(new[] { "fault unfair at 100" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_player_of_the_store_s_version_is_not_asked_after_a_fail_that_is_not_drawn_and_keeps_no_answer()
        {
            Fixture fixture = PlayerAtLevel13(SurveyAt(Moment(drawn: false), new MemorySurveyBooks()));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool asked = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.Again();

            Assert.False(asked);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void A_player_of_the_store_s_version_who_does_not_share_is_not_asked_and_the_day_s_question_is_not_spent()
        {
            var books = new MemorySurveyBooks();
            Fixture fixture = PlayerAtLevel13(SurveyAt(Moment(drawn: true), books));
            fixture.Book.LogsPlay = false;
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            Assert.False(fixture.Navigator.AsksWhoseFault);
            Assert.Empty(books.Written);
        }

        [Fact]
        public void A_game_without_the_survey_s_desk_asks_a_player_of_the_store_s_version_nothing()
        {
            Fixture fixture = PlayerAtLevel13(Desks.None);
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            Assert.False(fixture.Navigator.AsksWhoseFault);
        }

        [Fact]
        public void A_retry_tells_the_answer_after_the_attempt_s_end_and_before_the_retry_s_attempt_starts()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            bool asked = fixture.Navigator.AsksWhoseFault;

            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            bool askedOnceAnswered = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.Again();

            string end = EndOf(fixture);
            Assert.True(asked);
            Assert.False(askedOnceAnswered);
            Assert.Equal(new[] { "answered none at 0", end, "fault my_mistake at 1000", "start " + RecordingAttemptLog.Id(fixture.Playing.Session) }, From(fixture.Told, "answered"));
        }

        [Fact]
        public void Leaving_a_fail_tells_the_answer_after_the_attempt_s_end()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            fixture.Navigator.BackToList();

            Assert.Equal(new[] { "answered none at 0", EndOf(fixture), "fault unfair at 1000" }, From(fixture.Told, "answered"));
        }

        [Fact]
        public void A_paid_option_taken_tells_the_answer_after_the_offer_s_result_as_the_attempt_goes_on()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.DidntKnow);
            bool taken = fixture.Navigator.TakeRewind(new MoveCount(2));

            Assert.True(taken);
            Assert.Equal(new[] { "gold Rewind 50 to 150", "answered RewindForGold 2 at 200", "fault didnt_know at 1000" }, From(fixture.Told, "gold"));
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void An_ad_taken_tells_the_answer_after_the_ad_s_reward_and_the_offer_s_result()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            bool taken = fixture.Navigator.WatchTheAdToItsReward();

            Assert.True(taken);
            Assert.Equal(new[] { "ad Spare Completed 1", "answered AdForSpare at 0", "fault unfair at 1000" }, From(fixture.Told, "ad "));
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void The_card_that_an_ad_s_rewind_brings_back_asks_no_more_and_the_answer_is_told_after_the_length_is_taken()
        {
            var onlyARewind = new OfferFacts(new NearMiss.No(), RewindReach.Winnable, new MoveCount(2));
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), new FixedAnalyst(onlyARewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            _ = fixture.Navigator.WatchTheAdToItsReward();
            bool asksAgain = fixture.Navigator.AsksWhoseFault;
            bool taken = fixture.Navigator.TakeRewind(new MoveCount(1));

            Assert.Equal((false, true), (asksAgain, taken));
            Assert.Equal(new[] { "ad Rewind Completed 1", "answered AdForRewind 1 at 0", "fault unfair at 1000" }, From(fixture.Told, "ad "));
        }

        [Fact]
        public void The_free_spare_taken_tells_the_answer_as_the_attempt_goes_on()
        {
            Fixture fixture = OwnerAt(5, new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            bool taken = fixture.Navigator.TakeSpare();

            Assert.True(taken);
            Assert.Equal("fault my_mistake at 1000", fixture.Told[^1]);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void Giving_the_level_up_on_its_fail_tells_no_answer()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            bool conceded = fixture.Navigator.Concede();

            Assert.True(conceded);
            Assert.EndsWith(" concede", EndOf(fixture), StringComparison.Ordinal);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void The_Example_s_fail_asks_nothing_and_keeps_no_answer()
        {
            Fixture fixture = OwnerAt(0, new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            bool shown = fixture.Navigator.FailShown.HasValue;

            bool asked = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.Again();

            Assert.True(shown);
            Assert.False(asked);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void A_player_whose_play_is_not_logged_is_not_asked_and_keeps_no_answer()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            fixture.Book.LogsPlay = false;
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool asked = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.Again();

            Assert.False(asked);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void A_fail_whose_card_has_not_shown_asks_nothing_and_keeps_no_answer()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), analyst);
            Lose(fixture.Playing);
            bool askedBeforeTheFacts = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            analyst.Finish(NearMissAndRewind);
            bool askedBeforeTheCard = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FailCardShown();

            bool askedOnTheCard = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.Again();

            Assert.False(askedBeforeTheFacts);
            Assert.False(askedBeforeTheCard);
            Assert.True(askedOnTheCard);
            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void Only_the_first_answer_is_kept()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            fixture.Navigator.Again();

            Assert.Equal(new[] { "fault my_mistake at 1000" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_second_fail_of_the_attempt_asks_again()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            Assert.True(fixture.Navigator.TakeSpare());
            LoseAgainAfterTheSpare(fixture.Playing.Session);
            fixture.Navigator.FailCardShown();

            bool askedAgain = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.DidntKnow);
            fixture.Navigator.Again();

            Assert.True(askedAgain);
            Assert.Equal(new[] { "fault unfair at 1000", "fault didnt_know at 1000" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_skip_tells_nothing_and_asks_no_more_and_the_retry_tells_only_its_own_events()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int toldOnTheCard = fixture.Told.Count;
            bool asked = fixture.Navigator.AsksWhoseFault;

            fixture.Navigator.SurveySkipped();
            int toldByTheSkip = fixture.Told.Count - toldOnTheCard;
            bool askedOnceSkipped = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.Again();

            string end = EndOf(fixture);
            Assert.True(asked);
            Assert.Equal(0, toldByTheSkip);
            Assert.False(askedOnceSkipped);
            Assert.Equal(new[] { "answered none at 0", end, "start " + RecordingAttemptLog.Id(fixture.Playing.Session) }, fixture.Told.Skip(toldOnTheCard));
        }

        [Fact]
        public void Leaving_a_fail_after_a_skip_tells_only_the_leaving_s_events()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int toldOnTheCard = fixture.Told.Count;

            fixture.Navigator.SurveySkipped();
            fixture.Navigator.BackToList();

            Assert.Equal(new[] { "answered none at 0", EndOf(fixture) }, fixture.Told.Skip(toldOnTheCard));
        }

        [Fact]
        public void A_paid_option_taken_after_a_skip_tells_only_the_option_s_events()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int toldOnTheCard = fixture.Told.Count;

            fixture.Navigator.SurveySkipped();
            bool taken = fixture.Navigator.TakeRewind(new MoveCount(2));

            Assert.True(taken);
            Assert.Equal(new[] { "gold Rewind 50 to 150", "answered RewindForGold 2 at 200" }, fixture.Told.Skip(toldOnTheCard));
        }

        [Fact]
        public void An_ad_taken_after_a_skip_tells_only_the_ad_s_events()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int toldOnTheCard = fixture.Told.Count;

            fixture.Navigator.SurveySkipped();
            bool taken = fixture.Navigator.WatchTheAdToItsReward();

            Assert.True(taken);
            Assert.Equal(new[] { "ad Spare Completed 1", "answered AdForSpare at 0" }, fixture.Told.Skip(toldOnTheCard));
        }

        [Fact]
        public void The_free_spare_taken_after_a_skip_tells_nothing()
        {
            Fixture fixture = OwnerAt(5, new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int toldOnTheCard = fixture.Told.Count;

            fixture.Navigator.SurveySkipped();
            bool taken = fixture.Navigator.TakeSpare();

            Assert.True(taken);
            Assert.Empty(fixture.Told.Skip(toldOnTheCard));
        }

        [Fact]
        public void An_answer_after_a_skip_is_not_kept()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.SurveySkipped();
            fixture.Navigator.FaultTold(SelfBlameAnswer.Unfair);
            fixture.Navigator.Again();

            Assert.DoesNotContain(fixture.Told, line => line.StartsWith("fault", StringComparison.Ordinal));
        }

        [Fact]
        public void A_skip_after_an_answer_keeps_the_answer()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            fixture.Navigator.FaultTold(SelfBlameAnswer.DidntKnow);
            fixture.Navigator.SurveySkipped();
            fixture.Navigator.Again();

            Assert.Equal(new[] { "fault didnt_know at 1000" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_skip_while_no_survey_asks_keeps_nothing()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), analyst);
            Lose(fixture.Playing);
            fixture.Navigator.SurveySkipped();
            analyst.Finish(NearMissAndRewind);
            fixture.Navigator.SurveySkipped();
            fixture.Navigator.FailCardShown();

            bool askedOnTheCard = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.Again();

            Assert.True(askedOnTheCard);
            Assert.Equal(new[] { "fault my_mistake at 1000" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_second_fail_of_the_attempt_asks_again_after_a_skip()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            fixture.Navigator.SurveySkipped();
            Assert.True(fixture.Navigator.TakeSpare());
            LoseAgainAfterTheSpare(fixture.Playing.Session);
            fixture.Navigator.FailCardShown();

            bool askedAgain = fixture.Navigator.AsksWhoseFault;
            fixture.Navigator.FaultTold(SelfBlameAnswer.MyMistake);
            fixture.Navigator.Again();

            Assert.True(askedAgain);
            Assert.Equal(new[] { "fault my_mistake at 1000" }, fixture.Told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)));
        }

        /// <summary>A moment whose fail the survey's desk draws, or one whose fail it passes over.</summary>
        private static UtcInstant Moment(bool drawn) => SurveyDraws.From(new UtcInstant(1_798_027_200), drawn).First();

        private static Desks SurveyAt(UtcInstant now, ISurveyBooks books) => Desks.None.With(new SurveyDesk(books, () => now));

        /// <summary>A player of the store's version in the campaign's Level 13, their first game over; the attempt log and the book write into one list.</summary>
        private static Fixture PlayerAtLevel13(Desks desks)
        {
            var told = new List<string>();
            var book = new RecordingOfferBook(told);
            var navigator = new Navigator(
                new MemorySaves(TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(13)).WithFirstGameOver()),
                pack => LevelCatalogue.Load(new DiskLevelTexts(), pack),
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(told),
                book,
                new FixedAnalyst(NearMissAndRewind),
                desks);
            navigator.Play();

            return new Fixture(navigator, told, book, Assert.IsType<AppScreen.Playing>(navigator.Screen));
        }

        /// <summary>The owner's navigator on form A with the save's gold, its first game over, the entry at this index open; the attempt log and the book write into one list.</summary>
        private static Fixture OwnerAt(int index, Gold gold, IFailAnalyst? analyst = null, Desks? desks = null)
        {
            var saves = new MemorySaves(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(1), gold, FirstGame.Completed, 0));
            var told = new List<string>();
            var book = new RecordingOfferBook(told);
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), new RecordingAttemptLog(told), book, analyst ?? new FixedAnalyst(NearMissAndRewind), desks ?? Desks.None);
            navigator.Open(index);
            return new Fixture(navigator, told, book, Assert.IsType<AppScreen.Playing>(navigator.Screen));
        }

        /// <summary>The index of form A's first plain level at or after this level number: its rewind is fenced by no cover.</summary>
        private static int FirstPlainFrom(int level)
        {
            ReadOnlyArray<CatalogueEntry> entries = ShippedCatalogue.Entries(TestForm.A);
            for (int index = level; index < entries.Count; index++)
            {
                if (!entries[index].Level.Vehicles.Any(vehicle => vehicle.StartsCovered))
                {
                    return index;
                }
            }

            throw new Xunit.Sdk.XunitException("Form A has no plain level from Level " + level + ".");
        }

        private static void Lose(AppScreen.Playing playing)
        {
            LosingOrders.Play(playing.Session, LosingOrders.For(playing.Session.Entry));
            Assert.IsType<Outcome.Failed>(playing.Session.Outcome);
        }

        /// <summary>Loses the session's level again, after the spare let its attempt go on from the losing order's fail.</summary>
        private static void LoseAgainAfterTheSpare(GameSession session)
        {
            IReadOnlyList<PieceId> first = LosingOrders.For(session.Entry);
            IReadOnlyList<PieceId> again = LosingOrders.From(session.Entry, probe =>
            {
                LosingOrders.Play(probe, first);
                Assert.True(probe.TakeSpare());
            });

            LosingOrders.Play(session, again);
            Assert.IsType<Outcome.Failed>(session.Outcome);
        }

        /// <summary>The one end the attempt log was told.</summary>
        private static string EndOf(Fixture fixture) => Assert.Single(fixture.Told, line => line.StartsWith("end ", StringComparison.Ordinal));

        /// <summary>The lines told from the first that starts with this word on.</summary>
        private static string[] From(List<string> told, string word) =>
            told.SkipWhile(line => !line.StartsWith(word, StringComparison.Ordinal)).ToArray();

        private sealed class Fixture
        {
            public Fixture(Navigator navigator, List<string> told, RecordingOfferBook book, AppScreen.Playing playing)
            {
                Navigator = navigator;
                Told = told;
                Book = book;
                Playing = playing;
            }

            public Navigator Navigator { get; }

            /// <summary>What the attempt log and the book were told, in the order told.</summary>
            public List<string> Told { get; }

            public RecordingOfferBook Book { get; }

            /// <summary>The level the fixture opened: its first session, whatever the navigator plays later.</summary>
            public AppScreen.Playing Playing { get; }
        }
    }
}
