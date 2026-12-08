using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Giving a level up through the navigator (P12 item 6): in play or on its fail, the attempt ends as a concede, once,
    /// and the screen leaves the level. A tester's next level opens as on a win (Q88), which the save keeps at once, but
    /// with no gold and the first game going on (Q97), and the home screen shows it, or shows the test over after the
    /// last level. The owner goes back to the level list, with nothing kept. Given up on its fail, the fail screen's
    /// offers are declined, the free spare its card gave stays had, and the fail's facts stay the log's; given up before
    /// its facts came in, the facts change nothing. A won level, and no level in play, cannot be given up. What giving up
    /// does to a tester's next level, which the leave card tells, is to open the level after it, or on the last level to
    /// end the test; for the owner, and where nothing can be given up, nothing changes.
    /// </summary>
    public sealed class NavigatorConcedeTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        [Fact]
        public void A_tester_who_gives_up_in_play_goes_home_to_the_next_level_with_no_gold_and_the_first_game_going_on()
        {
            Fixture fixture = TesterAt(5, new FixedAnalyst(NearMissAndRewind));
            GameSession givenUp = fixture.Playing.Session;
            _ = givenUp.Tap(LosingOrders.For(givenUp.Entry)[0]);

            bool could = fixture.Navigator.CanConcede;
            ConcedeNext next = fixture.Navigator.ConcedeNext;
            bool conceded = fixture.Navigator.Concede();

            Assert.True(could);
            Assert.Equal(ConcedeNext.TheLevelAfter, next);
            Assert.True(conceded);
            Assert.True(givenUp.Conceded);
            var home = Assert.IsType<AppScreen.Home>(fixture.Navigator.Screen);
            Assert.Equal(Option.Some(new LevelNumber(6)), home.Next);
            Assert.Equal(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(6)), Assert.Single(fixture.Saves.Written));
            Assert.Equal(new Gold(0), fixture.Navigator.Gold);
            Assert.Equal(new[] { "start " + Id(givenUp), "end " + Id(givenUp) + " concede" }, fixture.Log.Told);
            Assert.Empty(fixture.Book.Told);
            Assert.False(fixture.Navigator.CanConcede);
            Assert.Equal(ConcedeNext.Unchanged, fixture.Navigator.ConcedeNext);
        }

        [Fact]
        public void A_tester_who_gives_up_the_last_level_plays_every_level_and_is_shown_the_test_over_as_after_a_win()
        {
            Fixture fixture = TesterAt(ShippedCatalogue.ListedLevelCount, new FixedAnalyst(NearMissAndRewind));
            bool could = fixture.Navigator.CanConcede;
            ConcedeNext next = fixture.Navigator.ConcedeNext;

            _ = fixture.Navigator.Concede();
            fixture.Navigator.Play();

            Assert.True(could);
            Assert.Equal(ConcedeNext.AllPlayed, next);
            var home = Assert.IsType<AppScreen.Home>(fixture.Navigator.Screen);
            Assert.False(home.Next.HasValue);
            Assert.Equal(ShippedCatalogue.ListedLevelCount + 1, Assert.Single(fixture.Saves.Written).Next.Value);
        }

        [Fact]
        public void The_owner_who_gives_up_goes_back_to_the_level_list_with_nothing_kept()
        {
            // Level 1, which the owner's save names next: even that level's GIVE UP opens nothing for the owner.
            Fixture fixture = OwnerAt(1, new FixedAnalyst(NearMissAndRewind));
            GameSession givenUp = fixture.Playing.Session;
            ConcedeNext next = fixture.Navigator.ConcedeNext;

            bool conceded = fixture.Navigator.Concede();

            Assert.Equal(ConcedeNext.Unchanged, next);
            Assert.True(conceded);
            Assert.IsType<AppScreen.LevelList>(fixture.Navigator.Screen);
            Assert.Empty(fixture.Saves.Written);
            Assert.Equal(new[] { "start " + Id(givenUp), "end " + Id(givenUp) + " concede" }, fixture.Log.Told);
        }

        [Fact]
        public void Giving_up_on_a_fail_screen_declines_its_offers_and_ends_the_attempt_once_as_a_concede()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new FixedAnalyst(NearMissAndRewind));
            GameSession failed = fixture.Playing.Session;
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool could = fixture.Navigator.CanConcede;
            bool conceded = fixture.Navigator.Concede();
            fixture.Navigator.BackToList();

            Assert.True(could);
            Assert.True(conceded);
            Assert.True(failed.Conceded);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.IsType<AppScreen.LevelList>(fixture.Navigator.Screen);
            Assert.Equal(new[] { "shown 3 at 0", "answered none at 0" }, fixture.Book.Told);
            Assert.Equal(new[] { "end " + Id(failed) + " concede" }, Ends(fixture.Log));
            Assert.Equal(new[] { "fail shown " + Id(failed) + " up to 2" }, fixture.Log.Told.Where(line => line.StartsWith("fail shown", StringComparison.Ordinal)));
        }

        [Fact]
        public void A_tester_who_gives_up_on_the_free_spare_s_card_keeps_it_had_and_goes_on_to_the_next_level()
        {
            Fixture fixture = TesterAt(5, new FixedAnalyst(NearMissAndRewind));
            GameSession failed = fixture.Playing.Session;
            Lose(fixture.Playing);
            FailChoices shown = Shown(fixture.Navigator);
            fixture.Navigator.FailCardShown();
            ConcedeNext next = fixture.Navigator.ConcedeNext;

            bool conceded = fixture.Navigator.Concede();

            Assert.IsType<FailChoices.FreeSpare>(shown);
            Assert.Equal(ConcedeNext.TheLevelAfter, next);
            Assert.True(conceded);
            Assert.False(failed.SpareUsed);
            Assert.Equal(
                new[] { new { Next = 5, FreeSpares = 1 }, new { Next = 6, FreeSpares = 1 } },
                fixture.Saves.Written.Select(save => new { Next = save.Next.Value, FreeSpares = save.FreeSpares }));
            Assert.Equal(FirstGame.InProgress, fixture.Saves.Written[^1].FirstGame);
            Assert.Equal(new[] { "end " + Id(failed) + " concede" }, Ends(fixture.Log));
            Assert.Empty(fixture.Book.Told);
        }

        [Fact]
        public void Giving_up_before_the_fail_s_facts_came_in_ends_the_attempt_and_the_facts_then_change_nothing()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), analyst);
            GameSession failed = fixture.Playing.Session;
            int decided = 0;
            fixture.Navigator.FailDecided = () => decided++;
            Lose(fixture.Playing);

            bool conceded = fixture.Navigator.Concede();
            analyst.Finish(NearMissAndRewind);

            Assert.True(analyst.Asked);
            Assert.True(conceded);
            Assert.Equal(0, decided);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.Empty(fixture.Book.Told);
            Assert.Equal(new[] { "end " + Id(failed) + " concede" }, Ends(fixture.Log));
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("fail shown", StringComparison.Ordinal));
        }

        [Fact]
        public void A_won_level_and_a_screen_with_no_level_in_play_cannot_be_given_up()
        {
            Fixture won = OwnerAt(1, new FixedAnalyst(NearMissAndRewind));
            Win(won.Playing.Session);
            Fixture listed = OwnerAt(1, new FixedAnalyst(NearMissAndRewind));
            listed.Navigator.BackToList();
            Fixture home = TesterAt(5, new FixedAnalyst(NearMissAndRewind));
            home.Navigator.BackToList();
            int endsAtHome = Ends(home.Log).Count;

            Assert.False(won.Navigator.CanConcede);
            Assert.Equal(ConcedeNext.Unchanged, won.Navigator.ConcedeNext);
            Assert.False(won.Navigator.Concede());
            Assert.False(won.Playing.Session.Conceded);
            Assert.IsType<AppScreen.Playing>(won.Navigator.Screen);
            Assert.Equal(new[] { "end " + Id(won.Playing.Session) + " won" }, Ends(won.Log));
            Assert.False(listed.Navigator.CanConcede);
            Assert.False(listed.Navigator.Concede());
            Assert.False(home.Navigator.CanConcede);
            Assert.Equal(ConcedeNext.Unchanged, home.Navigator.ConcedeNext);
            Assert.False(home.Navigator.Concede());
            Assert.Equal(endsAtHome, Ends(home.Log).Count);
            Assert.Empty(home.Saves.Written);
        }

        /// <summary>A tester's navigator on form B with Level <paramref name="next"/> next, played from the home screen.</summary>
        private static Fixture TesterAt(int next, IFailAnalyst analyst)
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(next)));
            return Opened(saves, analyst, navigator => navigator.Play());
        }

        /// <summary>The owner's navigator on form A, with no gold and the first game over, the entry at this index open.</summary>
        private static Fixture OwnerAt(int index, IFailAnalyst analyst)
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(1)).WithFirstGameOver());
            return Opened(saves, analyst, navigator => navigator.Open(index));
        }

        private static Fixture Opened(MemorySaves saves, IFailAnalyst analyst, Action<Navigator> open)
        {
            var log = new RecordingAttemptLog();
            var book = new RecordingOfferBook();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), log, book, analyst);
            open(navigator);
            return new Fixture(navigator, saves, log, book, Assert.IsType<AppScreen.Playing>(navigator.Screen));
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

        private static void Win(GameSession session)
        {
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(500_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.Equal(new Outcome.Won(), session.Outcome);
        }

        private static FailChoices Shown(Navigator navigator) =>
            navigator.FailShown.TryGet(out FailChoices? choices) ? choices : throw new Xunit.Sdk.XunitException("No fail shows its choices.");

        private static string Id(GameSession session) => RecordingAttemptLog.Id(session);

        private static List<string> Ends(RecordingAttemptLog log) => log.Told.Where(line => line.StartsWith("end", StringComparison.Ordinal)).ToList();

        private sealed class Fixture
        {
            public Fixture(Navigator navigator, MemorySaves saves, RecordingAttemptLog log, RecordingOfferBook book, AppScreen.Playing playing)
            {
                Navigator = navigator;
                Saves = saves;
                Log = log;
                Book = book;
                Playing = playing;
            }

            public Navigator Navigator { get; }

            public MemorySaves Saves { get; }

            public RecordingAttemptLog Log { get; }

            public RecordingOfferBook Book { get; }

            /// <summary>The level the fixture opened: its first session, whatever the navigator plays later.</summary>
            public AppScreen.Playing Playing { get; }
        }
    }
}
