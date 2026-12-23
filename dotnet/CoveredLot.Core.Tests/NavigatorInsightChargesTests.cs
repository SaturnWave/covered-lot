using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's Insight charges through the navigator (Q105, Q124), on form A's levels. A stall or a fail on a covered
    /// level makes the teaching due, and so does the first covered level from Level 27 on, each only where a cover can still
    /// be lifted. Taught, the player holds three charges: one goes with each cover lifted, once a level, and that cover stays
    /// open after a retry, on another day and with the game started again. Every third covered level won for the first time
    /// earns one. What needs no desk NavigatorInsightTests holds; the charge of a solved daily NavigatorDailyTests.
    /// </summary>
    public sealed class NavigatorInsightChargesTests
    {
        private const long TwentySeconds = 20_000;

        /// <summary>From here on a covered level teaches Insight as it begins, also to a player who has neither stalled nor failed under a cover.</summary>
        private const int LevelTwentySeven = 27;

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode =
            TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        private static readonly OfferFacts SpareCanStillWin = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        /// <summary>Form A's covered levels before Level 27, by their index in the list.</summary>
        private static readonly IReadOnlyList<int> Covered = LevelsOf(TestForm.A).Where(level => level.Entry.HasCovers && level.Index < LevelTwentySeven).Select(level => level.Index).ToArray();

        /// <summary>Form A's first level without a cover.</summary>
        private static readonly int Plain = LevelsOf(TestForm.A).First(level => !level.Entry.HasCovers).Index;

        private readonly ManualClock _clock = new(0);

        private MemoryInsightBooks _books = new();

        private MemorySaves _saves = new(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(200)).WithFirstGameOver());

        [Fact]
        public void Before_the_teaching_the_player_has_no_Insight()
        {
            Navigator navigator = StartedOn(Covered[0]);
            PieceId covered = CoveredVehicleOf(navigator);

            Assert.False(navigator.HasInsight);
            Assert.False(navigator.InsightCharges.HasValue);
            Assert.False(navigator.UseInsight(covered));
            Assert.True(InPlay(navigator).IsShownCovered(covered));
            Assert.False(navigator.IsInsightDue);
        }

        [Fact]
        public void A_stall_on_a_covered_level_makes_the_teaching_due_until_the_level_is_touched()
        {
            Navigator navigator = StartedOn(Covered[0]);

            _clock.Ms = TwentySeconds;
            bool atTwentySeconds = navigator.IsInsightDue;
            _clock.Ms++;
            bool afterThem = navigator.IsInsightDue;
            InPlay(navigator).Touched();
            bool touched = navigator.IsInsightDue;

            Assert.Equal((false, true, false), (atTwentySeconds, afterThem, touched));
        }

        [Fact]
        public void A_fail_on_a_covered_level_makes_it_due_from_the_next_attempt_on_wherever_a_cover_can_be_lifted()
        {
            Navigator navigator = StartedOn(Covered[0]);

            LotPlays.Lose(InPlay(navigator));
            bool onTheFail = navigator.IsInsightDue;
            navigator.Again();
            bool onTheRetry = navigator.IsInsightDue;
            navigator.Open(Plain);
            bool onAPlainLevel = navigator.IsInsightDue;
            navigator.Open(Covered[1]);
            bool onAnotherCoveredOne = navigator.IsInsightDue;
            _ = navigator.Concede();
            bool givenUp = navigator.IsInsightDue;

            Assert.Equal((false, true, false, true, false), (onTheFail, onTheRetry, onAPlainLevel, onAnotherCoveredOne, givenUp));
        }

        [Fact]
        public void A_fail_that_a_spare_rescues_makes_it_due_in_the_same_attempt()
        {
            Navigator navigator = Covered.Select(FailedOn).First(failed => HasACoverDown(InPlay(failed)));
            navigator.FailCardShown();
            bool onTheFail = navigator.IsInsightDue;

            bool wentOn = navigator.Take(PaidOption.SpareForGold, new MoveCount(0));

            Assert.Equal((false, true, true), (onTheFail, wentOn, navigator.IsInsightDue));
        }

        [Fact]
        public void A_stall_or_a_fail_on_a_level_without_a_cover_teaches_nothing()
        {
            Navigator navigator = StartedOn(Plain);

            _clock.Ms = TwentySeconds * 3;
            bool stalled = navigator.IsInsightDue;
            LotPlays.Lose(InPlay(navigator));
            navigator.Open(Covered[0]);

            Assert.False(stalled);
            Assert.False(navigator.IsInsightDue);
        }

        [Fact]
        public void A_stall_with_every_cover_lifted_waits_for_a_level_that_has_one()
        {
            Navigator navigator = StartedOn(Covered[0]);
            GameSession session = InPlay(navigator);
            ReadOnlyArray<PuzzleCore.Jam.Exit> path = LotPlays.ParPathOf(session.Entry.Level);
            int moves = 0;
            while (HasACoverDown(session))
            {
                _ = session.Tap(path[moves++].Piece);
            }

            _clock.Ms = TwentySeconds * 2;

            Assert.True(session.IsStalled, "The level is still in play once its last cover is up.");
            Assert.False(navigator.IsInsightDue);
        }

        [Theory]
        [InlineData(TestForm.A, 26, 28)]
        [InlineData(TestForm.B, 25, 27)]
        public void From_level_27_on_the_first_covered_level_teaches_it_as_it_begins(TestForm form, int lastBefore, int first)
        {
            _saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(form)));
            int[] covered = LevelsOf(form).Where(level => level.Entry.HasCovers).Select(level => level.Index).ToArray();
            Navigator navigator = StartedOn(lastBefore);

            bool onTheOneBefore = navigator.IsInsightDue;
            navigator.Open(first);
            bool onTheFirst = navigator.IsInsightDue;
            navigator.Open(covered[^1]);

            Assert.Equal((lastBefore, first), (covered.Last(index => index < LevelTwentySeven), covered.First(index => index >= LevelTwentySeven)));
            Assert.Equal((false, true, true), (onTheOneBefore, onTheFirst, navigator.IsInsightDue));
        }

        [Fact]
        public void Taught_the_player_holds_three_charges_and_is_not_taught_again()
        {
            Navigator navigator = StartedOn(LevelsOf(TestForm.A).First(level => level.Entry.HasCovers && level.Index >= LevelTwentySeven).Index);

            navigator.InsightTaught();

            Assert.Equal(Option.Some(3), navigator.InsightCharges);
            Assert.True(navigator.HasInsight);
            Assert.True(navigator.CanUseInsight);
            Assert.False(navigator.IsInsightDue);
        }

        [Fact]
        public void Each_level_s_one_Insight_costs_a_charge_and_its_cover_stays_open_with_the_game_started_again()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            Navigator navigator = StartedOn(Covered[0]);
            PieceId covered = CoveredVehicleOf(navigator);

            bool lifted = navigator.UseInsight(covered);
            navigator.Again();
            bool openAfterARetry = !InPlay(navigator).IsShownCovered(covered);
            Navigator restarted = StartedOn(Covered[0]);
            bool openInANewGame = !InPlay(restarted).IsShownCovered(covered);
            bool twice = restarted.CanUseInsight;
            restarted.Open(Covered[1]);

            Assert.Equal((true, true, true, false), (lifted, openAfterARetry, openInANewGame, twice));
            Assert.Equal(Option.Some(2), restarted.InsightCharges);
            Assert.True(restarted.CanUseInsight);
            Assert.Single(_books.Written);
        }

        [Fact]
        public void A_vehicle_that_stands_open_costs_no_charge()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            Navigator navigator = StartedOn(Covered[0]);
            PieceId open = InPlay(navigator).Entry.Level.Vehicles.First(vehicle => !vehicle.StartsCovered).Id;

            bool lifted = navigator.UseInsight(open);

            Assert.False(lifted);
            Assert.Equal(Option.Some(3), navigator.InsightCharges);
            Assert.Empty(_books.Written);
        }

        [Fact]
        public void With_no_charge_left_the_player_has_Insight_and_cannot_use_it()
        {
            _books = MemoryInsightBooks.WithCharges(0);
            Navigator navigator = StartedOn(Covered[0]);
            PieceId covered = CoveredVehicleOf(navigator);

            Assert.True(navigator.HasInsight);
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(covered));
            Assert.True(InPlay(navigator).IsShownCovered(covered));
        }

        [Fact]
        public void The_third_covered_level_won_for_the_first_time_earns_a_charge()
        {
            _books = MemoryInsightBooks.WithCharges(0);
            Navigator navigator = Started();

            int[] charges = new[] { Covered[0], Covered[1], Covered[0], Plain, Covered[2] }.Select(index => ChargesAfterWinning(navigator, index)).ToArray();

            Assert.Equal(new[] { 0, 0, 0, 0, 1 }, charges);
        }

        [Fact]
        public void The_other_form_s_levels_keep_their_own_covers()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            int inBoth = LevelsOf(TestForm.B).First(level => level.Entry.HasCovers && Covered.Contains(level.Index)).Index;
            Navigator navigator = StartedOn(inBoth);
            PieceId covered = CoveredVehicleOf(navigator);
            _ = navigator.UseInsight(covered);

            navigator.SwitchForm();
            navigator.Open(inBoth);
            bool usableInB = navigator.CanUseInsight;
            navigator.SwitchForm();
            navigator.Open(inBoth);

            Assert.True(usableInB);
            Assert.False(navigator.CanUseInsight);
            Assert.False(InPlay(navigator).IsShownCovered(covered));
        }

        [Fact]
        public void The_Example_teaches_no_Insight_and_has_none()
        {
            Navigator untaught = StartedOn(0);
            _clock.Ms = TwentySeconds * 2;
            bool due = untaught.IsInsightDue;
            _books = MemoryInsightBooks.WithCharges(3);

            Assert.False(due);
            Assert.False(StartedOn(0).CanUseInsight);
        }

        [Fact]
        public void A_tester_has_no_charges_and_is_not_taught()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            _saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(LevelTwentySeven)));
            Navigator navigator = Started();
            navigator.Play();

            Assert.False(navigator.HasInsight);
            Assert.False(navigator.InsightCharges.HasValue);
            Assert.False(navigator.IsInsightDue);
            Assert.False(navigator.UseInsight(CoveredVehicleOf(navigator)));
            Assert.False(navigator.CoveredLevelsWonWithoutInsight().HasValue);
        }

        /// <summary>
        /// Four covered levels are won: one before Insight was there, one with its cover lifted, one without, and one whose
        /// cover the player lifted when they played it again. The plain level counts for nothing.
        /// </summary>
        [Fact]
        public void The_stats_count_the_covered_levels_won_without_Insight()
        {
            _books = MemoryInsightBooks.WithCharges(3);
            _saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(Covered[3]), StarRating.One));
            Navigator navigator = StartedOn(Covered[0]);
            _ = navigator.UseInsight(CoveredVehicleOf(navigator));
            LotPlays.WinAtPar(InPlay(navigator));
            _ = ChargesAfterWinning(navigator, Covered[1]);
            _ = ChargesAfterWinning(navigator, Covered[2]);
            _ = ChargesAfterWinning(navigator, Plain);
            navigator.Open(Covered[2]);
            _ = navigator.UseInsight(CoveredVehicleOf(navigator));
            LotPlays.WinAtPar(InPlay(navigator));

            Assert.Equal(Option.Some(3), navigator.CoveredLevelsWonWithoutInsight());
        }

        private Navigator StartedOn(int index)
        {
            Navigator navigator = Started();
            navigator.Open(index);
            return navigator;
        }

        /// <summary>The navigator of a game just started, on a level whose first attempt has failed.</summary>
        private Navigator FailedOn(int index)
        {
            Navigator navigator = StartedOn(index);
            LotPlays.Lose(InPlay(navigator));
            return navigator;
        }

        /// <summary>The navigator of a game just started over the save and the book kept so far.</summary>
        private Navigator Started() => new(
            _saves,
            new RecordingCatalogues().Load,
            TestOwner,
            _clock,
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new FixedAnalyst(SpareCanStillWin),
            Desks.None.With(new InsightDesk(_books)));

        private static int ChargesAfterWinning(Navigator navigator, int index)
        {
            navigator.Open(index);
            LotPlays.WinAtPar(InPlay(navigator));
            return navigator.InsightCharges.Or(-1);
        }

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        private static bool HasACoverDown(GameSession session) => session.Entry.Level.Vehicles.Any(vehicle => session.IsShownCovered(vehicle.Id));

        private static PieceId CoveredVehicleOf(Navigator navigator) =>
            InPlay(navigator).Entry.Level.Vehicles.First(vehicle => InPlay(navigator).IsShownCovered(vehicle.Id)).Id;

        /// <summary>The form's levels, Level 1 first, each with its index in the list.</summary>
        private static IEnumerable<(int Index, CatalogueEntry Entry)> LevelsOf(TestForm form) =>
            Assert.IsType<CatalogueResult.Ready>(LevelCatalogue.Load(new DiskLevelTexts(), form)).Entries.Select((entry, index) => (index, entry)).Skip(1);
    }
}
