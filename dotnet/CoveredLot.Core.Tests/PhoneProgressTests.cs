using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleMeta;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What a phone tells the others of its player's gold (PhoneProgress, docs/play-games.md). Nobody counts its share while the
    /// player plays: it comes out of the gold they see. A copy the phone sends comes to that gold, a phone that is new to a copy
    /// takes nothing from the player whichever phone showed more, and taking the same copy in twice is the same as once.
    /// </summary>
    public sealed class PhoneProgressTests
    {
        private const int Draws = 400;

        /// <summary>A campaign of a plain level, a covered one, a slot without a level, and plain levels.</summary>
        private static readonly PackIndex Shipped = new(
            ShippedPacks.IdOf(ShippedPack.Campaign),
            PackVersion.First,
            ReadOnlyArray.Of(SlotKind.Plain, SlotKind.Covered, SlotKind.Empty, SlotKind.Plain, SlotKind.Plain, SlotKind.Covered, SlotKind.Plain, SlotKind.Plain));

        private static readonly PhoneId Here = CampaignPhone.IdOf('5');

        [Fact]
        public void The_copy_a_phone_sends_comes_to_the_gold_its_player_sees()
        {
            Pcg32 random = Pcg32.Seeded(5, 0);
            for (int number = 0; number < Draws; number++)
            {
                (PhoneProgress phone, Gold gold) = Drawn(random, SampleCopies.Drawn(random));

                // Under a name that is new to the shares it knows, and under one that is among them, or may be.
                Assert.Equal(gold, phone.CopyOf(Here).GoldBy(Shipped));
                Assert.Equal(gold, phone.CopyOf(CampaignPhone.IdOf('1')).GoldBy(Shipped));
            }
        }

        [Fact]
        public void A_share_that_says_the_same_as_the_last_one_keeps_its_turn()
        {
            Pcg32 random = Pcg32.Seeded(6, 0);
            for (int number = 0; number < Draws; number++)
            {
                ProgressCopy known = SampleCopies.Drawn(random);
                Gold gold = DrawnGold(random);
                ProgressCopy sent = With(known, gold, cents: 199).CopyOf(Here);

                ProgressCopy again = With(sent, gold, cents: 199).CopyOf(Here);

                Assert.Equal(TextOf(sent), TextOf(again));
            }
        }

        [Fact]
        public void Gold_bought_or_spent_since_is_the_phone_s_next_turn()
        {
            ProgressCopy sent = With(SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33")), new Gold(60), cents: 0).CopyOf(Here);

            PhoneShare first = ShareIn(sent);
            PhoneShare bought = ShareIn(With(sent, new Gold(660), cents: 199).CopyOf(Here));
            PhoneShare spent = ShareIn(With(sent, new Gold(10), cents: 0).CopyOf(Here));

            // A plain level and a covered one with three stars each have paid 60.
            Assert.Equal((1, 0L, 0L), (first.Turn, first.Gold.Value, first.Spent.MinorUnits));
            Assert.Equal((2, 600L, 199L), (bought.Turn, bought.Gold.Value, bought.Spent.MinorUnits));
            Assert.Equal((2, -50L, 0L), (spent.Turn, spent.Gold.Value, spent.Spent.MinorUnits));
        }

        /// <summary>No player comes near so much, but a share that told of more would make a save that does not read.</summary>
        [Fact]
        public void Gold_past_the_most_a_share_can_tell_of_is_told_as_that()
        {
            ProgressCopy copy = With(SampleCopies.Read(SampleCopies.Text()), new Gold(int.MaxValue), cents: 0).CopyOf(Here);

            Assert.Equal(2_000_000_000, ShareIn(copy).Gold.Value);
            Assert.Equal(TextOf(copy), TextOf(SampleCopies.Read(TextOf(copy))));
        }

        [Fact]
        public void A_phone_new_to_a_copy_leaves_the_player_no_less_gold_than_either_phone_showed()
        {
            Pcg32 random = Pcg32.Seeded(7, 0);
            for (int number = 0; number < Draws; number++)
            {
                (PhoneProgress phone, Gold gold) = Drawn(random, SampleCopies.Drawn(random, phones: string.Empty));
                ProgressCopy copy = SampleCopies.Drawn(random);

                int joined = phone.JoinedAnew(copy, Here).GoldBy(Shipped).Value;

                Assert.True(joined >= gold.Value && joined >= copy.GoldBy(Shipped).Value, "draw " + SampleCopies.Number(number));
            }
        }

        [Fact]
        public void Taking_the_same_copy_in_once_more_changes_nothing()
        {
            Pcg32 random = Pcg32.Seeded(8, 0);
            for (int number = 0; number < Draws; number++)
            {
                (PhoneProgress phone, _) = Drawn(random, SampleCopies.Drawn(random, phones: string.Empty));
                ProgressCopy copy = SampleCopies.Drawn(random);
                ProgressCopy joined = phone.JoinedAnew(copy, Here);
                PhoneShare own = ShareIn(joined);

                var after = new PhoneProgress(joined, joined.GoldBy(Shipped), own.Spent, own.Ads, Shipped);

                Assert.Equal(TextOf(joined), TextOf(after.CopyOf(Here)));
                Assert.Equal(TextOf(joined), TextOf(after.JoinedAnew(copy, Here)));
            }
        }

        [Fact]
        public void What_was_spent_on_a_phone_before_its_link_is_not_taken_from_the_gold_of_the_other()
        {
            // Both phones have won the same two levels, which paid 60. Here 50 of them are spent, on the other phone none.
            PhoneProgress phone = With(SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33")), new Gold(10), cents: 0);
            ProgressCopy copy = SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33", phones: SampleCopies.Share('1', turn: 1, gold: 0)));

            ProgressCopy joined = phone.JoinedAnew(copy, Here);

            Assert.Equal((60, 0L), (joined.GoldBy(Shipped).Value, ShareIn(joined).Gold.Value));
        }

        [Fact]
        public void Gold_bought_on_a_phone_before_its_link_is_the_player_s_on_the_other_too()
        {
            PhoneProgress phone = With(SampleCopies.Read(SampleCopies.Text(next: 1, stars: "3")), new Gold(625), cents: 199);
            ProgressCopy copy = SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33", phones: SampleCopies.Share('1', turn: 4, gold: 1700, spentCents: 499)));

            ProgressCopy joined = phone.JoinedAnew(copy, Here);

            Assert.Equal((60 + 1700 + 600, 600L), (joined.GoldBy(Shipped).Value, ShareIn(joined).Gold.Value));
        }

        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(0, 1, true)]
        [InlineData(2, 0, false)]
        [InlineData(2, 1, false)]
        [InlineData(2, 2, false)]
        [InlineData(2, 3, true)]
        public void A_phone_that_knows_less_of_itself_than_the_copy_does_has_lost_what_it_last_sent(int turnHere, int turnInTheCopy, bool isBehind)
        {
            PhoneProgress phone = With(SampleCopies.Read(SampleCopies.Text(phones: ShareOf(turnHere))), new Gold(0), cents: 0);

            Assert.Equal(isBehind, phone.IsBehind(SampleCopies.Read(SampleCopies.Text(phones: ShareOf(turnInTheCopy))), Here));
        }

        /// <summary>The phone's save is from before it spent 40 gold, which it had told the copy of.</summary>
        [Fact]
        public void A_phone_that_has_lost_what_it_last_sent_takes_no_gold_from_the_player_under_its_new_name()
        {
            ProgressCopy lastKept = SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33", phones: SampleCopies.Share('5', turn: 1, gold: 0)));
            ProgressCopy copy = SampleCopies.Read(SampleCopies.Text(next: 2, stars: "33", phones: SampleCopies.Share('5', turn: 2, gold: -40)));
            PhoneId newName = CampaignPhone.IdOf('6');

            ProgressCopy joined = With(lastKept, new Gold(60), cents: 0).WithoutShareOf(Here).JoinedAnew(copy, newName);

            Assert.Equal(60, joined.GoldBy(Shipped).Value);
            Assert.Equal(new[] { (Here, -40L), (newName, 40L) }, joined.Phones.All.Select(share => (share.Phone, share.Gold.Value)));
        }

        /// <summary>The phone's share of this many turns, its own; none for no turn.</summary>
        private static string ShareOf(int turn) => turn == 0 ? string.Empty : SampleCopies.Share('5', turn, gold: 0);

        private static PhoneShare ShareIn(ProgressCopy copy) =>
            copy.Phones.Of(Here).TryGet(out PhoneShare? share) ? share : throw new XunitException("The copy has no share of the phone.");

        private static (PhoneProgress Phone, Gold Gold) Drawn(Pcg32 random, ProgressCopy known)
        {
            Gold gold = DrawnGold(random);
            AdEntitlement ads = random.NextIndex(2) == 1 ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard;
            return (new PhoneProgress(known, gold, Cents(random.NextIndex(3)), ads, Shipped), gold);
        }

        private static Gold DrawnGold(Pcg32 random) => new(random.NextIndex(400));

        private static PhoneProgress With(ProgressCopy known, Gold gold, long cents) => new(known, gold, Cents(cents), AdEntitlement.Standard, Shipped);

        private static Money Cents(long cents) => new(BasePrice.Nothing.Currency, cents);

        private static string TextOf(ProgressCopy copy) => ProgressCopyJson.Write(copy);
    }
}
