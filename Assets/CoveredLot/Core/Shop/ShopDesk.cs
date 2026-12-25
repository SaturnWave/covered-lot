using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Daily;
using PuzzleClient;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The shop on the phone (Q107 to Q110): it asks the store for its prices, lets the player buy there, and keeps the skins,
    /// the starter pack, and what they have spent with what it did to the ads (<see cref="ShopBook"/>). The player's gold is the
    /// navigator's, which takes a skin's price from it and adds what a purchase brings.
    /// <list type="bullet">
    /// <item><description>The store is asked for its prices when the shop is opened, and again only while it has not answered.</description></item>
    /// <item><description>One thing at a time is asked of the store's own window (<see cref="IsAtTheStore"/>).</description></item>
    /// <item><description>What the store has of the player's, the phone goes by whenever they come to the game (<see cref="LookAtTheStore"/>).</description></item>
    /// <item><description>The Daily Lot's grounds stand in the shop beside the skins, but are never sold: days solved bring them.</description></item>
    /// </list>
    /// </summary>
    public sealed class ShopDesk
    {
        /// <summary>
        /// How long, in seconds, a product of the player's must be missing from the store's answers before it is taken back as
        /// refunded: three days. An answer can lack one that nobody refunded, while the phone's store has lost what it knew or
        /// is in another account.
        /// </summary>
        private const long RefundedOnceMissingFor = 3 * 24 * 60 * 60;

        private static readonly ReadOnlyArray<LotSkin> ShopOrder = ReadOnlyArray.Of(
            LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick);

        private readonly IShopBooks _books;
        private readonly IAppStore _store;
        private readonly Func<UtcInstant> _now;

        private ShopBook _book;
        private Option<StorePrices> _prices;
        private bool _isAskingForPrices;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="store">The phone's app store.</param>
        /// <param name="now">The phone's clock.</param>
        public ShopDesk(IShopBooks books, IAppStore store, Func<UtcInstant> now)
        {
            _books = books;
            _store = store;
            _now = now;
            _book = books.Read().TryGet(out ShopBook? kept) ? kept : ShopBook.Empty;
        }

        /// <summary>What to do when an answer of the store changed what the shop shows. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>What to do with the gold a purchase brings. Nothing by default.</summary>
        public Action<Gold> GoldBought { get; set; } = _ => { };

        /// <summary>What to do once the player has what they paid for, once for each purchase and never for one that comes back. Nothing by default.</summary>
        public Action<StoreProduct> Paid { get; set; } = _ => { };

        /// <summary>The skin the player's lots have.</summary>
        public LotSkin SkinInUse => _book.InUse;

        /// <summary>What the Daily Lot has just given the player and they have not been shown yet; None while there is nothing.</summary>
        public Option<DailyReward> Prize => _book.Prize.TryGet(out LotSkin ground) ? DailyReward.Of(ground) : Option.None<DailyReward>();

        /// <summary>What the player has spent, which may have removed the ads between levels, or hold them back for some days.</summary>
        public Spending Spending => _book.Spending;

        /// <summary>Whether the player is in the store's own window, or the desk waits for it to say what they have bought.</summary>
        public bool IsAtTheStore { get; private set; }

        /// <summary>What the player has bought for good and still has: the starter pack, Remove Ads, both or neither.</summary>
        public ReadOnlyArray<StoreProduct> BoughtForGood => ReadOnlyArray.CopyOf(StoreProducts.Lasting.Where(IsTheirs).ToList());

        /// <summary>The skins the player got for gold and the grounds the Daily Lot gave them, which are theirs on every phone (docs/play-games.md).</summary>
        internal IEnumerable<LotSkin> SkinsOfEveryPhone => _book.Bought.Concat(_book.Earned);

        /// <summary>
        /// The base prices of the gold bought on this phone: all the player has paid but what lasts, which the store brings to
        /// each of their phones by itself.
        /// </summary>
        internal Money PaidForGold => new(
            _book.Spending.Sum.Currency, Math.Max(0, _book.Spending.Sum.MinorUnits - BoughtForGood.Sum(product => BasePrice.Of(product).MinorUnits)));

        /// <summary>Whether the starter pack waits in the shop and the player has not seen it there.</summary>
        /// <param name="isOpen">Whether the player has won the level that opens it.</param>
        public bool HasNewStarterPack(bool isOpen) => OfferTo(isOpen) == StarterPackOffer.New;

        /// <summary>The shop as the player finds it.</summary>
        /// <param name="gold">The player's gold.</param>
        /// <param name="isStarterPackOpen">Whether the player has won the level that opens the starter pack.</param>
        /// <param name="daysSolved">How many days the player has solved; None while the Daily Lot is not open to them.</param>
        public ShopPage PageOf(Gold gold, bool isStarterPackOpen, Option<int> daysSolved) => new(
            gold, MoneyGoodsNow(), OfferTo(isStarterPackOpen), _book.AdsRemoved,
            ReadOnlyArray.CopyOf(ShopOrder.Where(IsInTheShop).Select(InTheShop).ToList()),
            daysSolved.TryGet(out int days) ? Option.Some(GroundsOf(days)) : Option.None<ShopGrounds>());

        /// <summary>The player opens the shop, or asks again: the store is asked for its prices unless it has given them.</summary>
        public void AskForPrices()
        {
            if (_prices.HasValue || _isAskingForPrices)
            {
                return;
            }

            _isAskingForPrices = true;
            _store.AskForPrices(prices =>
            {
                _isAskingForPrices = false;
                _prices = prices;
                Changed();
            });
        }

        /// <summary>
        /// What a price in gold is in money, as the store writes it: "$0.50" for 150 gold (K24). None until the store has said
        /// what gold costs.
        /// </summary>
        public Option<string> WorthOf(Gold price) =>
            MoneyGoodsNow() is MoneyGoods.OnSale sale ? Option.Some(sale.Prices.WorthOf(price)) : Option.None<string>();

        /// <summary>The same as an amount: GoldNotSold until the store has said what gold costs.</summary>
        public RealMoneyLabel InMoney(Gold price) => MoneyGoodsNow() is MoneyGoods.OnSale sale ? sale.Prices.InMoney(price) : new RealMoneyLabel.GoldNotSold();

        /// <summary>The player has seen this page: a starter pack that lay there is not new any more.</summary>
        public void Seen(ShopPage page)
        {
            if (page.StarterPack == StarterPackOffer.New && page.MoneyGoods is MoneyGoods.OnSale)
            {
                Keep(_book.WithStarterPack(StarterPackMark.Seen));
            }
        }

        /// <summary>
        /// The skin becomes the player's, and their lots have it at once. The caller has seen that the gold reaches, and takes
        /// the price after this: a phone that stops between the two leaves the player the gold, never without the skin.
        /// </summary>
        public void KeepSkin(LotSkin skin)
        {
            if (ShopGold.IsForGold(skin) && !_book.Has(skin))
            {
                Keep(_book.WithSkin(skin).WithInUse(skin));
            }
        }

        /// <summary>The player's lots have the skin from now on, if it is theirs. A prize they put in use needs no showing any more.</summary>
        public void Use(LotSkin skin)
        {
            if (_book.Has(skin) && _book.InUse != skin)
            {
                Option<LotSkin> prize = _book.Prize == Option.Some(skin) ? Option.None<LotSkin>() : _book.Prize;
                Keep(_book.WithInUse(skin).WithPrize(prize));
            }
        }

        /// <summary>
        /// The player has just solved a day, and has solved this many in all. The ground that this very total gives is theirs
        /// for good, and is shown to them the next time they come by the Daily Lot's page.
        /// </summary>
        public void DaySolved(int daysSolved)
        {
            ShopBook book = WithGroundsOf(daysSolved);
            if (DailyReward.At(daysSolved).TryGet(out DailyReward? reward) && !_book.Has(reward.Ground))
            {
                book = book.WithPrize(Option.Some(reward.Ground));
            }

            KeepIfNew(book);
        }

        /// <summary>
        /// The grounds of every total up to this one are the player's, and nothing is said of it: they may have solved those
        /// days before there were any grounds.
        /// </summary>
        public void KeepGrounds(int daysSolved) => KeepIfNew(WithGroundsOf(daysSolved));

        /// <summary>
        /// What the player's phones have come to together: the skins of all of them are theirs here too, and nothing is said of
        /// it, and what they paid for gold on the others counts toward the ads' end.
        /// </summary>
        internal void TakeIn(IEnumerable<LotSkin> skins, PaidElsewhere elsewhere)
        {
            Spending spending = _book.Spending.WithElsewhere(elsewhere);
            ShopBook book = ReferenceEquals(spending, _book.Spending) ? _book : _book.WithSpending(spending);
            foreach (LotSkin skin in skins)
            {
                if (!book.Has(skin))
                {
                    book = ShopGold.IsForGold(skin) ? book.WithSkin(skin) : book.WithGround(skin);
                }
            }

            KeepIfNew(book);
        }

        /// <summary>The player has been shown the prize.</summary>
        public void PrizeShown()
        {
            if (_book.Prize.HasValue)
            {
                Keep(_book.WithPrize(Option.None<LotSkin>()));
            }
        }

        /// <summary>Lets the player buy the product in the store's window, and hands them what it brings.</summary>
        /// <param name="product">One that is on sale.</param>
        /// <param name="ended">Told once the player is back, with the product or without it.</param>
        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            IsAtTheStore = true;
            _store.Buy(product, end =>
            {
                IsAtTheStore = false;
                if (end is PurchaseEnd.Bought bought)
                {
                    HandOutOnce(bought.Purchase);
                }

                ended(end);
            });
        }

        /// <summary>
        /// Asks the store what the player has bought before, and keeps what was not on this phone. The starter pack brings its
        /// skin back, and no gold: that was granted once.
        /// </summary>
        /// <param name="answered">Told how many purchases came to this phone; None when the store did not answer.</param>
        public void Restore(Action<Option<int>> answered)
        {
            IsAtTheStore = true;
            _store.AskForPurchases(purchases =>
            {
                IsAtTheStore = false;
                answered(purchases.TryGet(out ReadOnlyArray<StorePurchase> all) ? Option.Some(GoBy(all)) : Option.None<int>());
            });
        }

        /// <summary>
        /// Goes by what the store has of the player's while nobody waits for it: when the game starts, when the player comes
        /// back to it, and from then on whenever the store has news. So a payment that came through late, or that the phone
        /// stopped at, still brings what it paid for, and what was refunded goes. The store is asked for its prices too, which
        /// stand beside every price in gold, also where the player has not been to the shop. A store that does not answer
        /// changes nothing.
        /// </summary>
        public void LookAtTheStore()
        {
            AskForPrices();
            _store.HasNews = LookAtTheStore;
            _store.AskForPurchases(purchases =>
            {
                ShopBook before = _book;
                if (purchases.TryGet(out ReadOnlyArray<StorePurchase> all))
                {
                    GoBy(all);
                }

                if (!ReferenceEquals(before, _book))
                {
                    Changed();
                }
            });
        }

        private MoneyGoods MoneyGoodsNow() =>
            _prices.TryGet(out StorePrices? prices) ? new MoneyGoods.OnSale(prices)
            : _isAskingForPrices ? new MoneyGoods.Asked()
            : new MoneyGoods.NoAnswer();

        private StarterPackOffer OfferTo(bool isOpen) =>
            !isOpen || _book.StarterPack == StarterPackMark.Bought ? StarterPackOffer.None
            : _book.StarterPack == StarterPackMark.Seen ? StarterPackOffer.Open
            : StarterPackOffer.New;

        private bool IsInTheShop(LotSkin skin) => _book.Has(skin) || ShopGold.IsForGold(skin);

        private ShopGrounds GroundsOf(int daysSolved) =>
            new(daysSolved, ReadOnlyArray.CopyOf(DailyReward.All.Select(reward => InTheShop(reward.Ground)).ToList()));

        private ShopSkin InTheShop(LotSkin skin) => new(skin, HoldOf(skin));

        /// <summary>The book with every ground that so many days solved give.</summary>
        private ShopBook WithGroundsOf(int daysSolved)
        {
            ShopBook book = _book;
            foreach (DailyReward reward in DailyReward.All)
            {
                if (reward.DaysSolved <= daysSolved && !book.Has(reward.Ground))
                {
                    book = book.WithGround(reward.Ground);
                }
            }

            return book;
        }

        private SkinHold HoldOf(LotSkin skin) =>
            _book.InUse == skin ? SkinHold.InUse
            : _book.Has(skin) ? SkinHold.Theirs
            : DailyReward.Of(skin).HasValue ? SkinHold.ForDays
            : SkinHold.ForGold;

        /// <summary>
        /// Goes by all that the store has of the player's: what this phone lacks comes to it, and what lasts and has been missing
        /// at the store for long enough goes. How many of the purchases the phone lacked.
        /// </summary>
        private int GoBy(ReadOnlyArray<StorePurchase> all)
        {
            int lacked = 0;
            foreach (StorePurchase purchase in all)
            {
                if (TakeIn(purchase))
                {
                    lacked++;
                }
            }

            foreach (StoreProduct product in StoreProducts.Lasting)
            {
                if (IsTheirs(product))
                {
                    NoteWhetherMissing(product, !all.Any(purchase => purchase.Product == product && purchase.State != PurchaseState.ToBePaid));
                }
            }

            return lacked;
        }

        /// <summary>Lets the purchase come to this phone as far as it has come at the store, and tells whether the phone lacked it.</summary>
        private bool TakeIn(StorePurchase purchase) => purchase.State switch
        {
            PurchaseState.ToBePaid => false,
            PurchaseState.Paid => HandOutOnce(purchase),
            PurchaseState.Settled => BringBack(purchase.Product),
            _ => throw new ArgumentOutOfRangeException(nameof(purchase), purchase.State, "A purchase is to be paid, paid or settled."),
        };

        /// <summary>
        /// Hands the player what they have paid for, unless this phone did so before, and says so to the store either way: it
        /// has not heard of it yet. The gold goes first: a phone that stops between the two hands it out once more, and never
        /// takes a payment for nothing. Whoever else hears of a purchase (<see cref="Paid"/>) does so last, so that nothing keeps
        /// it from the store, which gives the money back when it hears nothing. Tells whether the player had it not before.
        /// </summary>
        private bool HandOutOnce(StorePurchase purchase)
        {
            bool isNew = !_book.Notes.HasHandedOut(purchase.Id);
            if (isNew)
            {
                TakeTheGoldOf(purchase.Product);
                Keep(BookWith(purchase.Product).WithSpending(SpendingWithBought(purchase.Product)).WithNotes(_book.Notes.WithHandedOut(purchase)));
            }

            _store.Settle(purchase);
            if (isNew)
            {
                Paid(purchase.Product);
            }

            return isNew;
        }

        /// <summary>What the player has spent once they have paid for the product. One that lasts can be paid for again only after a refund, which this phone may not have seen.</summary>
        private Spending SpendingWithBought(StoreProduct product) =>
            (IsTheirs(product) ? _book.Spending.WithRefunded(product) : _book.Spending).WithBought(product, _now());

        /// <summary>A product that lasts, bought before, is on this phone too from now on. Whether it was not yet.</summary>
        private bool BringBack(StoreProduct product)
        {
            if (!StoreProducts.Lasting.Contains(product) || IsTheirs(product))
            {
                return false;
            }

            Keep(BookWith(product).WithSpending(_book.Spending.WithRestored(product)));
            return true;
        }

        /// <summary>
        /// The store's answer has the player's product that lasts, or lacks it: once it has been missing for long enough, it is
        /// theirs no more. A clock that was set back since counts from the start.
        /// </summary>
        private void NoteWhetherMissing(StoreProduct product, bool isMissing)
        {
            UtcInstant now = _now();
            bool isNoted = _book.Notes.MissingSince(product).TryGet(out UtcInstant since);
            if (!isMissing)
            {
                KeepIfNew(isNoted ? _book.WithNotes(_book.Notes.WithoutMissing(product)) : _book);
            }
            else if (!isNoted || now.UnixSeconds < since.UnixSeconds)
            {
                Keep(_book.WithNotes(_book.Notes.WithMissing(product, now)));
            }
            else if (now.UnixSeconds - since.UnixSeconds >= RefundedOnceMissingFor)
            {
                Keep(BookWithout(product));
            }
        }

        /// <summary>Whether the product is one that lasts and is the player's.</summary>
        private bool IsTheirs(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => _book.StarterPack == StarterPackMark.Bought,
            StoreProduct.RemoveAds => _book.Spending.Ads == AdEntitlement.AdsRemoved,
            _ => false,
        };

        /// <summary>The book with what the product brings besides gold and the ads' end: the starter pack, whose skin is the player's with it.</summary>
        private ShopBook BookWith(StoreProduct product) => product == StoreProduct.StarterPack ? _book.WithStarterPack(StarterPackMark.Bought) : _book;

        /// <summary>
        /// The book once the product that lasts was refunded. The gold the starter pack brought stays: the phone cannot tell a
        /// refund from a store in another account, which would bring the pack back without it.
        /// </summary>
        private ShopBook BookWithout(StoreProduct product)
        {
            ShopBook book = _book.WithSpending(_book.Spending.WithRefunded(product)).WithNotes(_book.Notes.WithoutMissing(product));
            return product == StoreProduct.StarterPack ? book.WithoutStarterPack() : book;
        }

        /// <summary>Hands on the gold the product brings, if it brings any.</summary>
        private void TakeTheGoldOf(StoreProduct product)
        {
            Gold gold = ShopGold.In(product);
            if (gold.Value > 0)
            {
                GoldBought(gold);
            }
        }

        private void KeepIfNew(ShopBook book)
        {
            if (!ReferenceEquals(book, _book))
            {
                Keep(book);
            }
        }

        private void Keep(ShopBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
