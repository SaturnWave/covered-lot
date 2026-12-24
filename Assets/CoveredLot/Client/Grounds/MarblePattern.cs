using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The ground for 100 days: a slab of polished dark green marble (docs/design-q198/pick/grounds.js, "marble"). It has darker
    /// and lighter clouds, broad pale bands, and three sets of veins: a few long ones along the bands, finer ones beside them,
    /// and thin ones across. A vein swells and runs out, and none is a straight crack.
    /// </summary>
    internal static class MarblePattern
    {
        /// <summary>The tones, from the clouds to the brightest veins.</summary>
        private const int DarkCloudTone = 0;
        private const int LightCloudTone = 1;
        private const int WideBandTone = 2;
        private const int NarrowBandTone = 3;
        private const int FineVeinTone = 4;
        private const int VeinTone = 5;

        /// <summary>The way the veins run, down to the right, in radians from level.</summary>
        private const double Flow = 0.8;

        /// <summary>The stone is read this many times along a cell: more would show no difference, and take longer to work out.</summary>
        private const float ReadsInACell = 10f;

        /// <summary>The size of a cell under which the veins stay as wide as they are at it, so that they are still seen.</summary>
        private const double LeastCellForVeins = 20.0;

        /// <summary>A vein of fewer points than this, less than three quarters of a cell long, is a speck.</summary>
        private const int FewestPoints = 7;

        public static GroundPattern On(PatternPlace place) => new Stone(place).Cut();

        /// <summary>The stone itself: a number for each of its features at any place on it, told in cells, so that it is the same at every size.</summary>
        private sealed class Stone
        {
            private readonly PatternPlace _place;
            private readonly Func<Vector2, double> _cloud = Streaks(StoneNoise.Layers(1140, 0.8), along: 0.224, across: 0.644);
            private readonly Func<Vector2, double> _swell = Streaks(new StoneNoise(88).At, along: 0.42, across: 0.7);
            private readonly Func<Vector2, double> _fineSwell = Streaks(new StoneNoise(110).At, along: 0.5, across: 0.8);
            private readonly Func<Vector2, double> _veins = Veins(StoneNoise.Layers(1110, 1.0), Flow, apart: 2.5, bend: 2.3);
            private readonly Func<Vector2, double> _fineVeins = Veins(StoneNoise.Layers(1120, 0.6), Flow + 0.1, apart: 1.15, bend: 2.6);
            private readonly Func<Vector2, double> _crossVeins = Veins(StoneNoise.Layers(1130, 0.7), Flow - 0.95, apart: 2.1, bend: 2.2);

            public Stone(PatternPlace place) => _place = place;

            public GroundPattern Cut()
            {
                double wider = Math.Max(1.0, LeastCellForVeins / _place.Cell);
                SlabField cloud = Read(_cloud);
                SlabField veins = Read(_veins);
                SlabField bandWidth = Read(at => 0.09 + (2.0 * Math.Max(0.0, _swell(at + new Vector2(14f, 0f)) - 0.5)));
                var fine = new List<Vector2[]>();
                var main = new List<Vector2[]>();
                AddVeins(Read(_crossVeins), at => wider * 0.07 * (_fineSwell(at + new Vector2(18f, 0f)) - 0.62), fine);
                AddVeins(Read(_fineVeins), at => wider * 0.06 * (_fineSwell(at) - 0.45), fine);
                AddVeins(veins, at => wider * 0.075 * (_swell(at) - 0.25), main);
                return new GroundPattern(
                    cloud.Select(value => value - 0.45).Inside(DarkCloudTone),
                    cloud.Select(value => 0.56 - value).Inside(LightCloudTone),
                    BandRound(veins, bandWidth, 0.62).Inside(WideBandTone),
                    BandRound(veins, bandWidth, 0.3).Inside(NarrowBandTone),
                    new PatternLayer.Ribbons(FineVeinTone, fine),
                    new PatternLayer.Ribbons(VeinTone, main));
            }

            /// <summary>Noise drawn out along the veins' way, a number between 0 and 1.</summary>
            private static Func<Vector2, double> Streaks(Func<double, double, double> noise, double along, double across)
            {
                var flow = new Way(Flow);
                return at => noise((flow.Along(at) * along) + 31.0, (flow.Across(at) * across) + 17.0);
            }

            /// <summary>A set of veins, one to so many cells, bent by the noise: 0 along each vein, up to 1 and down to -1 between two of them.</summary>
            private static Func<Vector2, double> Veins(Func<double, double, double> noise, double angle, double apart, double bend)
            {
                var way = new Way(angle);
                return at =>
                {
                    double across = way.Across(at);
                    double bent = noise((way.Along(at) * 0.2) + 31.0, (across * 0.42) + 17.0) - 0.5;
                    return Math.Sin(Math.PI * ((across / apart) + (bend * bent)));
                };
            }

            /// <summary>The pale stone round a vein: here almost nothing, there half a cell wide.</summary>
            private static SlabField BandRound(SlabField veins, SlabField width, double share) =>
                SlabField.Of(veins, width, (vein, wide) => Math.Abs(vein) - (share * wide));

            private SlabField Read(Func<Vector2, double> feature) =>
                SlabField.Read(_place.Slab, _place.Cell / ReadsInACell, at => feature(at / _place.Cell));

            /// <summary>
            /// Adds a set's veins: along each a ribbon as wide, in cells, as the width there says, and none where that is 0 or
            /// less. Where an outline only follows the slab's own edge there is no vein.
            /// </summary>
            private void AddVeins(SlabField set, Func<Vector2, double> widthAt, List<Vector2[]> into)
            {
                foreach (Vector2[] outline in set.Outlines())
                {
                    var vein = new List<Vector2>();
                    var halves = new List<float>();
                    for (int index = 0; index <= outline.Length; index++)
                    {
                        Vector2 point = outline[index % outline.Length];
                        float half = (float)widthAt(point / _place.Cell) * _place.Cell / 2f;
                        bool runsOut = !(half > 0f);
                        if (!runsOut)
                        {
                            vein.Add(point);
                            halves.Add(half);
                        }

                        bool isOnTheEdge = IsOnTheEdge(point);
                        if (runsOut || isOnTheEdge || index == outline.Length)
                        {
                            AddRibbon(vein, halves, into);
                            vein.Clear();
                            halves.Clear();
                            if (isOnTheEdge && !runsOut)
                            {
                                vein.Add(point);
                                halves.Add(half);
                            }
                        }
                    }
                }
            }

            private bool IsOnTheEdge(Vector2 point)
            {
                Rect slab = _place.Slab;
                return point.x <= slab.xMin || point.x >= slab.xMax || point.y <= slab.yMin || point.y >= slab.yMax;
            }

            /// <summary>A ribbon along the points, as far to either side of each as its half says and the slab goes.</summary>
            private void AddRibbon(List<Vector2> points, List<float> halves, List<Vector2[]> into)
            {
                int count = points.Count;
                if (count < FewestPoints)
                {
                    return;
                }

                var ribbon = new Vector2[2 * count];
                for (int index = 0; index < count; index++)
                {
                    Vector2 way = (points[Math.Min(count - 1, index + 1)] - points[Math.Max(0, index - 1)]).normalized;
                    Vector2 aside = new Vector2(-way.y, way.x) * halves[index];
                    ribbon[index] = OnTheSlab(points[index], aside);
                    ribbon[ribbon.Length - 1 - index] = OnTheSlab(points[index], -aside);
                }

                into.Add(ribbon);
            }

            /// <summary>The place that far aside from a point of the slab, or where the way there leaves the slab.</summary>
            private Vector2 OnTheSlab(Vector2 point, Vector2 aside)
            {
                Rect slab = _place.Slab;
                float share = Mathf.Min(ShareOnTheSlab(point.x, aside.x, slab.xMin, slab.xMax), ShareOnTheSlab(point.y, aside.y, slab.yMin, slab.yMax));
                return point + (aside * share);
            }

            /// <summary>How much of a step from a number between two others stays between them.</summary>
            private static float ShareOnTheSlab(float from, float step, float least, float most)
            {
                float room = step < 0f ? from - least : most - from;
                return Mathf.Abs(step) > room ? room / Mathf.Abs(step) : 1f;
            }

            /// <summary>A way across the stone, which the clouds and the veins follow.</summary>
            private readonly struct Way
            {
                private readonly double _cos;
                private readonly double _sin;

                /// <param name="angle">In radians from level.</param>
                public Way(double angle)
                {
                    _cos = Math.Cos(angle);
                    _sin = Math.Sin(angle);
                }

                /// <summary>How far along the way a place lies.</summary>
                public double Along(Vector2 at) => (at.x * _cos) + (at.y * _sin);

                /// <summary>How far across the way a place lies.</summary>
                public double Across(Vector2 at) => (at.y * _cos) - (at.x * _sin);
            }
        }
    }
}
