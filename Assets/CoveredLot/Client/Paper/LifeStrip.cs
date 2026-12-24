using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The strip of lives across the paper of the lives' card (docs/design-q198/pick/home.html, "strip"): a small ticket for
    /// each life a player can hold, joined at their tear lines and folded there, so that every second joint stands up off the
    /// paper and throws a longer shadow. The lives the player holds come first, white with a red heart. The others are dull,
    /// their hearts dashed as the game draws an empty place; while the player holds none, the first is the next to come, and its
    /// dashes are red. It is drawn in the drawing's measures, 328 units long, and scaled to its own width; its height gives the
    /// tickets theirs. It lies on the paper it is in, and its shadow ends where that does.
    /// </summary>
    internal sealed class LifeStrip : VisualElement
    {
        private const float Length = 328f;
        private const float TicketWidth = Length / LifeCounter.Most;

        /// <summary>How far under a joint that stands up one that lies on the paper is.</summary>
        private const float Fold = 5f;

        /// <summary>How far a ticket's edge shows below it.</summary>
        private const float Depth = 2.5f;

        /// <summary>How far a ticket's corners are cut: at a tear line, and at the strip's ends.</summary>
        private const float Notch = 4f;
        private const float EndCut = 8f;

        /// <summary>How far the shadow falls to the right and down, under a joint that lies on the paper and under one that stands up.</summary>
        private const float NearShadow = 3.5f;
        private const float FarShadow = 7f;

        /// <summary>A tear line begins and ends this far from the notches; its dashes are about so long, and the line so thick.</summary>
        private const float TearBeginsAfter = 3f;
        private const float TearEndsBefore = 2f;
        private const float TearDash = 4f;
        private const float TearThickness = 1.6f;

        /// <summary>How many of the strip's units one of the heart's square is, and how far its flattened curves may stray, in the strip's.</summary>
        private const float HeartScale = 2f;
        private const float HeartTolerance = 0.02f;

        /// <summary>A dashed heart has so many dashes, each this share of a dash with its gap; its line is thicker on the next life to come.</summary>
        private const int HeartDashes = 12;
        private const float DashShare = 0.6f;
        private const float NextLine = 1.7f * HeartScale;
        private const float SpentLine = 1.25f * HeartScale;

        /// <summary>The heart about its middle, in the strip's units, and in dashes.</summary>
        private static readonly Vector2[] Heart = Shapes.Contours(LifeHeart.Path, Vector2.one * (Icons.Side * HeartScale / -2f), HeartScale, HeartTolerance)[0];
        private static readonly List<Vector2[]> NextHeart = InDashes(NextLine);
        private static readonly List<Vector2[]> SpentHeart = InDashes(SpentLine);

        private readonly Ink _ink;
        private readonly int _held;
        private readonly Vector2[] _outline = new Vector2[8];

        /// <summary>How large the strip is drawn, and how high its tickets are in its own units, as the drawing under way has read them.</summary>
        private float _scale;
        private float _height;

        /// <param name="held">How many lives the player holds.</param>
        public LifeStrip(Ink ink, int held)
        {
            _ink = ink;
            _held = held;
            AddToClassList(StyleNames.LivesStrip);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(layout.width > 0f) || !(layout.height > 0f))
            {
                return;
            }

            _scale = layout.width / Length;
            _height = (layout.height / _scale) - Fold - Depth;
            DrawShadow(context);
            for (int ticket = 0; ticket < LifeCounter.Most; ticket++)
            {
                DrawTicket(context, ticket);
                DrawHeart(context, ticket);
            }

            DrawTears(context.painter2D);
        }

        /// <summary>Where the strip's upper edge is at a joint, counted from its left end: every second one stands up.</summary>
        private static float TopOf(int joint) => joint % 2 == 0 ? Fold : 0f;

        /// <summary>How far a ticket's upper edge falls over each unit along it, up to the joint that stands or down from it.</summary>
        private static float LeanOf(int ticket) => (TopOf(ticket + 1) - TopOf(ticket)) / TicketWidth;

        /// <summary>The strip's shadow on the paper it lies on, cut where the paper ends.</summary>
        private void DrawShadow(MeshGenerationContext context)
        {
            const int joints = LifeCounter.Most + 1;
            var shadow = new Vector2[2 * joints];
            for (int joint = 0; joint < joints; joint++)
            {
                float falls = joint % 2 == 0 ? NearShadow : FarShadow;
                float x = (joint * TicketWidth) + falls;
                shadow[joint] = new Vector2(x, Fold + falls) * _scale;
                shadow[shadow.Length - 1 - joint] = new Vector2(x, Fold + _height + Depth + falls) * _scale;
            }

            Vector2[] paper = CornersOfThePaper();
            Vector2[] onThePaper = Shapes.ClipToConvex(shadow, paper, paper.Length);
            if (onThePaper.Length > 2)
            {
                Shapes.FillPolygon(context, onThePaper, onThePaper.Length, Vector2.zero, _ink.Shadow25);
            }
        }

        /// <summary>The corners of the paper the strip lies on, which it is turned against, as the strip measures them.</summary>
        private Vector2[] CornersOfThePaper()
        {
            VisualElement paper = hierarchy.parent;
            float right = paper.layout.width;
            float foot = paper.layout.height;
            return new[]
            {
                paper.ChangeCoordinatesTo(this, Vector2.zero), paper.ChangeCoordinatesTo(this, new Vector2(right, 0f)),
                paper.ChangeCoordinatesTo(this, new Vector2(right, foot)), paper.ChangeCoordinatesTo(this, new Vector2(0f, foot)),
            };
        }

        private void DrawTicket(MeshGenerationContext context, int ticket)
        {
            bool isHeld = ticket < _held;
            bool isLit = ticket % 2 == 0;
            SetOutline(ticket, Depth);
            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, isHeld ? _ink.CreamBase : isLit ? _ink.TarpSide : _ink.SpentShadeSide);
            SetOutline(ticket, 0f);
            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, isHeld ? _ink.White : isLit ? _ink.SpentLight : _ink.SpentShade);
        }

        /// <summary>Writes a ticket's outline, clockwise from its left side's upper end, so far below its place.</summary>
        private void SetOutline(int ticket, float down)
        {
            float left = ticket == 0 ? EndCut : Notch;
            float right = ticket == LifeCounter.Most - 1 ? EndCut : Notch;
            _outline[0] = OnTicket(ticket, 0f, left + down);
            _outline[1] = OnTicket(ticket, left, down);
            _outline[2] = OnTicket(ticket, TicketWidth - right, down);
            _outline[3] = OnTicket(ticket, TicketWidth, right + down);
            _outline[4] = OnTicket(ticket, TicketWidth, _height - right + down);
            _outline[5] = OnTicket(ticket, TicketWidth - right, _height + down);
            _outline[6] = OnTicket(ticket, left, _height + down);
            _outline[7] = OnTicket(ticket, 0f, _height - left + down);
        }

        /// <summary>A place on a ticket, so far from its left side and from its upper edge there, where the strip draws it.</summary>
        private Vector2 OnTicket(int ticket, float x, float y) =>
            new Vector2((ticket * TicketWidth) + x, TopOf(ticket) + (LeanOf(ticket) * x) + y) * _scale;

        private void DrawHeart(MeshGenerationContext context, int ticket)
        {
            if (ticket < _held)
            {
                PrintOnTicket(context, ticket, Heart, _ink.Accent);
                return;
            }

            bool isNext = _held == 0 && ticket == 0;
            foreach (Vector2[] dash in isNext ? NextHeart : SpentHeart)
            {
                PrintOnTicket(context, ticket, dash, isNext ? _ink.Accent : _ink.RopeLine);
            }
        }

        /// <summary>Prints a part of the heart on the middle of a ticket, leaning as the ticket does.</summary>
        private void PrintOnTicket(MeshGenerationContext context, int ticket, Vector2[] part, Color colour)
        {
            var printed = new Vector2[part.Length];
            for (int point = 0; point < part.Length; point++)
            {
                printed[point] = OnTicket(ticket, (TicketWidth / 2f) + part[point].x, (_height / 2f) + part[point].y);
            }

            Shapes.FillPolygon(context, printed, printed.Length, Vector2.zero, colour);
        }

        /// <summary>The tear lines between the tickets, each of whole dashes with one at either end.</summary>
        private void DrawTears(Painter2D painter)
        {
            float length = _height - (2f * Notch) - TearBeginsAfter - TearEndsBefore;
            int dashes = Mathf.RoundToInt(((length / TearDash) + 1f) / 2f);
            float dash = length / ((2 * dashes) - 1) * _scale;
            painter.strokeColor = _ink.SpentTear;
            painter.lineWidth = TearThickness * _scale;
            painter.lineCap = LineCap.Butt;
            for (int joint = 1; joint < LifeCounter.Most; joint++)
            {
                Vector2 from = new Vector2(joint * TicketWidth, TopOf(joint) + Notch + TearBeginsAfter) * _scale;
                Shapes.StrokeDashedLine(painter, from, from + new Vector2(0f, length * _scale), dash, dash);
            }
        }

        /// <summary>The outlines of the heart's dashes with a line of this width: a whole number of them, so that the last gap ends where the first dash begins.</summary>
        private static List<Vector2[]> InDashes(float width)
        {
            float length = 0f;
            for (int point = 0; point < Heart.Length; point++)
            {
                length += Vector2.Distance(Heart[point], Heart[(point + 1) % Heart.Length]);
            }

            float dash = length / HeartDashes * DashShare;
            return Shapes.DashedOutlines(Heart, Heart.Length, Vector2.zero, width, dash, (length / HeartDashes) - dash);
        }
    }
}
