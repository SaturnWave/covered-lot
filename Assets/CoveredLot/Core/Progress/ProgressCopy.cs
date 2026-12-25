using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleMeta;
using SharedClient;
using WonStars = PuzzleCore.Packs.LevelStars;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// The copy of a player's progress that the server keeps for one who has linked Google Play Games (Q114), and what each of
    /// their phones sends for it: docs/play-games.md. Two copies are joined by keeping what either has. It comes to the same
    /// whichever comes first, however often, so that nothing depends on the order in which the phones find a connection.
    /// <para>What each phone has for itself is not in it: lives, the charges of Insight, the settings, and the ground in use.
    /// What was bought to last comes back from the store.</para>
    /// Immutable; <see cref="ProgressCopyJson"/> writes it.
    /// </summary>
    public sealed class ProgressCopy
    {
        internal ProgressCopy(LevelsReached levels, FirstSteps firstSteps, DailyDays days, ReadOnlyArray<LotSkin> skins, PhoneShares phones)
        {
            if (!skins.All(IsKept) || !skins.SequenceEqual(InOrder(skins)))
            {
                throw new ArgumentException("A copy has the skins gold buys and the Daily Lot gives, each once and in the shop's order.", nameof(skins));
            }

            Levels = levels;
            FirstSteps = firstSteps;
            Days = days;
            Skins = skins;
            Phones = phones;
        }

        /// <summary>A phone's copy: the grounds of every total that its days reach are the player's, whether they have been given them yet or not.</summary>
        internal static ProgressCopy Of(LevelsReached levels, FirstSteps firstSteps, DailyDays days, IEnumerable<LotSkin> skins, PhoneShares phones)
        {
            IEnumerable<LotSkin> grounds = DailyReward.All.Where(reward => reward.DaysSolved <= days.Solved).Select(reward => reward.Ground);

            return new ProgressCopy(levels, firstSteps, days, InOrder(skins.Concat(grounds)), phones);
        }

        public LevelsReached Levels { get; }

        public FirstSteps FirstSteps { get; }

        /// <summary>The days of the Daily Lot, from which the streak and the totals are counted.</summary>
        public DailyDays Days { get; }

        /// <summary>The skins the player got for gold and the grounds the Daily Lot gave them, in the shop's order.</summary>
        public ReadOnlyArray<LotSkin> Skins { get; }

        public PhoneShares Phones { get; }

        /// <summary>
        /// What either copy has: the better of each level and day, all the skins, and the later share of each phone. The grounds
        /// of every total that the days of both together reach are the player's too, as on a phone that solved them all.
        /// </summary>
        public ProgressCopy JoinedWith(ProgressCopy other) => Of(
            Levels.JoinedWith(other.Levels),
            FirstSteps.JoinedWith(other.FirstSteps),
            Days.JoinedWith(other.Days),
            Skins.Concat(other.Skins),
            Phones.JoinedWith(other.Phones));

        /// <summary>This copy with these shares in place of its own.</summary>
        internal ProgressCopy WithPhones(PhoneShares phones) => new(Levels, FirstSteps, Days, Skins, phones);

        /// <summary>Whether the two copies say the same, which their texts tell, since a copy has one text only.</summary>
        public bool SaysTheSameAs(ProgressCopy other) => string.Equals(ProgressCopyJson.Write(this), ProgressCopyJson.Write(other), StringComparison.Ordinal);

        /// <summary>
        /// The player's gold: what the levels, the days and the grounds of the copy have paid, each once however many phones it
        /// was reached on, and what the phones have added to it. Two phones that spend the same gold before they hear of each
        /// other would come to less than none: that is forgiven.
        /// </summary>
        public Gold GoldBy(PackIndex shipped) => new((int)Math.Clamp(PaidBy(shipped).Value + Phones.Gold.Value, 0, int.MaxValue));

        /// <summary>What the progress has paid: the wins of each level, the days solved, of each the least it can have paid, and the rewards that came with the grounds.</summary>
        internal Gold PaidBy(PackIndex shipped)
        {
            int paid = Skins.Sum(skin => DailyReward.Of(skin).TryGet(out DailyReward? reward) ? reward.Gold.Value : 0);
            for (int slot = 0; slot < Levels.WonBefore; slot++)
            {
                if (Levels.StarsOf(new LevelIndex(slot)).TryGet(out WonStars stars))
                {
                    SlotKind kind = slot < shipped.Slots.Count ? shipped.Slots[slot] : SlotKind.Empty;
                    paid += TestGold.PaidInAll(kind, (StarRating)stars).Value;
                }
            }

            if (Days.First.TryGet(out UtcDay first) && Days.Last.TryGet(out UtcDay last))
            {
                for (long day = first.Number; day <= last.Number; day++)
                {
                    paid += DailyGold.AtLeast(Days.Of(new UtcDay(day))).Value;
                }
            }

            return new Gold(paid);
        }

        /// <summary>Whether the copy tells of the skin: one that gold buys, or a ground of the Daily Lot's.</summary>
        internal static bool IsKept(LotSkin skin) => ShopGold.IsForGold(skin) || DailyReward.Of(skin).HasValue;

        /// <summary>The skins, each once, in the shop's order.</summary>
        internal static ReadOnlyArray<LotSkin> InOrder(IEnumerable<LotSkin> skins) =>
            ReadOnlyArray.CopyOf(skins.Distinct().OrderBy(skin => (int)skin));
    }
}
