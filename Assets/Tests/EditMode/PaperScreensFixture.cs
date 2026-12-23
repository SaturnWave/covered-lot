using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The tests of the screens the user picked the paper design for, the Daily Lot's, the league's and the duels' (Q199): the
    /// game shown to the design's own player, in the owner's build, in one of the windows the design was drawn in.
    /// </summary>
    [HostileCulture]
    public abstract class PaperScreensFixture : UITestFixture
    {
        /// <summary>How many times larger than its glyphs were sampled print may be drawn before its corners show round.</summary>
        private const float MostStretch = 3f;

        protected static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        protected static CatalogueResult Catalogue(TestForm form) => LevelCatalogue.Load(new ResourcesLevelTexts(), form);

        /// <summary>The navigator of the design's player over these, on the owner's home, for a player who has no duels.</summary>
        protected static Navigator PlayerOver(DailyDesk daily, LeagueDesk league) => PlayerOver(daily, league, Option.None<DuelDesk>());

        /// <summary>The same for a player who has duels.</summary>
        protected static Navigator PlayerOver(DailyDesk daily, LeagueDesk league, DuelDesk duels) => PlayerOver(daily, league, Option.Some(duels));

        private static Navigator PlayerOver(DailyDesk daily, LeagueDesk league, Option<DuelDesk> duels) => new(
            new MemorySaves(DailySamples.Save),
            Catalogue,
            TestOwner,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Option.Some(daily),
            Option.Some(league),
            duels);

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

        protected ScreenHost ShowOnAPhone(Navigator navigator) => Show(navigator, PaperWindow.Phone);

        protected ScreenHost Show(Navigator navigator, PaperWindow window) => Show(navigator, window, new GameOnlyTexts());

        /// <param name="texts">What is copied, pasted and shared.</param>
        protected ScreenHost Show(Navigator navigator, PaperWindow window, GameOnlyTexts texts)
        {
            pixelsPerPoint = window.PixelsPerUnit;
            panelSize = window.Size;
            var host = new ScreenHost(navigator, BuildKind.Release, Option.None<IPlayDataChoice>(), texts);
            rootVisualElement.Add(host);
            host.Pad(window.Insets);
            Settle(simulate, host);
            Assert.That(window.IsFilledBy(host.worldBound), Is.True, "whether the screens fill the window: " + host.worldBound);

            return host;
        }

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
