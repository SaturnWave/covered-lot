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
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient.Analytics;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail offer through the navigator (P12 item 5): a fail shows its choices once its facts are in, the onboarding's
    /// before Level 12 and the fail screen's from it; a paid option is taken for test gold the player has, or for a
    /// rewarded ad, the save keeps the gold and the free spares, and the attempt goes on with no end told; retrying or
    /// leaving declines every option and ends the attempt as the fail, once, and a fail nothing can let go on ends it at
    /// once. A win pays its gold and ends the first game; the Example pays nothing and shows nothing.
    /// </summary>
    public sealed class NavigatorFailOfferTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        [Fact]
        public void A_fail_from_Level_12_waits_for_its_facts_then_shows_its_screen_counted_once()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, analyst);
            int decided = 0;
            fixture.Navigator.FailDecided = () => decided++;

            Lose(fixture.Playing);
            bool shownBefore = fixture.Navigator.FailShown.HasValue;
            analyst.Finish(NearMissAndRewind);

            Assert.False(shownBefore);
            Assert.Equal(1, decided);
            var screen = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold, PaidOption.AdForSpare }, screen.Paid);
            Assert.Equal(new[] { "shown 3 at 0" }, fixture.Book.Told);
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void Taking_the_spare_for_gold_spends_its_price_keeps_the_save_and_the_attempt_goes_on()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            bool taken = fixture.Navigator.Take(PaidOption.SpareForGold, new MoveCount(0));

            Assert.True(taken);
            Assert.Equal(new Gold(50), fixture.Navigator.Gold);
            Assert.Equal(new Gold(50), fixture.Saves.Written[^1].Gold);
            Assert.Equal(new Outcome.InPlay(), fixture.Playing.Session.Outcome);
            Assert.True(fixture.Playing.Session.SpareUsed);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.Equal(new[] { "shown 3 at 200", "gold Spare 150 to 50", "answered SpareForGold at 200" }, fixture.Book.Told);
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void Gold_short_of_the_price_takes_nothing()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(100), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            bool affords = fixture.Navigator.CanAfford(PaidOption.SpareForGold);
            bool taken = fixture.Navigator.Take(PaidOption.SpareForGold, new MoveCount(0));

            Assert.False(affords);
            Assert.True(fixture.Navigator.CanAfford(PaidOption.RewindForGold));
            Assert.False(taken);
            Assert.IsType<Outcome.Failed>(fixture.Playing.Session.Outcome);
            Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            Assert.Equal(new Gold(100), fixture.Navigator.Gold);
        }

        [Fact]
        public void A_rewind_for_gold_goes_back_the_moves_chosen_within_the_screen_s_limit()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(60), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            int movesAtTheFail = fixture.Playing.Session.MovesMade.Value;

            bool beyondTheLimit = fixture.Navigator.Take(PaidOption.RewindForGold, new MoveCount(3));
            bool taken = fixture.Navigator.Take(PaidOption.RewindForGold, new MoveCount(2));

            Assert.False(beyondTheLimit);
            Assert.True(taken);
            Assert.Equal(movesAtTheFail - 2, fixture.Playing.Session.MovesMade.Value);
            Assert.Equal(new Gold(10), fixture.Navigator.Gold);
            Assert.Equal(new[] { "shown 3 at 60", "gold Rewind 50 to 10", "answered RewindForGold 2 at 60" }, fixture.Book.Told);
        }

        [Fact]
        public void The_ad_grants_the_spare_and_counts_toward_the_attempt_s_ads()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            bool taken = fixture.Navigator.Take(PaidOption.AdForSpare, new MoveCount(0));

            Assert.True(taken);
            Assert.Equal(new Gold(0), fixture.Navigator.Gold);
            Assert.True(fixture.Playing.Session.SpareUsed);
            Assert.Equal(new[] { "shown 3 at 0", "ad Spare Completed 1", "answered AdForSpare at 0" }, fixture.Book.Told);
        }

        [Fact]
        public void No_ad_is_offered_in_the_player_s_first_game()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.InProgress, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            var screen = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold }, screen.Paid);
            Assert.False(fixture.Navigator.Take(PaidOption.AdForSpare, new MoveCount(0)));
        }

        [Fact]
        public void Retry_after_a_screen_declines_its_options_and_ends_the_attempt_as_the_fail_once()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            GameSession failed = fixture.Playing.Session;

            fixture.Navigator.Again();
            fixture.Navigator.BackToList();

            Assert.Equal(new[] { "shown 3 at 0", "answered none at 0" }, fixture.Book.Told);
            Assert.Equal(1, fixture.Log.Told.Count(line => line == "end " + RecordingLog.Id(failed) + " slots_full"));
            Assert.IsType<AppScreen.LevelList>(fixture.Navigator.Screen);
        }

        [Fact]
        public void A_fail_nothing_can_let_go_on_ends_the_attempt_at_once()
        {
            Fixture fixture = OwnerAt(1, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            FailChoices shown = Shown(fixture.Navigator);
            int endsAtOnce = fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal));

            fixture.Navigator.Again();

            Assert.IsType<FailChoices.RetryOnly>(shown);
            Assert.Equal(1, endsAtOnce);
            Assert.Equal(1, fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal)));
            Assert.Empty(fixture.Book.Told);
        }

        [Fact]
        public void The_free_spare_of_Levels_5_to_11_is_taken_and_the_save_counts_it()
        {
            Fixture fixture = OwnerAt(5, new Gold(500), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            Assert.IsType<FailChoices.FreeSpare>(Shown(fixture.Navigator));
            Assert.False(fixture.Navigator.Take(PaidOption.SpareForGold, new MoveCount(0)));
            bool taken = fixture.Navigator.TakeFreeSpare();

            Assert.True(taken);
            Assert.Equal(1, fixture.Saves.Written[^1].FreeSpares);
            Assert.Equal(new Gold(500), fixture.Navigator.Gold);
            Assert.Equal(new Outcome.InPlay(), fixture.Playing.Session.Outcome);
            Assert.Empty(fixture.Book.Told);
            Assert.False(fixture.Navigator.TakeFreeSpare());
        }

        [Fact]
        public void A_win_pays_its_gold_and_ends_the_first_game()
        {
            Fixture fixture = OwnerAt(1, new Gold(7), FirstGame.InProgress, new FixedAnalyst(NearMissAndRewind));
            GameSession session = fixture.Playing.Session;

            Win(session);

            Gold paid = TestGold.ForWin(session.Entry, Stars.For(session.Peak, session.Entry.PeakPar));
            Assert.Equal(new Gold(7 + paid.Value), fixture.Navigator.Gold);
            Assert.Equal(FirstGame.Completed, fixture.Saves.Written[^1].FirstGame);
            Assert.Equal(new[] { "gold Win " + paid.Value + " to " + (7 + paid.Value) }, fixture.Book.Told);
        }

        [Fact]
        public void The_Example_shows_nothing_on_a_fail_and_pays_nothing_for_a_win()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(0, new Gold(0), FirstGame.InProgress, analyst);

            SessionTaps.TapAll(fixture.Playing.Session, 0, 3, 1, 8);
            FailChoices shown = Shown(fixture.Navigator);
            fixture.Navigator.Again();
            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen);
            Win(again.Session);

            Assert.IsType<FailChoices.RetryOnly>(shown);
            Assert.False(analyst.Asked);
            Assert.Equal(new Gold(0), fixture.Navigator.Gold);
            Assert.Equal(FirstGame.InProgress, fixture.Saves.Read().TryGet(out TestSave? kept) ? kept.FirstGame : FirstGame.Completed);
            Assert.Empty(fixture.Book.Told);
        }

        /// <summary>The owner's navigator on form A with the save's gold and first game, the entry at this index open.</summary>
        private static Fixture OwnerAt(int index, Gold gold, FirstGame firstGame, IFailAnalyst analyst)
        {
            var saves = new MemorySaves(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(1), gold, firstGame, freeSpares: 0));
            var log = new RecordingLog();
            var book = new RecordingBook();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), log, book, analyst);
            navigator.Open(index);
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

        private sealed class Fixture
        {
            public Fixture(Navigator navigator, MemorySaves saves, RecordingLog log, RecordingBook book, AppScreen.Playing playing)
            {
                Navigator = navigator;
                Saves = saves;
                Log = log;
                Book = book;
                Playing = playing;
            }

            public Navigator Navigator { get; }

            public MemorySaves Saves { get; }

            public RecordingLog Log { get; }

            public RecordingBook Book { get; }

            public AppScreen.Playing Playing { get; }
        }

        /// <summary>An analyst that hands back the same facts at once, for every fail.</summary>
        private sealed class FixedAnalyst : IFailAnalyst
        {
            private readonly OfferFacts _facts;

            public FixedAnalyst(OfferFacts facts) => _facts = facts;

            public void Analyse(FailedAttempt failed, Action<OfferFacts> done) => done(_facts);
        }

        /// <summary>An analyst that holds the fail until the test hands its facts back, as the game's worker does.</summary>
        private sealed class LaterAnalyst : IFailAnalyst
        {
            private Action<OfferFacts>? _done;

            public bool Asked => _done is not null;

            public void Analyse(FailedAttempt failed, Action<OfferFacts> done) => _done = done;

            public void Finish(OfferFacts facts) => (_done ?? throw new Xunit.Sdk.XunitException("No fail was analysed."))(facts);
        }

        private sealed class RecordingLog : IAttemptLog
        {
            public List<string> Told { get; } = new();

            public static string Id(GameSession session) => session.Entry.Title.ToString() ?? string.Empty;

            public void Started(GameSession session) => Told.Add("start " + Id(session));

            public void Ended(GameSession session, EndedBy endedBy) => Told.Add("end " + Id(session) + " " + EventWords.Of(endedBy));
        }

        private sealed class RecordingBook : IOfferBook
        {
            public List<string> Told { get; } = new();

            public OfferCount FailScreensThisSession { get; set; } = new OfferCount(0);

            public RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt) =>
                new(firstGame, thisAttempt, ThisSession: new AdCount(0), ThisUtcDay: new AdCount(0));

            public void ScreenShown(FailChoices.Screen screen, Gold balance) => Told.Add("shown " + screen.Paid.Count + " at " + balance.Value);

            public void ScreenAnswered(FailChoices.Screen screen, Gold balance, OfferCount screensThisSession, OfferAnswer answer)
            {
                string taken = answer.Taken.TryGet(out PaidOption option) ? option.ToString() : "none";
                string moves = answer.Rewound.Value > 0 ? " " + answer.Rewound.Value : string.Empty;
                Told.Add("answered " + taken + moves + " at " + balance.Value);
            }

            public void GoldChanged(GoldSource source, Gold amount, Gold balance) => Told.Add("gold " + source + " " + amount.Value + " to " + balance.Value);

            public void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt) => Told.Add("ad " + grant + " " + firstGame + " " + thisAttempt.Value);
        }
    }
}
