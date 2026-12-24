using System;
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
    /// <item><description>With money purchases off the store is asked nothing at all.</description></item>
    /// <item><description>The Daily Lot's grounds stand in the shop beside the skins, but are never sold: days solved bring them.</description></item>
    /// </list>
    /// </summary>
    public sealed class ShopDesk
    {
        private static readonly ReadOnlyArray<LotSkin> ShopOrder = ReadOnlyArray.Of(
            LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick);

        private readonly IShopBooks _books;
        private readonly IAppStore _store;
        private readonly MoneyPurchases _purchases;
        private readonly Func<UtcInstant> _now;

        private ShopBook _book;
        private Option<StorePrices> _prices;
        private bool _isAskingForPrices;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="store">The phone's app store.</param>
        /// <param name="purchases">Whether the player can buy for money.</param>
        /// <param name="now">The phone's clock.</param>
        public ShopDesk(IShopBooks books, IAppStore store, MoneyPurchases purchases, Func<UtcInstant> now)
        {
            _books = books;
            _store = store;
            _purchases = purchases;
            _now = now;
            _book = books.Read().TryGet(out ShopBook? kept) ? kept : ShopBook.Empty;
        }

        /// <summary>What to do when an answer of the store changed what the shop shows. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>What to do with the gold a purchase brings. Nothing by default.</summary>
        public Action<Gold> GoldBought { get; set; } = _ => { };

        /// <summary>The skin the player's lots have.</summary>
        public LotSkin SkinInUse => _book.InUse;

        /// <summary>What the Daily Lot has just given the player and they have not been shown yet; None while there is nothing.</summary>
        public Option<DailyReward> Prize => _book.Prize.TryGet(out LotSkin ground) ? DailyReward.Of(ground) : Option.None<DailyReward>();

        /// <summary>What the player has spent, which may have removed the ads between levels, or hold them back for some days.</summary>
        public Spending Spending => _book.Spending;

        /// <summary>Whether the player is in the store's own window, or the desk waits for it to say what they have bought.</summary>
        public bool IsAtTheStore { get; private set; }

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
            if (_purchases == MoneyPurchases.Off || _prices.HasValue || _isAskingForPrices)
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

        /// <summary>The player has been shown the prize.</summary>
        public void PrizeShown()
        {
            if (_book.Prize.HasValue)
            {
                Keep(_book.WithPrize(Option.None<LotSkin>()));
            }
        }

        /// <summary>Lets the player buy the product in the store's window, and keeps what it brings.</summary>
        /// <param name="product">One that is on sale.</param>
        /// <param name="ended">Told once the player is back, with the product or without it.</param>
        public void Buy(StoreProduct product, Action ended)
        {
            IsAtTheStore = true;
            _store.Buy(product, end =>
            {
                IsAtTheStore = false;
                if (end == PurchaseEnd.Bought)
                {
                    Keep(BookWith(product).WithSpending(_book.Spending.WithBought(product, _now())));
                    TakeTheGoldOf(product);
                }

                ended();
            });
        }

        /// <summary>
        /// Asks the store what the player has bought before, and keeps what was not on this phone. The starter pack brings its
        /// skin back, and no gold: that was granted once.
        /// </summary>
        /// <param name="answered">Told how many products came back; None when the store did not answer.</param>
        public void Restore(Action<Option<int>> answered)
        {
            IsAtTheStore = true;
            _store.AskForPurchases(purchases =>
            {
                IsAtTheStore = false;
                if (!purchases.TryGet(out ReadOnlyArray<StoreProduct> bought))
                {
                    answered(Option.None<int>());
                    return;
                }

                StoreProduct[] missing = bought.Where(product => !IsKept(product)).ToArray();
                foreach (StoreProduct product in missing)
                {
                    Keep(BookWith(product).WithSpending(_book.Spending.WithRestored(product)));
                }

                answered(Option.Some(missing.Length));
            });
        }

        private MoneyGoods MoneyGoodsNow() =>
            _purchases == MoneyPurchases.Off ? new MoneyGoods.Off()
            : _prices.TryGet(out StorePrices? prices) ? new MoneyGoods.OnSale(prices)
            : _isAskingForPrices ? new MoneyGoods.Asked()
            : new MoneyGoods.NoAnswer();

        private StarterPackOffer OfferTo(bool isOpen) =>
            !isOpen || _purchases == MoneyPurchases.Off || _book.StarterPack == StarterPackMark.Bought ? StarterPackOffer.None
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

        /// <summary>Whether the product that lasts is on this phone already.</summary>
        private bool IsKept(StoreProduct product) => product switch
        {
            StoreProduct.StarterPack => _book.StarterPack == StarterPackMark.Bought,
            StoreProduct.RemoveAds => _book.Spending.Ads == AdEntitlement.AdsRemoved,
            _ => throw new ArgumentOutOfRangeException(nameof(product), product, "The store knows only of the products that last."),
        };

        /// <summary>The book with what the product brings besides gold and the ads' end: the starter pack, whose skin is the player's with it.</summary>
        private ShopBook BookWith(StoreProduct product) => product == StoreProduct.StarterPack ? _book.WithStarterPack(StarterPackMark.Bought) : _book;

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
