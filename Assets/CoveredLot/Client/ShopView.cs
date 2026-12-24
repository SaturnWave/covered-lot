using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The shop in the design the user picked (docs/design-q198/pick/shop.html, version B: The lot): the wares stand on the
    /// ground the player's own lots have. First the starter pack, half out from under its tarp, then the gold and the skins;
    /// once the pack is the player's, or before it is offered, the gold has its place. While nothing is sold for money, a
    /// closed tarp or an empty place says why, and the skins, which gold buys, have the rest. On a narrow window all of it
    /// stands in one column, on a large one in two halves. The grounds that days at the Daily Lot give stand on a shelf under
    /// that, for which the page is longer than the window.
    /// </summary>
    public sealed class ShopView : ScreenPage<AppScreen.Shop>
    {
        /// <summary>The most skins that stand two and two.</summary>
        private const int MostTwoAndTwo = 4;

        private readonly PageScroll _scroll = new();
        private readonly Purse _purse;

        /// <summary>Lies over the wares, unseen, and takes their presses while the page waits for the store.</summary>
        private readonly VisualElement _curtain = Classed.Element(StyleNames.ShopCurtain, PickingMode.Ignore);

        /// <summary>How far down the page the player was when they went on to look at a skin or a ground, to which they come back.</summary>
        private Option<float> _leftAt;

        public ShopView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, navigator.LeaveShop, StyleNames.Shop)
        {
            _purse = new Purse(ink);
            AddToTheBar(_purse);
            Body.Add(_scroll);
            Body.Add(_curtain);
            Fit();
        }

        /// <summary>The player is home, which they may have reached from a ground's page too: the shop opens at its top next time.</summary>
        internal void OpenAtTheTop() => _leftAt = Option.None<float>();

        protected override void Open()
        {
            if (_leftAt.TryGet(out float place))
            {
                _scroll.ReturnTo(place);
            }
            else
            {
                _scroll.ScrollToTheTop();
            }

            _leftAt = Option.None<float>();
        }

        protected override void Fit() => _scroll.Reach(Padding.Left.Value, Padding);

        protected override void Repad(SafeInsets insets) => Fit();

        protected override bool IsPrintedAlike(AppScreen.Shop before, AppScreen.Shop now) => ReferenceEquals(before.Page, now.Page);

        protected override void Print(AppScreen.Shop screen)
        {
            ShopPicture shop = ShopPicture.Of(screen);
            SetTitle(shop.Title);
            _purse.Gold = shop.Gold;
            _scroll.Page.Clear();
            VisualElement wares = Classed.Element(StyleNames.InHalves, PickingMode.Ignore);
            var yard = new Yard(Ink, () => Ink.Ground);
            yard.Add(wares);
            _scroll.Page.Add(yard);
            _scroll.RunOn(AddShelf(yard, shop.Grounds));
            EnableInClassList(StyleNames.ShopWithoutMoney, shop.Goods is not ShopGoodsPicture.OnSale);
            switch (shop.Goods)
            {
                case ShopGoodsPicture.OnSale sale:
                    AddWares(wares, shop, sale);
                    _scroll.Page.Add(ShopFoot.Of(Ink, sale, Buy, () => Do(Navigator.RestorePurchases)));
                    break;
                case ShopGoodsPicture.Covered covered:
                    wares.Add(new ClosedCloth(Ink, covered, Window.Ticket));
                    wares.Add(SkinsOf(shop, SkinSize.Largest));
                    break;
                case ShopGoodsPicture.Awaited awaited:
                    var asked = new EmptyGoodsPlace(Ink, Window.Ticket);
                    SayOnceItTakesAWhile(() => asked.Say(new[] { awaited.Words }));
                    wares.Add(asked);
                    wares.Add(SkinsOf(shop, SkinSize.Largest));
                    break;
                case ShopGoodsPicture.Missing missing:
                    var empty = new EmptyGoodsPlace(Ink, Window.Ticket);
                    empty.Say(ShopGoodsPicture.Missing.LinesOn(Window.Ticket).ToArray(), AskAgainPlate(missing.TryAgain));
                    wares.Add(empty);
                    wares.Add(SkinsOf(shop, SkinSize.Largest));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(screen), "The shop has no place for these goods.");
            }
        }

        protected override void Update(AppScreen.Shop screen)
        {
            ShopPicture shop = ShopPicture.Of(screen);
            _curtain.pickingMode = shop.WaitsForTheStore ? PickingMode.Position : PickingMode.Ignore;
            ShowSlip(shop.Slip);
        }

        protected override void Press(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Navigator.RestorePurchases();
                    break;
                case SlipAct.Back:
                    Navigator.CloseShopNotice();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The shop's slip has no such plate.");
            }
        }

        /// <summary>The starter pack with the small wares under or beside it, or the gold in its place.</summary>
        private void AddWares(VisualElement wares, ShopPicture shop, ShopGoodsPicture.OnSale sale)
        {
            if (sale.StarterPack.TryGet(out StarterPackPicture? pack))
            {
                wares.Add(new StarterPack(Ink, pack, Window.Ticket, () => Buy(StoreProduct.StarterPack)));
                wares.Add(Classed.Box(StyleNames.Wares, GoldPacks.InARow(Ink, sale.Packs, Buy), SkinsOf(shop, SkinSize.BesideThePack)));
            }
            else
            {
                VisualElement gold = GoldPacks.InThePacksPlace(Ink, sale.Packs, Window, Buy);
                gold.AddToClassList(StyleNames.GoldPacksLarge);
                wares.Add(gold);
                wares.Add(SkinsOf(shop, SkinSize.BesideTheGold));
            }
        }

        /// <summary>Adds the shelf of the grounds under the wares, and gives it back; None while the player has no Daily Lot, whose days give them.</summary>
        private Option<VisualElement> AddShelf(Yard yard, ReadOnlyArray<ShopSkinPicture> grounds)
        {
            if (grounds.Count == 0)
            {
                return Option.None<VisualElement>();
            }

            VisualElement shelf = GroundShelf.Of(Ink, grounds, Window, Look, Choose);
            yard.Add(shelf);
            return Option.Some(shelf);
        }

        /// <summary>The skins in this size, or, where it holds four at most and there are more, in the one that holds them all.</summary>
        private VisualElement SkinsOf(ShopPicture shop, SkinSize size) =>
            SkinShelf.Of(Ink, shop, shop.Skins.Count > MostTwoAndTwo ? SkinSize.BesideTheGold : size, Window, Choose);

        private PlateButton AskAgainPlate(string word)
        {
            WordPlate plate = WordPlate.Lesser(() => Do(Navigator.AskTheStoreAgain));
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.EmptyGoodsPlate);
            plate.SetIcon(Icon.Restart, Window.Ticket == TicketForm.Wide ? 24f : 19f);
            plate.Word = word;
            return plate;
        }

        private void Buy(StoreProduct product) => Do(() => Navigator.Buy(product));

        private void Choose(LotSkin skin) => StepAside(() => Navigator.ChooseSkin(skin));

        private void Look(LotSkin ground) => StepAside(() => Navigator.LookAtGround(ground));

        /// <summary>Does a step that may lead to the page of a skin or a ground, from which the player comes back to this place.</summary>
        private void StepAside(Action step)
        {
            float place = _scroll.Place;
            Do(step);
            _leftAt = Navigator.Screen is AppScreen.SkinInShop or AppScreen.GroundInShop ? Option.Some(place) : Option.None<float>();
        }
    }
}
