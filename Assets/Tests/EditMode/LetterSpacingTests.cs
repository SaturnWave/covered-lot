using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// How Unity's standard text generator (TextCore) reads letter-spacing, on which every tracked label of CoveredLot.uss
    /// stands: as hundredths of the text's em, as TextMesh Pro does, whatever unit the sheet writes, so the design's 0.18em
    /// is written 18px. The LEVEL kicker of the play screen's plate (10 units, the design's 0.18em) measures wider than the
    /// same word untracked by the 1.8 units of each of the four gaps between its letters (the generator adds none after the
    /// last, and measures to whole units in this panel); a sheet that wrote 1.8px would track it by a tenth of that, as the
    /// fidelity review found every label set. Should Unity read the unit one day, the gaps would be ten times as wide, this
    /// test would fail, and the sheet's letter-spacing would need rewriting in px.
    /// </summary>
    [HostileCulture]
    public sealed class LetterSpacingTests : UITestFixture
    {
        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = new Vector2(360, 800);

        [Test]
        public void A_letter_spacing_of_18_on_10_unit_text_tracks_each_letter_1_8_units_as_the_design_s_0_18em()
        {
            var screen = new VisualElement();
            screen.AddToClassList(StyleNames.Screen);
            var tracked = new Label("LEVEL");
            tracked.AddToClassList(StyleNames.PlateKicker);
            var untracked = new Label("LEVEL");
            untracked.AddToClassList(StyleNames.PlateKicker);
            untracked.style.letterSpacing = 0f;
            screen.Add(tracked);
            screen.Add(untracked);
            rootVisualElement.Add(screen);
            simulate.FrameUpdate();

            float added = WidthOf(tracked) - WidthOf(untracked);

            Assert.That(tracked.resolvedStyle.letterSpacing, Is.EqualTo(18f), "the kicker's letter-spacing as the sheet writes it");
            Assert.That(added, Is.EqualTo(4f * 1.8f).Within(1f), "the width the kicker's tracking adds to LEVEL");
        }

        private static float WidthOf(Label label) =>
            label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
    }
}
