using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleMeta;
using Xunit;
using StarRating = CoveredLot.Core.Session.StarRating;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The gold two phones' copies come to (ProgressCopy.GoldBy, docs/play-games.md): what the levels, the days and the grounds
    /// have paid counts once, on however many phones they were reached, and what was bought and spent counts on every phone.
    /// </summary>
    public sealed class ProgressCopyGoldTests
    {
        /// <summary>A campaign of a plain level, a covered one, a slot without a level, and a plain level more.</summary>
        private static readonly PackIndex Shipped = new(
            ShippedPacks.IdOf(ShippedPack.Campaign), PackVersion.First, ReadOnlyArray.Of(SlotKind.Plain, SlotKind.Covered, SlotKind.Empty, SlotKind.Plain));

        [Fact]
        public void A_new_player_has_no_gold() => Assert.Equal(new Gold(0), GoldOf(SampleCopies.Text()));

        [Theory]
        [InlineData("1", 15)]
        [InlineData("3", 25)]
        [InlineData("01", 25)]
        [InlineData("03", 35)]
        [InlineData("32", 55)]
        [InlineData("3203", 80)]
        public void A_level_has_paid_for_its_kind_and_for_its_stars(string stars, int gold) =>
            Assert.Equal(new Gold(gold), GoldOf(SampleCopies.Text(next: stars.Length, stars: stars)));

        [Theory]
        [InlineData("003", 25)]
        [InlineData("000002", 20)]
        public void A_level_that_is_on_the_map_no_more_has_paid_as_a_plain_one(string stars, int gold) =>
            Assert.Equal(new Gold(gold), GoldOf(SampleCopies.Text(next: stars.Length, stars: stars)));

        [Theory]
        [InlineData("1", 0)]
        [InlineData("2", 10)]
        [InlineData("3", 10)]
        [InlineData("4", 20)]
        [InlineData("5", 30)]
        [InlineData("50125", 70)]
        public void A_day_has_paid_at_least_for_the_stars_its_mark_tells_of(string marks, int gold) =>
            Assert.Equal(new Gold(gold), GoldOf(SampleCopies.Text(days: SampleCopies.Days("2026-12-17", marks))));

        [Fact]
        public void A_ground_came_with_its_gold_and_a_skin_from_the_shop_with_none() =>
            Assert.Equal(new Gold(100 + 3650), GoldOf(SampleCopies.Text(skins: "\"brick\",\"cobble\",\"brass\"")));

        [Fact]
        public void What_both_phones_have_reached_pays_once_and_what_was_bought_and_spent_counts_on_each()
        {
            // The old phone: both levels with three stars, a day solved, and 45 gold of all that spent.
            string old = SampleCopies.Text(
                next: 2, stars: "33", days: SampleCopies.Days("2026-12-17", "5"), phones: SampleCopies.Share('1', turn: 3, gold: -45));

            // The new one: the first level and the same day once more, and 600 gold bought.
            string fresh = SampleCopies.Text(
                next: 1, stars: "2", days: SampleCopies.Days("2026-12-17", "3"), phones: SampleCopies.Share('2', turn: 1, gold: 600, spentCents: 199));

            Assert.Equal((45, 630), (GoldOf(old).Value, GoldOf(fresh).Value));
            Assert.Equal(new Gold(45 + 600), SampleCopies.Read(old).JoinedWith(SampleCopies.Read(fresh)).GoldBy(Shipped));
        }

        [Fact]
        public void Gold_that_two_phones_spent_before_they_heard_of_each_other_leaves_none_and_no_debt_to_see()
        {
            string both = SampleCopies.Text(next: 2, stars: "33", phones: SampleCopies.Share('1', turn: 1, gold: -50) + "," + SampleCopies.Share('2', turn: 1, gold: -50));

            Assert.Equal(new Gold(0), GoldOf(both));
        }

        [Fact]
        public void More_gold_than_the_game_can_count_stays_the_most_it_can()
        {
            string rich = SampleCopies.Text(phones: SampleCopies.Share('1', turn: 1, gold: 2_000_000_000) + "," + SampleCopies.Share('2', turn: 1, gold: 2_000_000_000));

            Assert.Equal(new Gold(int.MaxValue), GoldOf(rich));
        }

        [Fact]
        public void A_level_has_paid_what_its_wins_paid_one_after_another()
        {
            CatalogueEntry[] entries = ShippedCatalogue.Listed().Select(level => level.Entry).ToArray();
            StarRating[] ratings = { StarRating.One, StarRating.Two, StarRating.Three };
            var wins = from entry in new[] { entries.First(entry => entry.HasCovers), entries.First(entry => !entry.HasCovers) }
                       from first in ratings
                       from later in ratings
                       select (entry, first, later);

            Assert.All(wins, win =>
            {
                int paid = TestGold.ForWin(win.entry, win.first, Option.None<StarRating>()).Value + TestGold.ForWin(win.entry, win.later, Option.Some(win.first)).Value;
                var alone = new PackIndex(ShippedPacks.IdOf(ShippedPack.Campaign), PackVersion.First, ReadOnlyArray.Of(win.entry.HasCovers ? SlotKind.Covered : SlotKind.Plain));
                char best = (char)('0' + Math.Max((int)win.first, (int)win.later));

                Assert.Equal(new Gold(paid), SampleCopies.Read(SampleCopies.Text(next: 1, stars: best.ToString())).GoldBy(alone));
            });
        }

        private static Gold GoldOf(string text) => SampleCopies.Read(text).GoldBy(Shipped);
    }
}
