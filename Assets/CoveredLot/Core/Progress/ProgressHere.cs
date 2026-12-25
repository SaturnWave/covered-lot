using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleClient;
using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// The player's progress where it lies on the phone (docs/play-games.md): the levels, the gold and the phones' shares in the
    /// save, the days of the Daily Lot, the skins in the shop, how the levels were won with Insight, and the tags. It puts them
    /// together for a copy, and puts a copy back into each.
    /// </summary>
    public sealed class ProgressHere
    {
        private readonly CampaignSaves _saves;
        private readonly DailyDesk _daily;
        private readonly ShopDesk _shop;
        private readonly InsightDesk _insight;
        private readonly TagDesk _tags;

        /// <param name="saves">The saves the navigator plays from: the same object, as it knows what the navigator does not.</param>
        /// <param name="daily">The player's Daily Lot.</param>
        /// <param name="shop">The shop.</param>
        /// <param name="insight">The player's Insight.</param>
        /// <param name="tags">The kinds of tags they know.</param>
        public ProgressHere(CampaignSaves saves, DailyDesk daily, ShopDesk shop, InsightDesk insight, TagDesk tags)
        {
            _saves = saves;
            _daily = daily;
            _shop = shop;
            _insight = insight;
            _tags = tags;
        }

        /// <summary>What the phone has of the player, whose save this is; None while the game has no campaign that reads.</summary>
        internal Option<PhoneProgress> Of(TestSave save)
        {
            if (!_saves.Shipped.TryGet(out PackIndex? shipped))
            {
                return Option.None<PhoneProgress>();
            }

            ProgressCopy known = ProgressCopy.Of(
                _saves.LevelsOf(save, shipped, level => !_insight.HelpedOn(level)),
                new FirstSteps(save.FirstGame, save.FreeSpares, _tags.Known, _insight.Charges.HasValue),
                _daily.Days,
                _shop.SkinsOfEveryPhone,
                _saves.Phones);

            // Remove Ads itself comes to each phone from the store, so a phone does not tell the others of it.
            AdEntitlement ads = _shop.Spending.AdsHere == AdEntitlement.AdsRemovedBySpend ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard;
            return Option.Some(new PhoneProgress(known, save.Gold, _shop.PaidForGold, ads, shipped));
        }

        /// <summary>Keeps these shares of the player's phones in the save.</summary>
        internal void Keep(TestSave save, PhoneShares phones) => _saves.Write(save, phones);

        /// <summary>
        /// Puts what the copy tells of in the place of what the phone has, and returns the save to play on from. The save goes
        /// first, with the gold: whoever stops the game before the rest is kept has the days, the skins and what else is missing
        /// come again with the next copy, and none of their gold taken.
        /// </summary>
        /// <param name="save">The save as the navigator has it.</param>
        /// <param name="copy">What the phone's own copy and the others' have come to.</param>
        /// <param name="phone">This phone's name.</param>
        internal TestSave TakeIn(TestSave save, ProgressCopy copy, PhoneId phone)
        {
            PackIndex shipped = _saves.Shipped.TryGet(out PackIndex? index)
                ? index
                : throw new InvalidOperationException("Without a campaign there is no progress to put a copy in place of.");

            TestSave taken = _saves.TakeIn(save, copy, shipped);
            _daily.TakeIn(copy.Days);
            _shop.TakeIn(copy.Skins, copy.Phones.Without(phone).Paid);
            _insight.TakeIn(copy.Levels, copy.FirstSteps.IsTaughtInsight);
            _tags.TakeIn(copy.FirstSteps.Tags);
            return taken;
        }
    }
}
