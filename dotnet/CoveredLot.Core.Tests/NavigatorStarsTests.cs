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
using SharedClient.Analytics;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The stars of the levels won, through the navigator (P12 item 5's win screen): a win keeps its level's stars in the
    /// save at once, with its gold, and the home screen's cells show them, after a relaunch too; a later win keeps the most
    /// stars of the level's wins, and pays nothing when it earns fewer (Q125). A win after a rewind earns the stars of the
    /// attempt's peak, the moves the rewind took back included (Q123), and their gold. The Example keeps none, and the
    /// owner's other form starts with none.
    /// </summary>
    public sealed class NavigatorStarsTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        /// <summary>The longest rewind the engine allows (shared §2), which the analyst's facts let the fail screen offer whole.</summary>
        private const int LongestRewind = 5;

        private static readonly OfferFacts RewindWhole = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(LongestRewind));

        [Fact]
        public void A_win_keeps_its_level_s_stars_in_the_save_with_its_gold_and_the_home_cells_show_them_after_a_relaunch_too()
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.Play();
            GameSession session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

            PlayParPath(session);
            navigator.BackToList();
            var relaunched = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            StarRating rating = Stars.For(session.Peak, session.Entry.PeakPar);
            TestSave kept = TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(6)).WithGold(navigator.Gold).WithFirstGameOver().WithLevelWon(new LevelNumber(5), rating);
            Assert.Equal(kept, Assert.Single(saves.Written));
            Assert.Equal(Option.Some(rating), Assert.IsType<AppScreen.Home>(navigator.Screen).Stars.Of(new LevelNumber(5)));
            Assert.Equal(Option.Some(rating), Assert.IsType<AppScreen.Home>(relaunched.Screen).Stars.Of(new LevelNumber(5)));
            Assert.False(Assert.IsType<AppScreen.Home>(relaunched.Screen).Stars.Of(new LevelNumber(4)).HasValue);
        }

        [Fact]
        public void A_win_after_a_rewind_earns_the_stars_of_the_attempt_s_peak_and_their_gold()
        {
            (int index, IReadOnlyList<PieceId> losing) = RescuableFrom(12);
            Navigator navigator = OwnerAt(index, new Gold(200), LevelStars.None, out MemorySaves saves, out GameSession session);

            LosingOrders.Play(session, losing);
            Peak atTheFail = session.Peak;
            navigator.FailCardShown();
            bool rewound = navigator.Take(PaidOption.RewindForGold, new MoveCount(losing.Count));
            PlayParPath(session);

            StarRating rating = Stars.For(atTheFail, session.Entry.PeakPar);
            Assert.True(rewound);
            Assert.Equal(atTheFail.Bays, session.Peak.Bays);
            Assert.NotEqual(StarRating.Three, rating);
            Assert.Equal(Option.Some(rating), saves.Written[^1].Stars.Of(new LevelNumber(index)));
            Assert.Equal(new Gold(200 - TestGold.RewindPrice.Value + TestGold.ForWin(session.Entry, rating, Option.None<StarRating>()).Value), navigator.Gold);
        }

        [Fact]
        public void A_later_win_with_fewer_stars_keeps_the_most_stars_of_the_level_s_wins_and_pays_nothing()
        {
            (int index, IReadOnlyList<PieceId> losing) = RescuableFrom(12);
            LevelStars three = LevelStars.None.Won(new LevelNumber(index), StarRating.Three);
            Navigator navigator = OwnerAt(index, new Gold(200), three, out MemorySaves saves, out GameSession session);

            LosingOrders.Play(session, losing);
            navigator.FailCardShown();
            Assert.True(navigator.Take(PaidOption.RewindForGold, new MoveCount(losing.Count)));
            PlayParPath(session);

            Assert.NotEqual(StarRating.Three, Stars.For(session.Peak, session.Entry.PeakPar));
            Assert.Equal(three, saves.Written[^1].Stars);
            Assert.Equal(new Gold(200 - TestGold.RewindPrice.Value), navigator.Gold);
        }

        [Fact]
        public void The_Example_s_win_keeps_no_stars()
        {
            OwnerAt(0, new Gold(0), LevelStars.None, out MemorySaves saves, out GameSession session);

            PlayParPath(session);

            Assert.Empty(saves.Written);
        }

        [Fact]
        public void The_owner_s_other_form_starts_with_no_stars()
        {
            LevelStars won = LevelStars.None.Won(new LevelNumber(1), StarRating.Three);
            var saves = new MemorySaves(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(1), new Gold(0), FirstGame.Completed, 0, won));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.SwitchForm();

            Assert.Equal(TestForms.PackOf(TestForm.B), saves.Written[^1].Pack);
            Assert.Equal(LevelStars.None, saves.Written[^1].Stars);
        }

        /// <summary>The owner's navigator on form A with the save's gold and stars, the entry at this index open; its fails show their choices at once.</summary>
        private static Navigator OwnerAt(int index, Gold gold, LevelStars stars, out MemorySaves saves, out GameSession session)
        {
            saves = new MemorySaves(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(1), gold, FirstGame.Completed, 0, stars));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), new RecordingAttemptLog(), new RecordingOfferBook(), new FixedAnalyst(RewindWhole));
            navigator.Open(index);
            session = Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;
            return navigator;
        }

        /// <summary>
        /// Form A's first plain level at or after this level number that a rewind can take back whole, with its losing order:
        /// one that loses in no more moves than the longest rewind, at a peak that earns fewer than three stars, so that the
        /// par path played after the rewind peaks lower than the attempt did.
        /// </summary>
        private static (int Index, IReadOnlyList<PieceId> Losing) RescuableFrom(int level)
        {
            ReadOnlyArray<CatalogueEntry> entries = ShippedCatalogue.Entries(TestForm.A);
            for (int index = level; index < entries.Count; index++)
            {
                CatalogueEntry entry = entries[index];
                var losing = new List<PieceId>();
                if (!entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered) && LosesBelowThreeStars(entry, losing))
                {
                    return (index, losing);
                }
            }

            throw new Xunit.Sdk.XunitException("Form A has no plain level from Level " + level + " that a rewind takes back whole.");
        }

        /// <summary>
        /// Extends <paramref name="order"/>, depth first with the vehicles in their order, to a tap order of at most the longest
        /// rewind's moves that loses the level at a peak earning fewer than three stars. Returns whether one was found.
        /// </summary>
        private static bool LosesBelowThreeStars(CatalogueEntry entry, List<PieceId> order)
        {
            if (order.Count == LongestRewind)
            {
                return false;
            }

            foreach (Vehicle vehicle in entry.Level.Vehicles)
            {
                var probe = new GameSession(entry);
                LosingOrders.Play(probe, order);
                if (!(probe.Tap(vehicle.Id) is TapFeedback.Moved))
                {
                    continue;
                }

                order.Add(vehicle.Id);
                bool lost = probe.Outcome is Outcome.Failed && Stars.For(probe.Peak, entry.PeakPar) != StarRating.Three;
                if (lost || (probe.Outcome is Outcome.InPlay && LosesBelowThreeStars(entry, order)))
                {
                    return true;
                }

                order.RemoveAt(order.Count - 1);
            }

            return false;
        }

        /// <summary>Wins the session's level from its start along the winning order the engine's par search finds.</summary>
        private static void PlayParPath(GameSession session)
        {
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(500_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.Equal(new Outcome.Won(), session.Outcome);
        }
    }
}
