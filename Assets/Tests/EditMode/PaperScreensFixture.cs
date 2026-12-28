using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The tests of the screens the user picked the paper design for, the Daily Lot's, the league's, the duels' and the shop's
    /// (Q199): the game shown to the design's own player, in the owner's build, in one of the windows the design was drawn in.
    /// </summary>
    [HostileCulture]
    public abstract class PaperScreensFixture : UITestFixture
    {
        /// <summary>How many times larger than its glyphs were sampled print may be drawn before its corners show round.</summary>
        private const float MostStretch = 3f;

        protected static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        protected static CatalogueResult Catalogue(ShippedPack pack) => LevelCatalogue.Load(new ResourcesLevelTexts(), pack);

        /// <summary>The navigator of the design's player over these, on the owner's home, for a player who has no duels.</summary>
        protected static Navigator PlayerOver(DailyDesk daily, LeagueDesk league) => PlayerOver(DailySamples.Save, Desks.None.With(daily).With(league));

        /// <summary>The same for a player who has duels.</summary>
        protected static Navigator PlayerOver(DailyDesk daily, LeagueDesk league, DuelDesk duels) =>
            PlayerOver(DailySamples.Save, Desks.None.With(daily).With(league).With(duels));

        /// <summary>The same for the player with this save.</summary>
        protected static Navigator PlayerOver(TestSave save, Desks desks) => PlayerOver(save, desks, new AdsWatchedAtOnce());

        /// <summary>The same, with these ads to choose for a reward.</summary>
        protected static Navigator PlayerOver(TestSave save, Desks desks, IRewardedAds rewardedAds) => new(
            new MemorySaves(save),
            Catalogue,
            TestOwner,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            desks,
            Option.Some(rewardedAds));

        /// <summary>The home of the design's player with the day standing so.</summary>
        protected static Navigator PlayerWith(DailySample sample)
        {
            DailyDesk daily = DailySamples.DeskOf(sample, new ResourcesLevelTexts());
            return PlayerOver(daily, LeagueSamples.DeskBeside(sample, daily));
        }

        /// <summary>The same with the day and the duels standing so.</summary>
        protected static Navigator AtHome(DailySample day, DuelSample duels)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(day, texts);
            return PlayerOver(daily, LeagueSamples.DeskBeside(day, daily), DuelSamples.DeskOf(duels, texts));
        }

        /// <summary>The same with the shop standing so.</summary>
        protected static Navigator AtHome(ShopSample sample, DailySample day = DailySample.Solved, DuelSample duels = DuelSample.Page) =>
            PlayerWith(ShopSamples.SaveOf(sample), ShopSamples.DeskOf(sample), day, duels);

        /// <summary>The Daily Lot's page as the sample has it.</summary>
        protected static Navigator OnThePageOf(DailySample sample)
        {
            Navigator navigator = PlayerWith(sample);
            navigator.ShowDaily();

            return navigator;
        }

        /// <summary>The same with the streak shown or hidden (Q103), once its player has come back from the settings.</summary>
        protected static Navigator OnThePageOf(DailySample sample, StreakSwitch streak)
        {
            Navigator navigator = OnThePageOf(sample);
            Switch(navigator, streak);

            return navigator;
        }

        /// <summary>The same on a day whose lot was easy, with the highest chart there is.</summary>
        protected static Navigator OnThePageOfAnEasyDay(DailySample sample)
        {
            DailyDesk daily = DailySamples.DeskOnAnEasyDay(sample, new ResourcesLevelTexts());
            Navigator navigator = PlayerOver(daily, LeagueSamples.DeskBeside(sample, daily));
            navigator.ShowDaily();

            return navigator;
        }

        /// <summary>The same for a player with a year of days behind them, all but today's.</summary>
        protected static Navigator OnThePageAfterAYear(StreakSwitch streak)
        {
            DailyDesk daily = DailySamples.DeskAfterAYear(new ResourcesLevelTexts());
            Navigator navigator = PlayerOver(daily, LeagueSamples.DeskBeside(DailySample.NotPlayed, daily));
            navigator.ShowDaily();
            Switch(navigator, streak);

            return navigator;
        }

        private static void Switch(Navigator onThePage, StreakSwitch streak)
        {
            onThePage.LeaveDaily();
            onThePage.SwitchStreak(streak);
            onThePage.ShowDaily();
        }

        /// <summary>The league's page that the sample is of.</summary>
        protected static Navigator At(LeagueSample sample)
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new ResourcesLevelTexts());
            Navigator navigator = PlayerOver(daily, LeagueSamples.DeskOf(sample, daily));
            LeagueSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The duels' page that the sample is of.</summary>
        protected static Navigator At(DuelSample sample)
        {
            Navigator navigator = AtHome(DailySample.Solved, sample);
            DuelSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The shop's page that the sample is of, with the days the sample's player has solved.</summary>
        protected static Navigator At(ShopSample sample)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = ShopSamples.DailyOf(sample, texts);
            Navigator navigator = PlayerWith(
                ShopSamples.SaveOf(sample), ShopSamples.DeskOf(sample), daily, LeagueSamples.DeskBeside(DailySample.NotPlayed, daily), DuelSamples.DeskOf(DuelSample.Page, texts));
            ShopSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The card of the sample's prize, which comes before the day's page.</summary>
        protected static Navigator At(PrizeSample sample)
        {
            Navigator navigator = PlayerOver(DailySamples.Save, PrizeSamples.DesksOf(sample, new ResourcesLevelTexts()));
            navigator.ShowDaily();

            return navigator;
        }

        /// <summary>The design's player in a shop that sells through this store, with nothing bought yet.</summary>
        protected static Navigator InTheShopOf(IAppStore store)
        {
            Navigator navigator = PlayerWith(
                ShopSamples.SaveOf(ShopSample.Page), ShopSamples.DeskOver(store), DailySample.Solved, DuelSample.Page);
            navigator.ShowShop();

            return navigator;
        }

        private static Navigator PlayerWith(TestSave save, ShopDesk shop, DailySample day, DuelSample duels)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(day, texts);
            return PlayerWith(save, shop, daily, LeagueSamples.DeskBeside(day, daily), DuelSamples.DeskOf(duels, texts));
        }

        private static Navigator PlayerWith(TestSave save, ShopDesk shop, DailyDesk daily, LeagueDesk league, DuelDesk duels) =>
            PlayerOver(save, Desks.None.With(daily).With(league).With(duels).With(shop));

        protected static Rect BoundOf(VisualElement within, string className) =>
            (within.Q(className: className) ?? throw new AssertionException("Nothing shows " + className + ".")).worldBound;

        /// <summary>The pieces of a first try that wins the lot at par, in their order.</summary>
        protected static int[] ParPathOf(LotLevel lot) =>
            LotSolver.PeakPar(lot, lot.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path.Select(exit => (int)exit.Piece.Value).ToArray()
                : throw new AssertionException("The engine finds no winning order.");

        protected static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        /// <summary>INSIGHT, by its count: the one booster that has one.</summary>
        protected static VisualElement InsightOf(ScreenHost host) => host.Play.Q(className: StyleNames.BoosterCount) ?? throw new AssertionException("The play screen has no INSIGHT.");

        /// <summary>The place of a slip over this screen or page.</summary>
        protected static VisualElement SlipOver(VisualElement screen) => screen.Q(className: StyleNames.Slip) ?? throw new AssertionException("The screen has no slip.");

        /// <summary>The home of an owner who has won nothing yet and has chosen this motion.</summary>
        protected static Navigator OwnersHome(Motion motion) => new(
            new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithSettings(PlaySettings.Default.WithMotion(motion))), Catalogue, TestOwner);

        /// <summary>The Example in play on a phone, for the same owner.</summary>
        protected ScreenHost ShowTheExample(Motion motion)
        {
            Navigator navigator = OwnersHome(motion);
            navigator.Open(0);

            return ShowOnAPhone(navigator);
        }

        protected ScreenHost ShowOnAPhone(Navigator navigator) => Show(navigator, PaperWindow.Phone);

        protected ScreenHost Show(Navigator navigator, PaperWindow window) => Show(navigator, window, new GameOnlySharing());

        /// <param name="phone">What is copied, pasted and shared.</param>
        protected ScreenHost Show(Navigator navigator, PaperWindow window, GameOnlySharing phone) => Show(navigator, window, phone, Option.None<TestStore>());

        /// <param name="testStore">The store the shop sells through, whose window the screens show; None for any other.</param>
        protected ScreenHost Show(Navigator navigator, PaperWindow window, Option<TestStore> testStore) => Show(navigator, window, new GameOnlySharing(), testStore);

        private ScreenHost Show(Navigator navigator, PaperWindow window, GameOnlySharing phone, Option<TestStore> testStore) =>
            Show(new ScreenHost(navigator, BuildKind.Release, Option.None<IPlayDataChoice>(), phone, testStore), window);

        /// <summary>These screens in the window, where they start, every motion played out.</summary>
        protected ScreenHost Show(ScreenHost host, PaperWindow window)
        {
            pixelsPerPoint = window.PixelsPerUnit;
            panelSize = window.Size;
            rootVisualElement.Add(host);
            host.Pad(window.Insets);
            Settle(simulate, host);
            Assert.That(window.IsFilledBy(host.worldBound), Is.True, "whether the screens fill the window: " + host.worldBound);

            return host;
        }

        protected void Press(ScreenHost host, VisualElement pressed)
        {
            simulate.Click(pressed);
            Settle(simulate, host);
        }

        protected void ScrollTo(ScreenHost host, ScrollView scroll, float offset)
        {
            scroll.scrollOffset = new Vector2(0f, offset);
            Settle(simulate, host);
        }

        /// <summary>The one shown element of the class.</summary>
        protected static VisualElement TheOne(VisualElement within, string className) => ShownElements.WithClass(within, className).Single();

        /// <summary>
        /// The page's words and plates that do not lie whole in the window, what takes a press on the window's fold (a plate
        /// that only shows something may lie across it), and the words with too little room or drawn too large for their glyphs.
        /// </summary>
        protected IEnumerable<string> FaultsOf(VisualElement page, PaperWindow window)
        {
            List<Label> print = ShownElements.OfType<Label>(page).Where(label => label.text.Length > 0).ToList();
            List<PlateButton> plates = ShownElements.OfType<PlateButton>(page);
            Assert.That(print, Is.Not.Empty, "the page's words at " + window);
            Assert.That(plates, Is.Not.Empty, "the page's plates at " + window);

            return print.Where(label => !LiesIn(window, label)).Select(label => "runs off the window: " + label.text + " at " + label.worldBound)
                .Concat(plates.Where(plate => !LiesIn(window, plate)).Select(plate => "runs off the window: " + NameOf(plate)))
                .Concat(plates.Where(plate => TakesAPress(plate) && !Scrolls(plate) && window.FoldsThrough(plate.worldBound)).Select(plate => "lies on the fold: " + NameOf(plate)))
                .Concat(SqueezedLabels(page).Select(words => "has too little room: " + words))
                .Concat(StretchedPrint(page).Select(words => "is drawn too large for its glyphs: " + words));
        }

        private static bool TakesAPress(PlateButton plate) => plate.ClassListContains(StyleNames.Pressable);

        /// <summary>Whether this lies whole in the window; of what scrolls, which runs off its foot, whether it lies between its sides.</summary>
        private static bool LiesIn(PaperWindow window, VisualElement element) =>
            Scrolls(element) ? window.HoldsAcross(element.worldBound) : window.HoldsClear(element.worldBound);

        private static bool Scrolls(VisualElement element) => element.GetFirstAncestorOfType<ScrollView>() is not null;

        private static string NameOf(PlateButton plate) => string.Join(".", plate.GetClasses()) + " at " + plate.worldBound;

        /// <summary>The print shown larger than <see cref="MostStretch"/> times the size its font asset samples its glyphs at.</summary>
        protected List<string> StretchedPrint(VisualElement within) => within.Query<Label>().ToList()
            .Where(label => ShownElements.IsShown(label) && label.text.Length > 0)
            .Where(label => label.resolvedStyle.fontSize * pixelsPerPoint > FontAssetOf(label).faceInfo.pointSize * MostStretch)
            .Select(label => label.text)
            .ToList();

        /// <summary>The label's font asset. A sheet imported while the asset it names was missing gives the label none.</summary>
        private static FontAsset FontAssetOf(Label label)
        {
            FontAsset asset = label.resolvedStyle.unityFontDefinition.fontAsset;
            return asset != null ? asset : throw new AssertionException("No font asset draws: " + label.text);
        }
    }
}
