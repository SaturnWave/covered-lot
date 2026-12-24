using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// One of the Daily Lot's grounds, looked at in the shop (docs/design-q198/pick/shop.html, "ground" and "earned"): the page
    /// of a skin, its yard laid with the ground's pattern under a lot half emptied. Where a skin has its price lies a stub of
    /// the Daily Lot's ticket that counts the days, and the plate under the yard leads to the Daily Lot. Once the ground is the
    /// player's the stub has its stamp, and the plate puts the ground in use.
    /// </summary>
    public sealed class GroundView : ScreenPage<AppScreen.GroundInShop>
    {
        private readonly Purse _purse;

        public GroundView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, navigator.LeaveShop, StyleNames.GroundPage)
        {
            AddToClassList(StyleNames.SkinPage);
            _purse = new Purse(ink);
            AddToTheBar(_purse);
        }

        protected override bool IsPrintedAlike(AppScreen.GroundInShop before, AppScreen.GroundInShop now) =>
            ReferenceEquals(before.Page, now.Page) && before.Reward == now.Reward;

        protected override void Print(AppScreen.GroundInShop screen)
        {
            GroundPicture picture = GroundPicture.Of(screen);
            LotSkin shown = picture.Skin;
            Func<GroundInk> ground = () => Ink.GroundOf(shown);
            SetTitle(picture.Title);
            _purse.Gold = picture.Gold;
            var yard = new Yard(Ink, ground, new LotOnItsGround(Ink, ground, Window.Ticket, PicturedLot.HalfEmptied));
            yard.Add(WordsOf(picture, yard));
            Body.Clear();
            Body.Add(yard);
            Body.Add(Classed.Box(StyleNames.SkinFoot, PlateOf(picture), PaperText.Sentence(StyleNames.SkinsRule, picture.SkinsRule)));
        }

        /// <summary>The page says nothing over itself, and nothing on it changes but with a new print.</summary>
        protected override void Update(AppScreen.GroundInShop screen)
        {
        }

        protected override void Press(SlipAct act) => throw new ArgumentOutOfRangeException(nameof(act), act, "The page of a ground has no slip.");

        /// <summary>The ground's name painted on it, the days that give it while they are still to come, and the stub.</summary>
        private VisualElement WordsOf(GroundPicture ground, Yard yard)
        {
            VisualElement words = Classed.Box(StyleNames.SkinTells, new PaintedLines(StyleNames.SkinPainted, new[] { ground.Name }, () => yard.Ground.Flat));
            words.EnableInClassList(StyleNames.GroundInStrip, ground.Skin == LotSkin.Brass);
            if (ground.Stub is GroundStubPicture.StillToCome)
            {
                words.Add(new WideLine(StyleNames.GroundReach, ground.Stub.Reach));
            }

            words.Add(GroundStub.On(yard, Ink, ground.Stub));
            return words;
        }

        private VisualElement PlateOf(GroundPicture ground) => ground.Hold switch
        {
            SkinHold.ForDays => PlateFor(ground.DailyLot, Navigator.ShowDaily),
            SkinHold.Theirs => PlateFor(ground.Use, Navigator.UseGround),
            SkinHold.InUse => FlatTile.Saying(ground.InUse),
            _ => throw new ArgumentOutOfRangeException(nameof(ground), ground.Hold, "The page of a ground has no plate for this."),
        };

        private WordPlate PlateFor(string word, Action step)
        {
            WordPlate plate = WordPlate.High(() => Do(step));
            plate.SetTone(PlateTone.Accent);
            plate.Word = word;
            return plate;
        }
    }
}
