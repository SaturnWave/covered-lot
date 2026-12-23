using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What a square or a wide window has of the rating board's list for a player who is on it, at any place and on a board of
    /// any length, from the module's own answer (docs/design-q198/pick/board.html, "top"; DuelSamplesTests has the design's own
    /// case). Two halves stand side by side, each as high as eleven rows at most, of which the player's plate takes three. The
    /// plate lies on the first half as long as it has room there; on the second, one row to four stand over it. The player
    /// always sees who is right above them and right below, and rows are left out only between the halves.
    /// </summary>
    public sealed class RatingBoardPictureTests : DuelServerTests
    {
        private const int RowsOfAHalf = 11;
        private const int RowsOfThePlate = 3;

        [Theory]
        [InlineData(1, 1, "[1]")]
        [InlineData(5, 3, "1-2 [3] 4-5")]
        [InlineData(9, 1, "[1] 2-9")]
        [InlineData(10, 1, "[1] 2-9+ | 10")]
        [InlineData(20, 1, "[1] 2-9+ | 10-20")]
        [InlineData(100, 1, "[1] 2-9+ | 10-20+")]
        [InlineData(100, 8, "1-7 [8] 9+ | 10-20+")]
        [InlineData(100, 9, "1-8 [9]+ | 10-20+")]
        [InlineData(100, 10, "1-8+ | 9 [10] 11-17+")]
        [InlineData(100, 12, "1-10+ | 11 [12] 13-19+")]
        [InlineData(100, 13, "1-11+ | 12 [13] 14-20+")]
        [InlineData(100, 16, "1-11+ | 12-15 [16] 17-20+")]
        [InlineData(100, 17, "1-11+ | 13-16 [17] 18-21+")]
        [InlineData(100, 50, "1-11+ | 46-49 [50] 51-54+")]
        [InlineData(100, 97, "1-11+ | 92-96 [97] 98-100")]
        [InlineData(100, 100, "1-11+ | 92-99 [100]")]
        [InlineData(12, 12, "1-10+ | 11 [12]")]
        [InlineData(14, 13, "1-11+ | 12 [13] 14")]
        public void The_halves_show_the_top_and_the_player_s_part_of_the_list(int players, int place, string halves)
        {
            Assert.Equal(halves, string.Join(" | ", HalvesOf(players, place).Select(half => DuelWords.PlacesOf(half) + (half.GoesOn ? "+" : string.Empty))));
        }

        [Theory]
        [InlineData(2)]
        [InlineData(11)]
        [InlineData(15)]
        [InlineData(21)]
        [InlineData(100)]
        public void At_every_place_both_neighbours_show_and_no_half_is_higher_than_the_other_can_be(int players)
        {
            foreach (int place in Enumerable.Range(1, players))
            {
                ReadOnlyArray<RatingListPicture> halves = HalvesOf(players, place);

                List<int> places = halves.SelectMany(PlacesOn).ToList();
                Assert.Equal(places.OrderBy(shown => shown), places);
                Assert.Equal(places.Distinct(), places);
                Assert.Equal(1, places[0]);
                Assert.Superset(new HashSet<int> { Math.Max(place - 1, 1), place, Math.Min(place + 1, players) }, places.ToHashSet());
                Assert.All(halves, half => Assert.InRange(half.Above.Count + half.Below.Count + (half.You.HasValue ? RowsOfThePlate : 0), 1, RowsOfAHalf));
                Assert.Equal(places[^1] < players, halves[halves.Count - 1].GoesOn);
            }
        }

        /// <summary>The places on a half, the player's among them; no two players of these boards share one.</summary>
        private static IEnumerable<int> PlacesOn(RatingListPicture half) => half.Above.Select(row => PlaceOf(row.Place))
            .Concat(half.You.TryGet(out RatingYouPicture? you) ? new[] { PlaceOf(you.Place) } : Array.Empty<int>())
            .Concat(half.Below.Select(row => PlaceOf(row.Place)));

        private static int PlaceOf(Option<string> place) => int.Parse(DuelWords.Or(place), System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The page of a player at this place of a board with so many players, each rated a point under the one above.</summary>
        private static ReadOnlyArray<RatingListPicture> HalvesOf(int players, int place)
        {
            var server = new ModuleDuelServer(Noon, PoolBoards.Boards(1));
            foreach (int each in Enumerable.Range(1, players))
            {
                string player = each == place ? ModuleDuelServer.Player : "player-at-" + DuelWords.Number(each);
                server.Cloud.ChangeRecord(player, _ => Rated(2000 - each, Noon, deviation: 60, Badges.Of(1, each)));
            }

            TestSave owner = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);
            Navigator navigator = DuelNavigators.Started(server, Option.Some(new MemoryDuelBooks()), new MemorySaves(owner), () => { });
            navigator.ShowDuels();
            navigator.ShowRatingBoard();
            RatingBoardPicture page = RatingBoardPicture.Of(Assert.IsType<AppScreen.RatingBoard>(navigator.Screen));
            return Assert.IsType<RatingBoardBodyPicture.InTheTop>(page.Body).Halves;
        }
    }
}
