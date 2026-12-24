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
    /// A ground's pattern laid into a picture pixel by pixel (<see cref="PatternPicture"/>), as the veil over a lost lot has
    /// it: every pixel takes a layer's tone by the share of the pixel the layer covers, whatever the shape, and a picture made
    /// a few rows at a time is the one made at once.
    /// </summary>
    [HostileCulture]
    public sealed class PatternPictureTests
    {
        /// <summary>Black pixels under white shapes, so that a byte of the picture is the share it covers.</summary>
        private static readonly Vector2Int Pixels = new(10, 6);

        /// <summary>The box most of the shapes are.</summary>
        private static readonly Vector2[] ABox = Box(2.25f, 1.5f, 5.5f, 3f);

        /// <summary>One layer for each kind of shape, and the share of the pixel in a column and row that it covers.</summary>
        private static readonly Dictionary<string, (PatternLayer Layer, (int Column, int Row, float Share)[] Shares)> Covering = new()
        {
            ["a box"] = (Polygons(ABox), new[] { (3, 2, 1f), (2, 2, 0.75f), (5, 2, 0.5f), (3, 1, 0.5f), (2, 1, 0.375f), (1, 2, 0f), (6, 2, 0f), (3, 3, 0f), (3, 0, 0f) }),
            ["a box whose corners run the other way round"] = (Polygons(ABox.Reverse().ToArray()), new[] { (3, 2, 1f), (2, 1, 0.375f), (6, 2, 0f) }),
            ["a box twice, one on the other"] = (Polygons(ABox, ABox), new[] { (3, 2, 1f), (6, 2, 0f) }),
            ["two boxes side by side in one pixel"] = (Polygons(Box(1f, 1f, 1.5f, 2f), Box(1.5f, 1f, 2f, 2f)), new[] { (1, 1, 1f), (0, 1, 0f), (2, 1, 0f) }),
            ["a triangle"] = (
                Polygons(new[] { new Vector2(0f, 0f), new Vector2(4f, 4f), new Vector2(0f, 4f) }),
                new[] { (0, 0, 0.5f), (1, 1, 0.5f), (0, 1, 1f), (0, 3, 1f), (3, 3, 0.5f), (1, 0, 0f), (3, 2, 0f) }),
            ["a flat triangle over many columns"] = (
                Polygons(new[] { new Vector2(0f, 2f), new Vector2(8f, 2f), new Vector2(8f, 3f) }),
                new[] { (0, 2, 1f / 16f), (3, 2, 7f / 16f), (7, 2, 15f / 16f), (8, 2, 0f) }),
            ["a box past every edge of the picture"] = (Polygons(Box(-50f, -50f, 50f, 50f)), new[] { (0, 0, 1f), (9, 0, 1f), (0, 5, 1f), (9, 5, 1f) }),
            ["a box past the left edge"] = (Polygons(Box(-5f, 1f, 1.5f, 2f)), new[] { (0, 1, 1f), (1, 1, 0.5f), (2, 1, 0f) }),
            ["a ribbon"] = (new PatternLayer.Ribbons(0, new[] { ABox }), new[] { (3, 2, 1f), (2, 2, 0.75f) }),
            ["a line"] = (
                new PatternLayer.Lines(0, new[] { new[] { new Vector2(1f, 2.5f), new Vector2(6f, 2.5f) } }, width: 1f),
                new[] { (1, 2, 1f), (5, 2, 1f), (0, 2, 0f), (6, 2, 0f), (3, 1, 0f), (3, 3, 0f) }),
            ["an area with a hole"] = (
                new PatternLayer.Area(0, Array.Empty<Vector2>(), Array.Empty<int>(), new[] { Box(1f, 1f, 7f, 5f), Box(3f, 2f, 5f, 3.5f).Reverse().ToArray() }),
                new[] { (1, 1, 1f), (3, 2, 0f), (4, 2, 0f), (4, 3, 0.5f), (5, 2, 1f), (6, 4, 1f), (7, 2, 0f) }),
        };

        private static IEnumerable<string> ShapeNames => Covering.Keys;

        [Test]
        public void A_pixel_takes_the_tone_by_the_share_of_it_covered([ValueSource(nameof(ShapeNames))] string shape)
        {
            (PatternLayer layer, (int Column, int Row, float Share)[] shares) = Covering[shape];

            byte[] picture = Laid(new GroundPattern(layer), _ => Color.white, Whole(Pixels), Vector2.zero);

            foreach ((int column, int row, float share) in shares)
            {
                Assert.That(picture[Whole(Pixels).ByteOf(row, column)], Is.EqualTo(share * 255f).Within(1f), "column " + column + ", row " + row);
            }
        }

        [Test]
        public void The_layers_lie_one_on_the_other_in_their_own_tones()
        {
            var pattern = new GroundPattern(new PatternLayer.Polygons(1, new[] { Box(1f, 1f, 4f, 4f) }), new PatternLayer.Polygons(0, new[] { Box(3f, 1f, 6f, 4f) }));

            byte[] picture = Laid(pattern, tone => tone == 0 ? Color.red : Color.blue, Whole(Pixels), Vector2.zero);

            Assert.That(PixelAt(picture, 2, 2), Is.EqualTo(new Color32(0, 0, 255, 0)), "a pixel only the lower layer covers");
            Assert.That(PixelAt(picture, 3, 2), Is.EqualTo(new Color32(255, 0, 0, 0)), "a pixel both cover");
            Assert.That(PixelAt(picture, 0, 0), Is.EqualTo(new Color32(0, 0, 0, 0)), "a pixel none covers");
        }

        /// <summary>The picture may begin anywhere on the stage, its pixels may be of any size, and the pattern goes by the lot's first cell.</summary>
        [Test]
        public void The_pattern_lies_where_the_lot_s_first_cell_does()
        {
            var pattern = new GroundPattern(new PatternLayer.Polygons(0, new[] { Box(0f, 0f, 1f, 1f) }));
            var band = new PictureBand(new Vector2(10f, 20f), new Vector2(0.5f, 0.25f), Pixels, 0, Pixels.y);

            byte[] picture = Laid(pattern, _ => Color.white, band, new Vector2(11f, 20.5f));

            Assert.That(CoveredWhole(picture), Is.EqualTo(new[] { (2, 2), (3, 2), (2, 3), (3, 3), (2, 4), (3, 4), (2, 5), (3, 5) }), "the pixels under a unit's square, two across and four down");
        }

        [Test]
        public void A_picture_laid_a_few_rows_at_a_time_is_the_one_laid_at_once([Values(LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass)] LotSkin skin)
        {
            PatternPlace place = PatternPlace.OnASlab(26f, new LotCells(across: 5, down: 4), 4f);
            GroundPattern pattern = GroundPatterns.Of(skin, place);
            var pixels = new Vector2Int(210, 170);
            Color ToneOf(int tone) => new((tone + 1) / 12f, 1f - (tone / 12f), 0.5f);
            PictureBand Rows(int start, int end) => new(place.Slab.min, new Vector2(place.Slab.width / pixels.x, place.Slab.height / pixels.y), pixels, start, end);

            byte[] atOnce = Laid(pattern, ToneOf, Rows(0, pixels.y), Vector2.zero);
            var inBands = new byte[atOnce.Length];
            var picture = new PatternPicture();
            for (int start = 0; start < pixels.y; start += 7)
            {
                picture.Lay(inBands, Rows(start, Mathf.Min(pixels.y, start + 7)), pattern, ToneOf, Vector2.zero);
            }

            // Where a side begins in a band is worked out from the band's first row, so a share may differ in its last bit.
            int farthest = atOnce.Zip(inBands, (one, other) => Mathf.Abs(one - other)).Max();
            Assert.That(farthest, Is.LessThanOrEqualTo(1), "how far apart a byte of the two pictures is at most");
            Assert.That(atOnce.Any(value => value > 0), Is.True, "the premise: the picture shows something");
        }

        private static PatternLayer Polygons(params Vector2[][] shapes) => new PatternLayer.Polygons(0, shapes);

        private static Vector2[] Box(float left, float top, float right, float foot) =>
            new[] { new Vector2(left, top), new Vector2(right, top), new Vector2(right, foot), new Vector2(left, foot) };

        /// <summary>A picture of a unit to a pixel, from the pattern's own zero on.</summary>
        private static PictureBand Whole(Vector2Int pixels) => new(Vector2.zero, Vector2.one, pixels, 0, pixels.y);

        private static byte[] Laid(GroundPattern pattern, Func<int, Color> toneOf, PictureBand band, Vector2 corner)
        {
            var picture = new byte[band.Pixels.x * band.Pixels.y * 4];
            new PatternPicture().Lay(picture, band, pattern, toneOf, corner);
            return picture;
        }

        private static Color32 PixelAt(byte[] picture, int column, int row)
        {
            int at = Whole(Pixels).ByteOf(row, column);
            return new Color32(picture[at], picture[at + 1], picture[at + 2], picture[at + 3]);
        }

        /// <summary>The pixels that are white, row after row.</summary>
        private static IEnumerable<(int Column, int Row)> CoveredWhole(byte[] picture)
        {
            for (int row = 0; row < Pixels.y; row++)
            {
                for (int column = 0; column < Pixels.x; column++)
                {
                    if (PixelAt(picture, column, row).r == byte.MaxValue)
                    {
                        yield return (column, row);
                    }
                }
            }
        }
    }
}
