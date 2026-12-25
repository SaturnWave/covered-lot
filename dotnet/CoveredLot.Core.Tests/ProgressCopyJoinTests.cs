using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Randomness;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// How the copies of two phones come together (ProgressCopy.JoinedWith, docs/play-games.md): what either has stays, and it
    /// comes to the same whichever phone finds a connection first, however often, whatever an answer lost on its way did.
    /// </summary>
    public sealed class ProgressCopyJoinTests
    {
        private const int Draws = 400;

        [Fact]
        public void Two_copies_come_to_the_same_whichever_comes_first()
        {
            Pcg32 random = Pcg32.Seeded(2, 0);
            for (int number = 0; number < Draws; number++)
            {
                ProgressCopy one = SampleCopies.Drawn(random);
                ProgressCopy other = SampleCopies.Drawn(random);

                Assert.Equal(TextOf(one.JoinedWith(other)), TextOf(other.JoinedWith(one)));
            }
        }

        [Fact]
        public void Three_copies_come_to_the_same_whichever_two_meet_first()
        {
            Pcg32 random = Pcg32.Seeded(3, 0);
            for (int number = 0; number < Draws; number++)
            {
                ProgressCopy one = SampleCopies.Drawn(random);
                ProgressCopy other = SampleCopies.Drawn(random);
                ProgressCopy third = SampleCopies.Drawn(random);

                Assert.Equal(TextOf(one.JoinedWith(other).JoinedWith(third)), TextOf(one.JoinedWith(other.JoinedWith(third))));
            }
        }

        [Fact]
        public void A_copy_sent_again_or_sent_late_changes_nothing()
        {
            Pcg32 random = Pcg32.Seeded(4, 0);
            for (int number = 0; number < Draws; number++)
            {
                ProgressCopy one = SampleCopies.Drawn(random);
                ProgressCopy joined = one.JoinedWith(SampleCopies.Drawn(random));

                Assert.Equal(TextOf(one), TextOf(one.JoinedWith(one)));
                Assert.Equal(TextOf(joined), TextOf(joined.JoinedWith(one)));
            }
        }

        [Fact]
        public void Of_each_level_the_most_stars_stay_and_the_place_is_the_further_one()
        {
            AssertJoined(
                SampleCopies.Text(next: 7, stars: "33121", unaided: "11001"),
                SampleCopies.Text(next: 4, stars: "3012", unaided: "1"),
                SampleCopies.Text(next: 7, stars: "13021", unaided: "01001"));
        }

        [Fact]
        public void What_was_shown_or_given_on_either_phone_is_not_given_again()
        {
            AssertJoined(
                SampleCopies.Text(isFirstGameOver: true, freeSpares: 2, tags: "\"not\",\"sameAsAhead\",\"touches\"", isTaughtInsight: true),
                SampleCopies.Text(isFirstGameOver: true, freeSpares: 1, tags: "\"not\",\"touches\""),
                SampleCopies.Text(freeSpares: 2, tags: "\"sameAsAhead\"", isTaughtInsight: true));
        }

        [Fact]
        public void The_days_of_both_phones_count_each_with_its_better_mark()
        {
            // The one phone's days are the 17th to the 20th, the other's the 19th to the 22nd.
            ProgressCopy joined = AssertJoined(
                SampleCopies.Text(days: SampleCopies.Days("2026-12-17", "502435")),
                SampleCopies.Text(days: SampleCopies.Days("2026-12-17", "5014")),
                SampleCopies.Text(days: SampleCopies.Days("2026-12-19", "2135")));

            DailyCounts counts = joined.Days.CountsOn(joined.Days.Last.Or(new UtcDay(0)));
            Assert.Equal((5, 5), (counts.Solved, counts.Running));
        }

        [Fact]
        public void Days_with_a_gap_between_the_two_phones_leave_the_gap_unplayed()
        {
            AssertJoined(
                SampleCopies.Text(days: SampleCopies.Days("2026-12-17", "5000001")),
                SampleCopies.Text(days: SampleCopies.Days("2026-12-23", "1")),
                SampleCopies.Text(days: SampleCopies.Days("2026-12-17", "5")));
        }

        [Fact]
        public void The_skins_of_both_phones_are_the_player_s_in_the_shop_s_order()
        {
            AssertJoined(
                SampleCopies.Text(skins: "\"asphalt\",\"brick\",\"cobble\",\"timber\""),
                SampleCopies.Text(skins: "\"brick\",\"cobble\""),
                SampleCopies.Text(skins: "\"asphalt\",\"brick\",\"timber\""));
        }

        [Fact]
        public void Of_each_phone_the_share_it_wrote_last_counts()
        {
            AssertJoined(
                SampleCopies.Text(phones: SampleCopies.Share('1', turn: 3, gold: -150) + "," + SampleCopies.Share('2', turn: 9, gold: 600, spentCents: 199) + "," + SampleCopies.Share('3', turn: 1, gold: 7)),
                SampleCopies.Text(phones: SampleCopies.Share('1', turn: 2, gold: 50) + "," + SampleCopies.Share('2', turn: 9, gold: 600, spentCents: 199)),
                SampleCopies.Text(phones: SampleCopies.Share('1', turn: 3, gold: -150) + "," + SampleCopies.Share('2', turn: 8, gold: 1200, isFreeOfAds: true) + "," + SampleCopies.Share('3', turn: 1, gold: 7)));
        }

        [Fact]
        public void A_copy_of_nothing_adds_nothing()
        {
            ProgressCopy nothing = SampleCopies.Read(SampleCopies.Text());
            Pcg32 random = Pcg32.Seeded(5, 0);

            Assert.All(Enumerable.Range(0, 50).Select(_ => SampleCopies.Drawn(random)), copy => Assert.Equal(TextOf(copy), TextOf(nothing.JoinedWith(copy))));
        }

        /// <summary>Asserts that the two copies are joined to the one expected, whichever comes first.</summary>
        private static ProgressCopy AssertJoined(string expected, string one, string other)
        {
            ProgressCopy joined = SampleCopies.Read(one).JoinedWith(SampleCopies.Read(other));

            Assert.Equal(expected, TextOf(joined));
            Assert.Equal(expected, TextOf(SampleCopies.Read(other).JoinedWith(SampleCopies.Read(one))));
            return joined;
        }

        private static string TextOf(ProgressCopy copy) => ProgressCopyJson.Write(copy);
    }
}
