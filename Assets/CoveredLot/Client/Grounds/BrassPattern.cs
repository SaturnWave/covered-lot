using System.Linq;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The ground for a year of days: black stone inlaid with brass (docs/design-q198/pick/grounds.js, "brass"). A star lies in the
    /// middle of the lot, so that it comes to light as the lot empties, and a strip runs round the slab, which shows while the
    /// lot is full. The star's four long points and the eight marks between its rings are the year's twelve months.
    /// </summary>
    internal static class BrassPattern
    {
        /// <summary>The tones: the stone's lighter cells, its chips, and the brass, dull, lit and in the shade.</summary>
        private const int LightStoneTone = 0;
        private const int PaleChipTone = 1;
        private const int DarkChipTone = 2;
        private const int BrassChipTone = 3;
        private const int DullTone = 4;
        private const int LitTone = 5;
        private const int ShadedTone = 6;

        private const int ChipsSeed = 365;
        private const int ChipsInACell = 5;

        /// <summary>Of so many chips one is brass.</summary>
        private const int ChipsToABrassOne = 9;

        /// <summary>A ring is drawn as this many straight sides, too short to tell from a curve.</summary>
        private const int SidesOfARing = 120;

        private const int Points = 8;
        private const int Months = 12;

        /// <summary>The least widths of the lines, in units: the strip, the outer ring and the inner one.</summary>
        private const float LeastStrip = 0.8f;
        private const float LeastOuterRing = 0.8f;
        private const float LeastInnerRing = 0.5f;

        public static GroundPattern On(PatternPlace place)
        {
            var light = new SlabPolygons(place.Slab);
            for (int row = 0; row < place.Cells.Down; row++)
            {
                for (int column = 1 - (row % 2); column < place.Cells.Across; column += 2)
                {
                    light.Add(new Rect(column * place.Cell, row * place.Cell, place.Cell, place.Cell));
                }
            }

            SlabPolygons[] chips = ChipsIn(place);
            var middle = new Vector2(place.Across, place.Down) / 2f;
            float radius = 0.47f * Mathf.Min(place.Across, place.Down);
            return new GroundPattern(
                light.In(LightStoneTone),
                chips[0].In(PaleChipTone), chips[1].In(DarkChipTone), chips[2].In(BrassChipTone),
                PatternLayer.Lines.Round(DullTone, StripRound(place), Mathf.Max(LeastStrip, 0.045f * place.Cell)),
                PatternLayer.Lines.Round(DullTone, RingRound(middle, 0.75f * radius), Mathf.Max(LeastOuterRing, 0.055f * place.Cell)),
                PatternLayer.Lines.Round(DullTone, RingRound(middle, 0.66f * radius), Mathf.Max(LeastInnerRing, 0.02f * place.Cell)),
                MarksBetweenTheRings(place, middle, radius).In(LitTone),
                HalvesOfTheStar(place, middle, radius, side: -1f).In(LitTone),
                HalvesOfTheStar(place, middle, radius, side: 1f).In(ShadedTone));
        }

        /// <summary>Chips in the stone under the lot: pale and dark by turns, and here and there one of brass. None where they would be too small to see.</summary>
        private static SlabPolygons[] ChipsIn(PatternPlace place)
        {
            var lot = new Rect(0f, 0f, place.Across, place.Down);
            SlabPolygons[] chips = { new(lot), new(lot), new(lot) };
            if (!place.ShowsTheSmallest)
            {
                return chips;
            }

            var dice = new SeededDice(ChipsSeed);
            int count = ChipsInACell * place.Cells.Across * place.Cells.Down;
            for (int index = 0; index < count; index++)
            {
                var middle = new Vector2(place.Across * dice.Roll(), place.Down * dice.Roll());
                float size = place.Cell * (0.02f + (0.035f * dice.Roll()));
                float turn = 2f * Mathf.PI * dice.Roll();
                chips[index % ChipsToABrassOne == 0 ? 2 : index % 2].Add(new[]
                {
                    middle + On(turn, size), middle + On(turn + 1.9f, size), middle + On(turn + 3.9f, 0.8f * size),
                });
            }

            return chips;
        }

        /// <summary>The strip's line: a tenth of a cell in from the slab's edge, its corners cut, but not into the lot's dashes.</summary>
        private static Vector2[] StripRound(PatternPlace place)
        {
            float inset = 0.1f * place.Cell;
            var corners = new Vector2[8];
            Shapes.Octagon(corners, place.Slab.x + inset, place.Slab.y + inset, place.Slab.width - (2f * inset), place.Slab.height - (2f * inset), 0.16f * place.Cell);
            return corners;
        }

        private static Vector2[] RingRound(Vector2 middle, float radius) =>
            Enumerable.Range(0, SidesOfARing).Select(side => middle + On(side * 2f * Mathf.PI / SidesOfARing, radius)).ToArray();

        /// <summary>A small lozenge for each month that no long point of the star stands for.</summary>
        private static SlabPolygons MarksBetweenTheRings(PatternPlace place, Vector2 middle, float radius)
        {
            var marks = new SlabPolygons(place.Slab);
            float half = 0.026f * radius;
            for (int month = 0; month < Months; month++)
            {
                if (month % 3 != 0)
                {
                    Vector2 at = middle + On(month * 2f * Mathf.PI / Months, 0.705f * radius);
                    marks.Add(new[] { at + new Vector2(0f, -half), at + new Vector2(half, 0f), at + new Vector2(0f, half), at + new Vector2(-half, 0f) });
                }
            }

            return marks;
        }

        /// <summary>One half of each point of the star, long and short by turns: the one before its middle (-1) or after it (1), clockwise.</summary>
        private static SlabPolygons HalvesOfTheStar(PatternPlace place, Vector2 middle, float radius, float side)
        {
            var halves = new SlabPolygons(place.Slab);
            for (int point = 0; point < Points; point++)
            {
                float way = point * 2f * Mathf.PI / Points;
                Vector2 tip = middle + On(way, point % 2 == 0 ? radius : 0.66f * radius);
                Vector2 between = middle + On(way + (side * Mathf.PI / Points), 0.27f * radius);
                halves.Add(new[] { middle, between, tip });
            }

            return halves;
        }

        /// <summary>The step this far in this direction, in radians clockwise from the right.</summary>
        private static Vector2 On(float way, float far) => new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * far;
    }
}
