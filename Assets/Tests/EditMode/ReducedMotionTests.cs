using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The screens with reduced motion: a page, a card, the marks' sheet and a toast fade in and out where they stand, and in
    /// the lot nothing shakes, nudges or drops into its place; what the player looks at or reads stays as long as ever, as a
    /// toast, the stars of a win one after another, and the pace of the home's demo. Each is watched with full motion too,
    /// where the same thing travels, which shows that the watch would see it.
    /// </summary>
    [HostileCulture]
    public sealed class ReducedMotionTests : PaperScreensFixture
    {
        /// <summary>One frame of a watch, in milliseconds.</summary>
        private const float Frame = 20f;

        private static readonly int[] WinningLine = { 0, 3, 4, 2, 8, 5, 1, 6, 7 };
        private static readonly int[] FailingLine = { 0, 3, 1, 8 };

        /// <summary>An element that is neither moved, nor scaled, nor turned.</summary>
        private static readonly (float Down, float Scale, float Turn) InItsPlace = (0f, 1f, 0f);

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void A_page_fades_in_and_grows_only_with_full_motion(Motion motion, bool grows)
        {
            ScreenHost host = ShowOnAPhone(OwnersHome(motion));

            host.Navigator.ShowLevelList();
            host.Repaint();
            VisualElement list = host.Q(className: StyleNames.LevelList);
            var seen = Watch(600f, () => (Opacity: list.style.opacity.value, Home: host.Home.style.opacity.value, Place: PlaceOf(list)));

            Assert.That(seen.Any(moment => moment.Opacity > 0f && moment.Opacity < 1f), Is.True, "whether the list came by fading in");
            Assert.That(seen.Any(moment => moment.Home > 0f && moment.Home < 1f), Is.True, "whether the home went by fading out");
            Assert.That(seen.Last().Opacity, Is.EqualTo(1f), "the list's opacity in the end");
            Assert.That(ShownElements.IsShown(host.Home), Is.False, "whether the home still shows in the end");
            Assert.That(seen.Any(moment => moment.Place != InItsPlace), Is.EqualTo(grows), "whether the list was ever drawn at another size");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void A_toast_shows_as_long_with_either_motion_and_pops_only_with_full(Motion motion, bool pops)
        {
            ScreenHost host = ShowTheExample(motion);
            Toast toast = host.Play.Q<Toast>();

            PressAndLetGo(host, 5);
            var seen = Watch(3000f, () => (toast.IsShown, Opacity: toast.style.opacity.value, Place: PlaceOf(toast)));

            Assert.That(seen.Count(moment => moment.IsShown) * Frame, Is.EqualTo(1500f).Within(2f * Frame), "how long the toast showed");
            Assert.That(seen.Any(moment => moment.Opacity > 0f && moment.Opacity < 1f), Is.True, "whether it faded");
            Assert.That(seen.Last().Opacity, Is.EqualTo(0f), "its opacity in the end");
            Assert.That(seen.Any(moment => moment.Opacity > 0f && moment.Place != InItsPlace), Is.EqualTo(pops), "whether it was ever drawn out of its place");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void The_card_of_a_lost_level_fades_in_and_drops_only_with_full_motion(Motion motion, bool drops)
        {
            ScreenHost host = AtTheLastOf(FailingLine, motion);
            List<VisualElement> cards = host.Play.Query(className: StyleNames.FailCard).ToList();

            host.Play.Scene.ScriptSlide(PieceAt(FailingLine, FailingLine.Length - 1));
            var seen = Watch(4000f, () => cards.Where(ShownElements.IsShown).Select(card => (Opacity: card.style.opacity.value, Place: PlaceOf(card))).ToArray())
                .SelectMany(moment => moment).ToList();

            Assert.That(seen, Is.Not.Empty, "the premise: the moments the card shows, with or without a rescue on it");
            Assert.That(seen.Any(moment => moment.Opacity < 1f), Is.True, "whether it came by fading in");
            Assert.That(seen.Last(), Is.EqualTo((1f, InItsPlace)), "the card in the end");
            Assert.That(seen.Any(moment => moment.Place != InItsPlace), Is.EqualTo(drops), "whether it was ever drawn out of its place");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void The_card_of_a_won_level_slides_up_with_full_motion_and_fades_in_with_reduced(Motion motion, bool slides)
        {
            ScreenHost host = AtTheLastOf(WinningLine, motion);
            VisualElement card = host.Play.Q(className: StyleNames.WinCard);

            host.Play.Scene.ScriptSlide(PieceAt(WinningLine, WinningLine.Length - 1));
            var seen = Watch(5000f, () => (IsShown: ShownElements.IsShown(card), Opacity: card.style.opacity.value, Place: PlaceOf(card))).Where(moment => moment.IsShown).ToList();

            Assert.That(seen, Is.Not.Empty, "the premise: the moments the card shows");
            Assert.That(seen.Any(moment => moment.Opacity < 1f), Is.EqualTo(!slides), "whether it came by fading in");
            Assert.That(seen.Last(), Is.EqualTo((true, 1f, InItsPlace)), "the card in the end");
            Assert.That(seen.Any(moment => moment.Place != InItsPlace), Is.EqualTo(slides), "whether it was ever drawn out of its place");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void The_stars_of_a_win_come_one_after_another_and_turn_only_with_full_motion(Motion motion, bool turn)
        {
            ScreenHost host = AtTheLastOf(WinningLine, motion);
            List<StarFigure> stars = host.Play.Q(className: StyleNames.WinStars).Query<StarFigure>().ToList();

            host.Play.Scene.ScriptSlide(PieceAt(WinningLine, WinningLine.Length - 1));
            List<(float Opacity, (float, float, float) Place)[]> seen = Watch(5000f, () => stars.Select(star => (star.style.opacity.value, PlaceOf(star))).ToArray());
            float[] cameAt = stars.Select((_, star) => seen.FindIndex(moment => moment[star].Opacity > 0f) * Frame).ToArray();

            Assert.That(cameAt, Has.Length.EqualTo(3).And.All.Positive, "the premise: when each star came, in milliseconds");
            Assert.That(cameAt[1] - cameAt[0], Is.EqualTo(190f).Within(2f * Frame), "how long after the first the second came");
            Assert.That(cameAt[2] - cameAt[1], Is.EqualTo(190f).Within(2f * Frame), "how long after the second the third came");
            Assert.That(seen.Last(), Is.All.EqualTo((1f, InItsPlace)), "the stars in the end");
            Assert.That(seen.Any(moment => moment.Any(star => star.Opacity > 0f && star.Place != InItsPlace)), Is.EqualTo(turn), "whether one was ever drawn turned or smaller");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void The_marks_of_a_covered_piece_slide_with_full_motion_and_fade_with_reduced(Motion motion, bool slide)
        {
            ScreenHost host = ShowTheExample(motion);
            VisualElement sheet = host.Play.Q(className: StyleNames.Sheet);

            host.Play.Scene.ScriptDown(new PieceId(3));
            var opening = Watch(1500f, () => (IsShown: ShownElements.IsShown(sheet), Opacity: sheet.style.opacity.value, Place: PlaceOf(sheet))).Where(moment => moment.IsShown).ToList();
            host.Play.Scene.ScriptUp();
            Settle(simulate, host);
            simulate.Click(Plates(sheet, StyleNames.ToneAccent)[0]);
            var closing = Watch(1500f, () => (IsShown: ShownElements.IsShown(sheet), Opacity: sheet.style.opacity.value, Place: PlaceOf(sheet)));

            Assert.That(opening, Is.Not.Empty, "the premise: the moments the sheet shows");
            Assert.That(opening.Last(), Is.EqualTo((true, 1f, InItsPlace)), "the sheet once it is open");
            Assert.That(closing.Last().IsShown, Is.False, "whether it still shows once it is closed");
            Assert.That(opening.Any(moment => moment.Opacity < 1f), Is.EqualTo(!slide), "whether it came by fading in");
            Assert.That(opening.Any(moment => moment.Place != InItsPlace), Is.EqualTo(slide), "whether it was drawn out of its place as it came");
            Assert.That(closing.Any(moment => moment.IsShown && moment.Place != InItsPlace), Is.EqualTo(slide), "whether it was as it went");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void As_a_level_is_lost_its_star_swings_and_the_lot_shakes_only_with_full_motion(Motion motion, bool moves)
        {
            ScreenHost host = AtTheLastOf(FailingLine, motion);
            List<StarFigure> stars = host.Play.Q(className: StyleNames.PlateStars).Query<StarFigure>().ToList();
            VisualElement lot = host.Play.Scene.Children().First();

            host.Play.Scene.ScriptSlide(PieceAt(FailingLine, FailingLine.Length - 1));
            var seen = Watch(4000f, () => (Star: PlaceOf(stars[2]), Lot: PlaceOf(lot)));
            (float Down, float Scale, float Turn) fallen = seen.Last().Star;

            Assert.That(fallen, Is.EqualTo((5f, 1f, -18f)), "the star that the level cost, in the end");
            Assert.That(seen.Any(moment => moment.Star != InItsPlace && moment.Star != fallen), Is.EqualTo(moves), "whether it was ever on its way there");
            Assert.That(seen.Any(moment => moment.Lot != InItsPlace), Is.EqualTo(moves), "whether the lot was ever out of its place");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void The_pieces_of_a_level_fade_in_and_drop_only_with_full_motion(Motion motion, bool drop)
        {
            ScreenHost host = ShowTheExample(motion);
            host.Navigator.BackToList();
            host.Repaint();
            Settle(simulate, host);

            host.Navigator.Open(0);
            host.Repaint();
            List<(float Opacity, float Lift)[]> seen = Watch(2000f, () => host.Play.Scene.Query<PieceFigure>().ToList().Select(piece => (piece.Opacity, piece.Lift)).ToArray());

            Assert.That(seen.Any(moment => moment.Any(piece => piece.Opacity > 0f && piece.Opacity < 1f)), Is.True, "whether they came by fading in");
            Assert.That(seen.Last(), Is.Not.Empty.And.All.EqualTo((1f, 0f)), "the pieces in the end");
            Assert.That(seen.Any(moment => moment.Any(piece => piece.Opacity > 0f && piece.Lift != 0f)), Is.EqualTo(drop), "whether one was ever seen over its place");
        }

        [TestCase(Motion.Full, true)]
        [TestCase(Motion.Reduced, false)]
        public void A_tapped_piece_shows_its_way_and_a_struck_one_is_marked_and_they_nudge_only_with_full_motion(Motion motion, bool nudge)
        {
            ScreenHost host = ShowTheExample(motion);
            PieceFigure waits = TileOf(host, 0);
            Vector2 place = new(waits.X, waits.Y);

            PressAndLetGo(host, 0);
            List<Vector2> tapped = Watch(1000f, () => new Vector2(waits.X, waits.Y));
            PressAndLetGo(host, 5);
            List<bool> struck = Watch(1000f, () => host.Play.Scene.Query<PieceFigure>().ToList().Any(piece => piece.NudgeX != 0f || piece.NudgeY != 0f || piece.Rotation != 0f));

            Assert.That(tapped.Any(at => (at - place).magnitude > 1f), Is.EqualTo(nudge), "whether the tapped piece left its place");
            Assert.That(tapped.Last(), Is.EqualTo(place), "where it stands in the end");
            Assert.That(struck.Contains(true), Is.EqualTo(nudge), "whether a piece was shaken by the one that struck it");
            Assert.That(ShownElements.WithClass(host.Play.Scene, StyleNames.Blocker), Is.Not.Empty, "the mark round the piece in the way");
        }

        [Test]
        public void The_home_s_demo_keeps_its_pace_with_reduced_motion([Values] Motion motion)
        {
            ScreenHost host = ShowOnAPhone(OwnersHome(motion));
            host.Navigator.ShowLevelList();
            host.Repaint();
            Settle(simulate, host);

            host.Navigator.ShowHome();
            host.Repaint();
            List<bool> touches = Watch(4000f, () => host.Home.Query<FlashFigure>().ToList().Count > 0);
            int first = touches.IndexOf(true);
            Assert.That(first, Is.Positive, "the premise: when the demo touched its first piece, in frames");
            int second = touches.IndexOf(true, touches.IndexOf(false, first));

            // The lot stands for 1.3 s; then 640 ms go by before each piece is touched, which takes 190 ms to set out.
            Assert.That(first * Frame, Is.EqualTo(1940f).Within(60f), "when the demo touched its first piece");
            Assert.That(second * Frame, Is.EqualTo(2770f).Within(100f), "when it touched the second");
        }

        /// <summary>What is read after each frame of the panel for this long: a frame steps the screens' clocks by its own time, as a device's does.</summary>
        private List<T> Watch<T>(float milliseconds, Func<T> read)
        {
            var seen = new List<T>();
            for (float watched = 0f; watched < milliseconds; watched += Frame)
            {
                simulate.FrameUpdate(Frame / 1000.0);
                seen.Add(read());
            }

            return seen;
        }

        /// <summary>How the element's own style draws it: how far under its place, in the unit it is given in, at what size and how far turned.</summary>
        private static (float Down, float Scale, float Turn) PlaceOf(VisualElement element)
        {
            StyleTranslate moved = element.style.translate;
            StyleScale scaled = element.style.scale;
            StyleRotate turned = element.style.rotate;

            return (
                moved.keyword == StyleKeyword.Undefined ? InThousandths(moved.value.y.value) : InItsPlace.Down,
                scaled.keyword == StyleKeyword.Undefined ? InThousandths(scaled.value.value.x) : InItsPlace.Scale,
                turned.keyword == StyleKeyword.Undefined ? InThousandths(turned.value.angle.value) : InItsPlace.Turn);
        }

        /// <summary>A curve ends a few millionths off its end.</summary>
        private static float InThousandths(float value) => Mathf.Round(value * 1000f) / 1000f;

        private static PieceId PieceAt(int[] line, int place) => new((byte)line[place]);

        private static void PressAndLetGo(ScreenHost host, int piece)
        {
            host.Play.Scene.ScriptDown(new PieceId((byte)piece));
            host.Play.Scene.ScriptUp();
        }

        /// <summary>The Example with every piece of the line out but its last.</summary>
        private ScreenHost AtTheLastOf(int[] line, Motion motion)
        {
            ScreenHost host = ShowTheExample(motion);
            SlideAll(simulate, host, line.Take(line.Length - 1).ToArray());

            return host;
        }
    }
}
