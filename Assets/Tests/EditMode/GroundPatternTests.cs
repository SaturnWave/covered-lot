using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The patterns of the Daily Lot's four grounds (Q222), as the drawing the user approved has them
    /// (docs/design-q198/pick/grounds.js). Checked in every kind of place a pattern lies in: a level's lot, the shop's small
    /// ones, a tablet's large one, and a yard that reaches far past its lot.
    /// </summary>
    [HostileCulture]
    public sealed class GroundPatternTests
    {
        /// <summary>How far past the slab's edge rounding may put a corner.</summary>
        private const float Slack = 0.01f;

        /// <summary>A lot of 8 by 8 on the phone, the place whose shapes were counted in the drawing.</summary>
        private static readonly PatternPlace OnThePhone = PatternPlace.OnASlab(41f, new LotCells(across: 8, down: 8), 8f);

        private static readonly LotSkin[] Patterned = { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass };

        private static readonly LotSkin[] Plain = { LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick };

        private static readonly Dictionary<string, PatternPlace> Places = new()
        {
            ["a level's lot"] = OnThePhone,
            ["a lot in the shop"] = PatternPlace.OnASlab(26f, new LotCells(across: 5, down: 4), 4f),
            ["the shop's smallest lot"] = PatternPlace.OnASlab(13f, new LotCells(across: 5, down: 4), 3f),
            ["a tablet's lot"] = PatternPlace.OnASlab(72f, new LotCells(across: 6, down: 9), 14f),
            ["the yard round a lot"] = new PatternPlace(36f, new LotCells(across: 7, down: 5), new Rect(-54f, -118f, 360f, 640f)),
        };

        private static IEnumerable<string> PlaceNames => Places.Keys;

        /// <summary>Each tone of the drawing's grounds on the phone's lot: how many shapes it has there, and how much they cover together.</summary>
        private static IEnumerable<TestCaseData> TheDrawing()
        {
            yield return Drawn(LotSkin.Cobble, (55, 15078f), (51, 13061f), (47, 10450f), (66, 17354f), (54, 14357f), (273, 74473f), (273, 74466f));
            yield return Drawn(LotSkin.Timber, (10, 16967f), (10, 16196f), (16, 29900f), (7, 14618f), (17, 30881f), (57, 6136f), (57, 7120f), (126, 742f), (50, 0f), (166, 688f), (19, 232f));
            yield return Drawn(LotSkin.Marble, (1, 50161f), (1, 21068f), (1, 10050f), (1, 4887f), (24, 1248f), (5, 1585f));
            yield return Drawn(LotSkin.Brass, (32, 53792f), (142, 399f), (142, 398f), (36, 106f), (3, 0f), (16, 8409f), (8, 8152f));

            static TestCaseData Drawn(LotSkin skin, params (int Shapes, float Area)[] tones) => new(skin, tones);
        }

        [Test]
        public void Every_shape_lies_on_the_slab([ValueSource(nameof(Patterned))] LotSkin skin, [ValueSource(nameof(PlaceNames))] string where)
        {
            Rect slab = Places[where].Slab;
            var room = Rect.MinMaxRect(slab.xMin - Slack, slab.yMin - Slack, slab.xMax + Slack, slab.yMax + Slack);

            IEnumerable<Vector2> corners = Pattern(skin, Places[where]).Layers.SelectMany(CornersOf);

            Assert.That(corners.Where(corner => !room.Contains(corner)), Is.Empty, "the corners past the slab's edge");
        }

        /// <summary>A shape with no mesh would be left to Painter2D, whose fills let single pixels of the ground through (Q178).</summary>
        [Test]
        public void Every_shape_has_a_mesh([ValueSource(nameof(Patterned))] LotSkin skin, [ValueSource(nameof(PlaceNames))] string where)
        {
            var mesh = new FillMesh();
            var without = new List<string>();
            foreach (PatternLayer layer in Pattern(skin, Places[where]).Layers)
            {
                switch (layer)
                {
                    case PatternLayer.Polygons polygons:
                        without.AddRange(polygons.Shapes.Where(shape => !mesh.Build(shape, shape.Length, Vector2.zero, Color.white)).Select(shape => layer.Tone + ": " + shape[0]));
                        break;
                    case PatternLayer.Ribbons ribbons:
                        without.AddRange(ribbons.Outlines.Where(ribbon => !mesh.BuildRibbon(ribbon, Vector2.zero, Color.white)).Select(ribbon => layer.Tone + ": " + ribbon[0]));
                        break;
                }
            }

            Assert.That(without, Is.Empty, "the shapes left to Painter2D, by their tone and first corner");
        }

        [Test]
        public void A_pattern_is_the_same_every_time_it_is_worked_out([ValueSource(nameof(Patterned))] LotSkin skin)
        {
            Assert.That(Pattern(skin, OnThePhone).Layers.SelectMany(CornersOf), Is.EqualTo(Pattern(skin, OnThePhone).Layers.SelectMany(CornersOf)));
        }

        /// <summary>The areas may stray a twentieth: the game reads the marble at fewer places than the drawing does, and its two pale bands lose the most.</summary>
        [TestCaseSource(nameof(TheDrawing))]
        public void Each_tone_has_the_drawing_s_shapes_and_covers_as_much(LotSkin skin, (int Shapes, float Area)[] drawn)
        {
            IReadOnlyList<PatternLayer> layers = Pattern(skin, OnThePhone).Layers;

            for (int tone = 0; tone < drawn.Length; tone++)
            {
                List<PatternLayer> ofTheTone = layers.Where(layer => layer.Tone == tone).ToList();
                Assert.That(ofTheTone.Sum(ShapesIn), Is.EqualTo(drawn[tone].Shapes), "the shapes of tone " + tone);
                Assert.That(ofTheTone.Sum(AreaOf), Is.EqualTo(drawn[tone].Area).Within(Mathf.Max(1f, drawn[tone].Area / 20f)), "the area of tone " + tone);
            }

            Assert.That(layers.Select(layer => layer.Tone).Max(), Is.EqualTo(drawn.Length - 1), "the last tone");
        }

        /// <summary>Thinner than a pixel, they would only grey the ground.</summary>
        [Test]
        public void The_smallest_marks_are_left_out_where_the_cells_are_small()
        {
            var cells = new LotCells(across: 5, down: 4);
            PatternPlace small = PatternPlace.OnASlab(19.9f, cells, 4f);
            PatternPlace large = PatternPlace.OnASlab(20f, cells, 4f);

            Assert.That(TonesOf(LotSkin.Timber, large).Except(TonesOf(LotSkin.Timber, small)), Is.EqualTo(new[] { 7, 8, 9, 10 }), "TIMBER's grain, knots and nails");
            Assert.That(TonesOf(LotSkin.Brass, large).Except(TonesOf(LotSkin.Brass, small)), Is.EqualTo(new[] { 1, 2, 3 }), "the chips in the stone of BRASS");
            Assert.That(TonesOf(LotSkin.Cobble, large).Except(TonesOf(LotSkin.Cobble, small)), Is.EqualTo(new[] { 5, 6 }), "the sides and the light edges of COBBLE's stones");
            Assert.That(TonesOf(LotSkin.Marble, small), Is.EqualTo(TonesOf(LotSkin.Marble, large)), "the tones of MARBLE, whose veins stay wide enough");
        }

        [Test]
        public void A_ground_of_one_flat_tone_has_no_pattern([ValueSource(nameof(Plain))] LotSkin skin)
        {
            Assert.That(GroundPatterns.Of(skin, OnThePhone).Layers, Is.Empty);
        }

        [Test]
        public void Every_ground_there_is_has_a_pattern_or_is_known_to_have_none()
        {
            Assert.That(Plain.Concat(Patterned), Is.EquivalentTo(Enum.GetValues(typeof(LotSkin))));
        }

        /// <summary>A pattern is worked out once for a level's slab, the veil over it and the page drawn again, and not kept for ever.</summary>
        [Test]
        public void The_last_few_patterns_asked_for_are_kept()
        {
            GroundPattern first = GroundPatterns.Of(LotSkin.Brass, OnThePhone);
            GroundPattern again = GroundPatterns.Of(LotSkin.Brass, OnThePhone);
            for (int other = 1; other < GroundPatterns.MostKept; other++)
            {
                GroundPatterns.Of(LotSkin.Brass, PatternPlace.OnASlab(12f + other, new LotCells(across: 5, down: 4), 3f));
            }

            GroundPattern besideTheOthers = GroundPatterns.Of(LotSkin.Brass, OnThePhone);
            for (int other = 0; other < GroundPatterns.MostKept; other++)
            {
                GroundPatterns.Of(LotSkin.Brass, PatternPlace.OnASlab(12f + other, new LotCells(across: 5, down: 5), 3f));
            }

            Assert.That(again, Is.SameAs(first), "the pattern asked for twice");
            Assert.That(besideTheOthers, Is.SameAs(first), "the pattern asked for again after as many others as there is room for beside it");
            Assert.That(GroundPatterns.Of(LotSkin.Brass, OnThePhone), Is.Not.SameAs(first), "the pattern asked for again after one more");
        }

        /// <summary>Worked out afresh, past what is kept.</summary>
        private static GroundPattern Pattern(LotSkin skin, PatternPlace place) => skin switch
        {
            LotSkin.Cobble => CobblePattern.On(place),
            LotSkin.Timber => TimberPattern.On(place),
            LotSkin.Marble => MarblePattern.On(place),
            LotSkin.Brass => BrassPattern.On(place),
            _ => throw new ArgumentOutOfRangeException(nameof(skin), skin, "The ground has no pattern."),
        };

        private static IEnumerable<int> TonesOf(LotSkin skin, PatternPlace place) =>
            Pattern(skin, place).Layers.Where(layer => ShapesIn(layer) > 0).Select(layer => layer.Tone).Distinct().OrderBy(tone => tone);

        private static IEnumerable<Vector2> CornersOf(PatternLayer layer) => layer switch
        {
            PatternLayer.Polygons polygons => polygons.Shapes.SelectMany(shape => shape),
            PatternLayer.Ribbons ribbons => ribbons.Outlines.SelectMany(ribbon => ribbon),
            PatternLayer.Area area => area.Corners,
            PatternLayer.Lines lines => lines.Runs.SelectMany(run => run),
            _ => throw new ArgumentOutOfRangeException(nameof(layer), "The test knows no such layer."),
        };

        private static int ShapesIn(PatternLayer layer) => layer switch
        {
            PatternLayer.Polygons polygons => polygons.Shapes.Count,
            PatternLayer.Ribbons ribbons => ribbons.Outlines.Count,
            PatternLayer.Area => 1,
            PatternLayer.Lines lines => lines.Runs.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), "The test knows no such layer."),
        };

        /// <summary>What a layer's shapes cover, lines aside: a thin line's area is its width's.</summary>
        private static float AreaOf(PatternLayer layer) => layer switch
        {
            PatternLayer.Polygons polygons => polygons.Shapes.Sum(shape => Mathf.Abs(Shapes.SignedArea(shape, shape.Length))),
            PatternLayer.Ribbons ribbons => ribbons.Outlines.Sum(ribbon => Mathf.Abs(Shapes.SignedArea(ribbon, ribbon.Length))),
            PatternLayer.Area area => area.Outlines.Sum(outline => Shapes.SignedArea(outline, outline.Length)),
            _ => 0f,
        };
    }
}
