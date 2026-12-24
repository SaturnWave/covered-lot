using System;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The days that give a ground, on the stub that lies on it (docs/design-q198/pick/shop.html, "holes" and "paper"): a hole
    /// for every day solved, through which the ground shows in the paper's shadow, and a dashed ring for each still to come.
    /// The sheet gives its width and the holes' measures; they grow and shrink with it. More than thirty stand smaller in the
    /// room of thirty: their holes show the ground's one flat tone, and those to come are printed dots.
    /// </summary>
    internal sealed class DayHoles : VisualElement
    {
        /// <summary>The most holes that have the sheet's own measures.</summary>
        internal const int Thirty = 30;

        /// <summary>How far the paper's edge shows at the top of a hole, and of one among many.</summary>
        private const float EdgeDepth = 2f;
        private const float SmallEdgeDepth = 1.3f;

        /// <summary>How far inside a hole's edge the ground's pattern ends, in units, so that the edge is the one smooth circle under it.</summary>
        private const float ClearOfTheEdge = 0.3f;

        private static readonly CustomStyleProperty<float> InARowProperty = new("--cl-in-a-row");
        private static readonly CustomStyleProperty<float> HoleProperty = new("--cl-hole-width");
        private static readonly CustomStyleProperty<float> BetweenProperty = new("--cl-between");
        private static readonly CustomStyleProperty<float> BetweenRowsProperty = new("--cl-between-rows");

        /// <summary>How much higher than thirty holes many may stand.</summary>
        private static readonly CustomStyleProperty<float> RoomProperty = new("--cl-room-for-many");

        private readonly Ink _ink;
        private readonly Yard _yard;
        private readonly int _solved;
        private readonly int _all;
        private readonly Crescent _edge = new();

        /// <summary>The sheet's measures for thirty holes at most; None until they are read.</summary>
        private Option<HoleGrid> _sheets;
        private float _roomForMany;
        private Color _shadow = Color.clear;

        /// <param name="yard">The ground the stub lies on.</param>
        /// <param name="solved">How many days are solved, of <paramref name="all"/>.</param>
        public DayHoles(Ink ink, Yard yard, int solved, int all)
        {
            _ink = ink;
            _yard = yard;
            _solved = solved;
            _all = all;
            AddToClassList(StyleNames.GroundHoles);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                ReadStyle(resolved.customStyle);
                TakeHeight();
            });
            RegisterCallback<GeometryChangedEvent>(_ => TakeHeight());
            RegisterCallback<AttachToPanelEvent>(_ => FollowTheGround());
        }

        private bool AreMany => _all > Thirty;

        /// <summary>Where the holes lie in the width the element has; None before its first layout.</summary>
        private Option<HoleGrid> Grid
        {
            get
            {
                if (!(layout.width > 0f) || !_sheets.TryGet(out HoleGrid sheets))
                {
                    return Option.None<HoleGrid>();
                }

                HoleGrid grid = sheets.Scaled(layout.width / sheets.Width);
                return Option.Some(AreMany ? HoleGrid.OfMany(_all, grid.Width, _roomForMany * grid.Height) : grid);
            }
        }

        /// <summary>Has the holes drawn again whenever the paper comes to lie elsewhere on the ground: with the ground, or with anything that holds them on it.</summary>
        private void FollowTheGround()
        {
            _yard.FollowTheGround(DrawAnew);
            for (VisualElement? holder = parent; holder is not null && holder != _yard; holder = holder.parent)
            {
                holder.RegisterCallback<GeometryChangedEvent>(DrawAnew);
            }
        }

        private void DrawAnew(GeometryChangedEvent changed) => MarkDirtyRepaint();

        private void ReadStyle(ICustomStyle style)
        {
            bool isWhole = style.TryGetValue(InARowProperty, out float inARow);
            isWhole &= style.TryGetValue(HoleProperty, out float hole);
            isWhole &= style.TryGetValue(BetweenProperty, out float between);
            isWhole &= style.TryGetValue(BetweenRowsProperty, out float betweenRows);
            isWhole &= style.TryGetValue(RoomProperty, out _roomForMany);
            _shadow = style.TryGetValue(TicketPaper.ShadowProperty, out Color shadow) ? shadow : _ink.Shadow50;
            _sheets = isWhole
                ? Option.Some(new HoleGrid(Mathf.Min(_all, Thirty), Mathf.RoundToInt(inARow), hole, between, betweenRows))
                : Option.None<HoleGrid>();
        }

        private void TakeHeight()
        {
            if (Grid.TryGet(out HoleGrid grid))
            {
                style.height = grid.Height;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !Grid.TryGet(out HoleGrid grid))
            {
                return;
            }

            Vector2[] solved = Enumerable.Range(0, _solved).Select(grid.MiddleOf).ToArray();
            Vector2[] toCome = Enumerable.Range(_solved, _all - _solved).Select(grid.MiddleOf).ToArray();
            float radius = grid.Hole / 2f;
            if (AreMany)
            {
                DrawMany(context.painter2D, solved, toCome, radius);
                return;
            }

            DrawPunched(context, solved, radius);
            foreach (Vector2 middle in toCome)
            {
                DashedRing.Draw(context.painter2D, middle, radius, _ink.TicketDash);
            }
        }

        /// <summary>The ground in each hole, its pattern, the paper's shadow on it, and the paper's edge along the hole's top.</summary>
        private void DrawPunched(MeshGenerationContext context, Vector2[] middles, float radius)
        {
            if (middles.Length == 0)
            {
                return;
            }

            GroundInk ground = _yard.Ground;
            FillCircles(context.painter2D, middles, radius, ground.Top);
            if (_yard.Laid.TryGet(out LaidGround laid))
            {
                GroundPattern pattern = GroundPatterns.Of(ground.Skin, laid.Place);
                PatternPainter.Draw(context, ground, PatternThroughHoles.Of(pattern, middles, radius - ClearOfTheEdge, LiesOn(laid)), Vector2.zero);
            }

            HoleShade.Draw(context, middles, radius, PaperCut.OnAGround, _shadow);
            foreach (Vector2 middle in middles)
            {
                _edge.Fill(context, middle, radius, EdgeDepth, _ink.PaperSide);
            }
        }

        /// <summary>
        /// Small holes: the paper's edge in each, on it the ground's one tone and the shadow, a little lower and less wide by as
        /// much, so that the edge shows along the top alone; and the dots of those to come.
        /// </summary>
        private void DrawMany(Painter2D painter, Vector2[] solved, Vector2[] toCome, float radius)
        {
            const float half = SmallEdgeDepth / 2f;
            Vector2[] lower = Array.ConvertAll(solved, middle => middle + new Vector2(0f, half));
            FillCircles(painter, solved, radius, _ink.PaperSide);
            FillCircles(painter, lower, radius - half, _yard.Ground.Flat);
            FillCircles(painter, lower, radius - half, _shadow);
            FillCircles(painter, toCome, radius, _ink.DayToCome);
        }

        private static void FillCircles(Painter2D painter, Vector2[] middles, float radius, Color colour)
        {
            if (middles.Length == 0)
            {
                return;
            }

            painter.fillColor = colour;
            painter.BeginPath();
            foreach (Vector2 middle in middles)
            {
                Shapes.Circle(painter, middle, radius);
            }

            painter.Fill();
        }

        private PaperOnGround LiesOn(LaidGround laid)
        {
            Vector2 origin = this.ChangeCoordinatesTo(_yard, Vector2.zero);
            Vector2 along = this.ChangeCoordinatesTo(_yard, Vector2.right) - origin;
            return new PaperOnGround(origin - laid.Corner, along.normalized);
        }
    }
}
