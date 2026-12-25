using CoveredLot.Core.Daily;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's shop (Q107 to Q110, drawn as Q199 picked). Home's gold plate opens its page (<see cref="ShowShop"/>).
    /// A skin that gold buys is looked at on a page of its own first (<see cref="ChooseSkin"/>), where the player gets it
    /// (<see cref="GetSkin"/>); one of the player's own is put in use at once. A ground of the Daily Lot is looked at whether
    /// it is the player's or not (<see cref="LookAtGround"/>): its page counts the days. What costs money is bought in the
    /// store's own window (<see cref="Buy"/>), while the page waits (<see cref="ShopNotice.AtTheStore"/>). What the store has of
    /// the player's comes to the phone by itself too, whenever they come to the game (<see cref="ComesToTheFront"/>). The desk
    /// knows what the player has (<see cref="ShopDesk"/>), and the gold is the save's.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The shop; None for a navigator made without one.</summary>
        private readonly Option<ShopDesk> _shop;

        /// <summary>The shop once it is open to the player; a tester has none.</summary>
        private Option<ShopDesk> OpenShop => HasMoreThanLevels ? _shop : Option.None<ShopDesk>();

        /// <summary>The skin the player's lots have: every player's own until they put another in use.</summary>
        public LotSkin SkinInUse => OpenShop.TryGet(out ShopDesk? desk) ? desk.SkinInUse : LotSkin.Concrete;

        /// <summary>On the home screen, shows the shop, which asks the store for its prices. Elsewhere, or for a player without a shop, it changes nothing.</summary>
        public void ShowShop()
        {
            if (Screen is AppScreen.Home && OpenShop.TryGet(out ShopDesk? desk))
            {
                desk.AskForPrices();
                ShowShopPage(desk, ShopNotice.None);
            }
        }

        /// <summary>Leaves the shop for the home screen, and a skin or a ground that is looked at for the shop. Elsewhere it changes nothing.</summary>
        public void LeaveShop()
        {
            if (!_shop.TryGet(out ShopDesk? desk))
            {
                return;
            }

            switch (Screen)
            {
                case AppScreen.Shop shop:
                    desk.Seen(shop.Page);
                    Show(HomeScreen(), EndedBy.Quit);
                    break;
                case AppScreen.SkinInShop or AppScreen.GroundInShop:
                    ShowShopPage(desk, ShopNotice.None);
                    break;
            }
        }

        /// <summary>
        /// On the shop's page, looks at a skin that gold buys, on a page of its own, and puts one of the player's in use. The
        /// one in use, one that takes more days solved, a skin that is not in the shop, and any elsewhere change nothing.
        /// </summary>
        public void ChooseSkin(LotSkin skin)
        {
            if (!(Screen is AppScreen.Shop { Notice: ShopNotice.None } shop) || !_shop.TryGet(out ShopDesk? desk))
            {
                return;
            }

            if (shop.Page.HoldOf(skin).TryGet(out SkinHold hold))
            {
                switch (hold)
                {
                    case SkinHold.ForGold:
                        Show(new AppScreen.SkinInShop(shop.Page, skin), EndedBy.Quit);
                        break;
                    case SkinHold.Theirs:
                        desk.Use(skin);
                        ShowShopPage(desk, ShopNotice.None);
                        break;
                }
            }
        }

        /// <summary>On the shop's page, looks at one of the Daily Lot's grounds, the player's or not, on a page of its own. Any other skin, and any elsewhere, changes nothing.</summary>
        public void LookAtGround(LotSkin ground)
        {
            if (Screen is AppScreen.Shop { Notice: ShopNotice.None } shop && DailyReward.Of(ground).TryGet(out DailyReward? reward))
            {
                ShowGround(shop.Page, reward);
            }
        }

        /// <summary>On a ground's page, the player's lots have it from now on, if it is theirs, and the page says so. Elsewhere it changes nothing.</summary>
        public void UseGround()
        {
            if (Screen is AppScreen.GroundInShop { Hold: SkinHold.Theirs } look && _shop.TryGet(out ShopDesk? desk))
            {
                desk.Use(look.Reward.Ground);
                ShowGround(PageNow(desk), look.Reward);
            }
        }

        /// <summary>
        /// On a skin's page, the player gets it for gold: it is theirs, their lots have it at once, and the page says so. While
        /// the gold does not reach, once the skin is theirs, and elsewhere, it changes nothing.
        /// </summary>
        public void GetSkin()
        {
            if (Screen is AppScreen.SkinInShop { IsForSale: true, Page: { CanPayForASkin: true } } look && _shop.TryGet(out ShopDesk? desk))
            {
                // The skin first: a phone that stops between the two leaves the player the gold, never without what they paid for.
                desk.KeepSkin(look.Skin);
                _gold = new Gold(_gold.Value - ShopGold.SkinPrice.Value);
                KeepSave();
                _book.GoldChanged(GoldSource.Skin, ShopGold.SkinPrice, _gold);
                Show(new AppScreen.SkinInShop(PageNow(desk), look.Skin), EndedBy.Quit);
            }
        }

        /// <summary>On the shop's page, lets the player buy a product that is on sale there in the store's own window. Elsewhere it changes nothing.</summary>
        public void Buy(StoreProduct product)
        {
            if (Screen is AppScreen.Shop { Notice: ShopNotice.None } shop && shop.Page.Sells(product) && _shop.TryGet(out ShopDesk? desk))
            {
                Show(new AppScreen.Shop(shop.Page, ShopNotice.AtTheStore), EndedBy.Quit);
                desk.Buy(product, end => ComesFromTheStore(desk, end));
            }
        }

        /// <summary>
        /// On the shop's page while money buys there, asks the store what the player has bought before, and again when it did
        /// not answer. The page says what came of it. Elsewhere it changes nothing.
        /// </summary>
        public void RestorePurchases()
        {
            if (Screen is AppScreen.Shop { Notice: ShopNotice.None or ShopNotice.StoreSilent, Page: { MoneyGoods: MoneyGoods.OnSale } } shop && _shop.TryGet(out ShopDesk? desk))
            {
                Show(new AppScreen.Shop(shop.Page, ShopNotice.AtTheStore), EndedBy.Quit);
                desk.Restore(restored => ShowWhatChanged(desk, NoticeOf(restored)));
            }
        }

        /// <summary>On the shop's page that had no answer from the store, asks it for its prices once more. Elsewhere it changes nothing.</summary>
        public void AskTheStoreAgain()
        {
            if (Screen is AppScreen.Shop { Page: { MoneyGoods: MoneyGoods.NoAnswer } } && _shop.TryGet(out ShopDesk? desk))
            {
                desk.AskForPrices();
                ShowShopPage(desk, ShopNotice.None);
            }
        }

        /// <summary>Puts away what the shop's page says over itself. While it says nothing, or waits for the store, it changes nothing.</summary>
        public void CloseShopNotice()
        {
            if (Screen is AppScreen.Shop { Notice: not (ShopNotice.None or ShopNotice.AtTheStore) } && _shop.TryGet(out ShopDesk? desk))
            {
                ShowShopPage(desk, ShopNotice.None);
            }
        }

        /// <summary>The shop in short for home's plate; None while it is not open to the player.</summary>
        private Option<ShopInShort> ShopNow =>
            OpenShop.TryGet(out ShopDesk? desk) ? Option.Some(new ShopInShort(_gold, desk.HasNewStarterPack(IsPastLevel20))) : Option.None<ShopInShort>();

        /// <summary>How many days the player has solved; None while the Daily Lot is not open to them.</summary>
        private Option<int> DaysSolved => OpenDaily.TryGet(out DailyDesk? daily) ? Option.Some(daily.Counts.Solved) : Option.None<int>();

        /// <summary>
        /// The shop as it stands. The grounds of every total of days the player has reached are theirs first, so that none of
        /// them asks for days they have: they may have solved those before there were grounds, or on another phone.
        /// </summary>
        private ShopPage PageNow(ShopDesk desk)
        {
            Option<int> daysSolved = DaysSolved;
            if (daysSolved.TryGet(out int days))
            {
                desk.KeepGrounds(days);
            }

            return desk.PageOf(_gold, isStarterPackOpen: IsPastLevel20, daysSolved);
        }

        /// <summary>Shows the shop's page with this notice; while a purchase the player walked away from is still open at the store, it waits for that.</summary>
        private void ShowShopPage(ShopDesk desk, ShopNotice notice) =>
            Show(new AppScreen.Shop(PageNow(desk), desk.IsAtTheStore ? ShopNotice.AtTheStore : notice), EndedBy.Quit);

        /// <summary>Shows a ground's page over this page of the shop, which has the grounds while the Daily Lot is open to the player.</summary>
        private void ShowGround(ShopPage page, DailyReward reward)
        {
            if (page.Grounds.TryGet(out ShopGrounds? grounds))
            {
                Show(new AppScreen.GroundInShop(page, grounds, reward), EndedBy.Quit);
            }
        }

        /// <summary>The store's window is closed. What the store does not sell because the player has it comes to this phone as RESTORE PURCHASES would bring it.</summary>
        private void ComesFromTheStore(ShopDesk desk, PurchaseEnd end)
        {
            if (end is PurchaseEnd.TheirsAlready)
            {
                desk.Restore(restored => ShowWhatChanged(desk, NoticeOf(restored)));
            }
            else
            {
                ShowWhatChanged(desk, end is PurchaseEnd.PaidLater ? ShopNotice.PaidLater : ShopNotice.None);
            }
        }

        private static ShopNotice NoticeOf(Option<int> restored) =>
            !restored.TryGet(out int products) ? ShopNotice.StoreSilent
            : products > 0 ? ShopNotice.Restored
            : ShopNotice.NothingMissing;

        private void Follow(ShopDesk desk)
        {
            desk.Changed = () => ShowWhatChanged(desk, NoticeThatStays);
            desk.GoldBought = GotGoldInTheShop;
            desk.Paid = product =>
            {
                _book.Purchased(product);
                PaidForTheProgress();
            };
        }

        /// <summary>What the shop's page goes on saying over itself when the store tells something while nobody waits for it: all but that a purchase is not paid yet, as it may be now.</summary>
        private ShopNotice NoticeThatStays =>
            Screen is AppScreen.Shop { Notice: ShopNotice.Restored or ShopNotice.NothingMissing or ShopNotice.StoreSilent } shop ? shop.Notice : ShopNotice.None;

        /// <summary>The store's answer came, or the player is back from its window: what shows of the shop is made anew. On the shop's page this notice comes with it.</summary>
        private void ShowWhatChanged(ShopDesk desk, ShopNotice notice)
        {
            switch (Screen)
            {
                case AppScreen.Home { ShopPlate: var plate } when plate.HasValue:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Shop:
                    ShowShopPage(desk, notice);
                    ScreenUpdated();
                    break;
                case AppScreen.SkinInShop look:
                    Show(new AppScreen.SkinInShop(PageNow(desk), look.Skin), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.GroundInShop look:
                    ShowGround(PageNow(desk), look.Reward);
                    ScreenUpdated();
                    break;
            }
        }

        private void GotGoldInTheShop(Gold bought)
        {
            _gold = new Gold(_gold.Value + bought.Value);
            KeepSave();
            _book.GoldChanged(GoldSource.Purchase, bought, _gold);
        }
    }
}
