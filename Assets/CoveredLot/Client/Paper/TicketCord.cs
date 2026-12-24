using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>Which strand of a ticket's cord a figure draws. Closed set.</summary>
    internal enum CordStrand
    {
        /// <summary>The one that comes out of the hole at the paper's back.</summary>
        BehindThePaper,

        /// <summary>The one that goes into the hole, over the ring round it.</summary>
        OverThePaper,
    }

    /// <summary>
    /// The cord a season ticket hangs by (docs/design-q198/pick/stats.html, "cord"): the tarp's rope, through a ring pressed
    /// into the paper. Both its strands leave the window at its top. The paper lies between the two, so each is a figure of its
    /// own, in the same place. The figure's box is the ring's, and as large as the sheet makes it, so large is the whole cord.
    /// </summary>
    internal sealed class TicketCord : VisualElement
    {
        /// <summary>The design's own measures: the ring, its hole and the dark in it, and how far each lies raised or sunk.</summary>
        private const float RingRadius = 14.5f;
        private const float HoleRadius = 9f;
        private const float DarkRadius = 8.6f;
        private const float RingDepth = 1.6f;

        /// <summary>How thick the rope is against that of the league's tags.</summary>
        private const float RopeSize = 0.9f;

        /// <summary>
        /// The shade that the strand in front throws on the paper: its width, how far to the right it falls, and how far over
        /// the hole it begins.
        /// </summary>
        private const float ShadeWidth = 9f;
        private const float ShadeDrift = 1.2f;
        private const float ShadeStart = 8f;

        private readonly Ink _ink;
        private readonly CordStrand _strand;

        public TicketCord(Ink ink, CordStrand strand)
        {
            _ink = ink;
            _strand = strand;
            AddToClassList(StyleNames.StatsCord);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(layout.width > 0f))
            {
                return;
            }

            Painter2D painter = context.painter2D;
            Vector2 middle = layout.size / 2f;
            float unit = layout.width / (2f * RingRadius);
            var rope = new Rope(RopeSize * unit);
            switch (_strand)
            {
                case CordStrand.BehindThePaper:
                    var behind = new Strand(At(3f, -4f), At(14f, -34f), At(6f, -90f), At(14f, -190f));
                    rope.Draw(painter, behind, _ink.RopeLine, _ink.RopeBack, _ink.TarpSide);
                    break;
                case CordStrand.OverThePaper:
                    DrawRing(painter, middle, unit);
                    DrawShade(painter, middle, unit);
                    var over = new Strand(At(0f, 3f), At(-8f, -20f), At(8f, -70f), At(3f, -190f));
                    rope.Draw(painter, over, _ink.RopeLine, _ink.Tarp, _ink.RopeBack);
                    break;
                default:
                    throw new InvalidOperationException("The cord has no such strand.");
            }

            Vector2 At(float x, float y) => middle + (new Vector2(x, y) * unit);
        }

        private void DrawRing(Painter2D painter, Vector2 middle, float unit)
        {
            Vector2 down = new Vector2(0f, RingDepth) * unit;
            Shapes.FillCircle(painter, middle + down, RingRadius * unit, _ink.TarpSide);
            Shapes.FillCircle(painter, middle, RingRadius * unit, _ink.HoleRing);
            Shapes.FillCircle(painter, middle, HoleRadius * unit, _ink.TarpSide);
            Shapes.FillCircle(painter, middle + down, DarkRadius * unit, _ink.HoleDark);
        }

        /// <summary>The shade lies on the paper alone: from over the hole up to the paper's edge, where the ticket begins.</summary>
        private void DrawShade(Painter2D painter, Vector2 middle, float unit)
        {
            float width = ShadeWidth * unit;
            float left = middle.x + (ShadeDrift * unit) - (width / 2f);
            float edge = -layout.y;
            float foot = middle.y - (ShadeStart * unit);
            Shapes.FillRect(painter, left, edge, width, foot - edge, _ink.Shadow22);
        }
    }
}
