using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// One skin of the shop, looked at (docs/design-q198/pick/shop.html, "skin"): the whole page has its ground, with a large lot
    /// right on it, the skin's name painted there, what it costs beside what the player has, and the plate that gets it. On a
    /// large window the lot stands at the left and the words at the right, with the price as coins.
    /// </summary>
    public sealed class SkinView : ScreenPage<AppScreen.SkinInShop>
    {
        private readonly Purse _purse;

        public SkinView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, navigator.LeaveShop, StyleNames.SkinPage)
        {
            _purse = new Purse(ink);
            AddToTheBar(_purse);
        }

        protected override bool IsPrintedAlike(AppScreen.SkinInShop before, AppScreen.SkinInShop now) =>
            ReferenceEquals(before.Page, now.Page) && before.Skin == now.Skin;

        protected override void Print(AppScreen.SkinInShop screen)
        {
            SkinPicture skin = SkinPicture.Of(screen);
            LotSkin shown = skin.Skin;
            Func<GroundInk> ground = () => Ink.GroundOf(shown);
            SetTitle(skin.Title);
            _purse.Gold = skin.Gold;
            var yard = new Yard(Ink, ground);
            yard.Add(new LotOnItsGround(Ink, ground, across: Window.Ticket is TicketForm.Tall or TicketForm.Wide ? 7 : 5));
            yard.Add(WordsOf(skin, ground));
            Body.Clear();
            Body.Add(yard);
            Body.Add(Classed.Box(StyleNames.SkinFoot, GetPlate(skin), PaperText.Sentence(StyleNames.SkinsRule, skin.SkinsRule)));
        }

        /// <summary>The page says nothing over itself, and nothing on it changes but with a new print.</summary>
        protected override void Update(AppScreen.SkinInShop screen)
        {
        }

        protected override void Press(SlipAct act) => throw new ArgumentOutOfRangeException(nameof(act), act, "The page of a skin has no slip.");

        private VisualElement WordsOf(SkinPicture skin, Func<GroundInk> ground)
        {
            VisualElement words = Classed.Box(StyleNames.SkinTells, new PaintedLines(StyleNames.SkinPainted, new[] { skin.Name }, () => ground().Top));
            if (skin.Terms.TryGet(out SkinTermsPicture.ForGold? terms))
            {
                VisualElement cost = Classed.Box(StyleNames.SkinCost, PaperText.Print(StyleNames.SkinPrice, terms.Price));
                if (terms.Worth.TryGet(out string? worth))
                {
                    cost.Add(PaperText.Print(StyleNames.SkinWorth, worth));
                }

                words.Add(cost);
            }

            if (skin.SavedOn(Window.Ticket).TryGet(out SavedCoinsPicture? saved))
            {
                words.Add(new SavedCoins(Ink, saved, ground));
            }

            words.Add(PaperText.Sentence(StyleNames.SkinHave, skin.Have));
            return words;
        }

        /// <summary>The plate that gets the skin, dull while the gold does not reach; once the player has it, the tile that says their lots have it.</summary>
        private VisualElement GetPlate(SkinPicture skin)
        {
            if (!skin.Terms.HasValue)
            {
                return FlatTile.Saying(skin.InUse);
            }

            WordPlate plate = WordPlate.Flat(skin.CanGet ? () => Do(Navigator.GetSkin) : null);
            plate.SetTone(skin.CanGet ? PlateTone.Accent : PlateTone.Dark);
            plate.AddToClassList(StyleNames.GetPlate);
            plate.EnableInClassList(StyleNames.GetPlateDull, !skin.CanGet);
            plate.Word = skin.Get;
            return plate;
        }
    }
}
