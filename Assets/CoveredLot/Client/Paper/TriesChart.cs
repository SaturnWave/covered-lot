using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Everyone's first tries at the day's lot (docs/design-q198/pick/daily.html): a bar printed in ink for each number of
    /// bays a win had in use, and, apart from them, one for the tries that did not solve the lot. The player's own bar is a
    /// piece of the game standing on the paper: red when their try solved the lot, with YOU over its count, and still under
    /// its tarp when it did not, with YOU on the tarp's tag. Par's flag stands after par's bar, as it does in the bays, and
    /// flies back over it when the next bar is the player's.
    /// </summary>
    public sealed class TriesChart : VisualElement
    {
        /// <summary>A pair's width, nose and mark on the stage's cell of 50, which a bar's piece is made at and scaled from.</summary>
        private const float StageWidth = 43f;
        private const float StageNose = 13f;
        private const float StageMark = 8f;

        /// <summary>The largest part of a short piece's length that its mark takes.</summary>
        private const float MarkInShortPiece = 0.19f;

        private readonly Ink _ink;
        private readonly Measures _measures;

        public TriesChart(Ink ink, EveryonePicture.Figures figures, TicketForm form)
        {
            _ink = ink;
            _measures = Measures.Of(form);
            AddToClassList(StyleNames.Tries);
            pickingMode = PickingMode.Ignore;
            foreach (DailyBar bar in figures.Wins)
            {
                VisualElement column = WinsBar(bar, figures.You);
                if (bar.IsPar)
                {
                    column.Add(FlagOf(figures));
                }

                Add(column);
            }

            Add(UnsolvedBar(figures.Unsolved, figures.You));
        }

        /// <summary>A bar of wins: YOU when it holds the player's, its count, its body and its number of bays.</summary>
        private VisualElement WinsBar(DailyBar bar, string you)
        {
            VisualElement column = Classed.Element(StyleNames.TriesBar, PickingMode.Ignore);
            if (bar.IsYours)
            {
                column.AddToClassList(StyleNames.TriesYours);
                column.Add(Print(StyleNames.TriesYou, you));
            }

            column.Add(Print(StyleNames.TriesCount, bar.Players));
            column.Add(BodyOf(bar, HeightOf(bar), Option.Some(Swatch.Red)));
            column.Add(Print(StyleNames.TriesLabel, bar.Label));
            return column;
        }

        /// <summary>Par's flag: as high as the design has it over the fullest bar, or higher where the bar it flies over would have its count behind it.</summary>
        private PaperFlag FlagOf(EveryonePicture.Figures figures)
        {
            float height = _measures.Fullest + (figures.FlagFliesBack ? _measures.FlagOverPar : _measures.FlagOver);
            if (figures.UnderTheFlag.TryGet(out DailyBar? under))
            {
                height = Mathf.Max(height, HeightOf(under) + _measures.CountAndPennant);
            }

            var flag = new PaperFlag(_ink, figures.Par, figures.FlagFliesBack);
            flag.style.height = height;
            return flag;
        }

        /// <summary>The tries that did not solve the lot: their count, their body, with the tag when the player's is one, and their two words.</summary>
        private VisualElement UnsolvedBar(DailyBar bar, string you)
        {
            VisualElement column = Classed.Element(StyleNames.TriesBar, PickingMode.Ignore);
            column.AddToClassList(StyleNames.TriesUnsolved);
            column.Add(Print(StyleNames.TriesCount, bar.Players));
            float height = bar.IsYours ? Mathf.Max(HeightOf(bar), _measures.LeastUnderTheTag) : HeightOf(bar);
            VisualElement body = BodyOf(bar, height, Option.None<Swatch>());
            column.Add(body);
            if (bar.IsYours)
            {
                column.AddToClassList(StyleNames.TriesYours);
                body.Add(new YouTag(_ink, you));
            }

            var label = new Paragraph(bar.Label);
            label.AddToClassList(StyleNames.TriesLabel);
            column.Add(label);
            return column;
        }

        /// <summary>The bar's body: in ink, or, for the player's own, a piece in this colour, or under its tarp for none.</summary>
        private VisualElement BodyOf(DailyBar bar, float height, Option<Swatch> yourColour)
        {
            float width = _measures.BarWidth;
            VisualElement body = bar.IsYours ? Classed.Element(StyleNames.TriesBody, PickingMode.Ignore) : new InkBar(_ink);
            body.style.width = width;
            body.style.height = height;
            if (bar.IsYours)
            {
                body.Add(PieceOf(width, height, yourColour));
            }

            return body;
        }

        private float HeightOf(DailyBar bar) => bar.HeightIn(new VerticalPanelUnits(_measures.Fullest)).Value;

        /// <summary>A piece whose top fills a box of this size, nose up: made as the stage makes one, then scaled to the width.</summary>
        private PieceFigure PieceOf(float width, float height, Option<Swatch> colour)
        {
            float scale = width / StageWidth;
            float length = height / scale;
            float markBack = Mathf.Max(0f, (length - StageWidth) / 2f);
            float mark = Mathf.Min(StageMark, MarkInShortPiece * length);
            var piece = new PieceFigure(_ink, width / 2f, height / 2f, StageWidth, length, Facing.North, StageNose, colour, 0f, markBack, mark)
            {
                Scale = scale,
            };
            piece.Shape();
            return piece;
        }

        private static Label Print(string className, string text)
        {
            Label label = Classed.Label(className, PickingMode.Ignore);
            label.text = text;
            return label;
        }

        /// <summary>A bar printed in ink: a box with its upper corners cut, as a piece's nose is; one lower than the cut is cut over its whole height.</summary>
        private sealed class InkBar : VisualElement
        {
            private const float Cut = 0.26f;

            private readonly Ink _ink;
            private readonly Vector2[] _corners = new Vector2[6];

            public InkBar(Ink ink)
            {
                _ink = ink;
                AddToClassList(StyleNames.TriesBody);
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                float width = layout.width;
                float height = layout.height;
                if (!_ink.IsResolved || !(width > 0f) || !(height > 0f))
                {
                    return;
                }

                float across = Cut * width;
                float down = Mathf.Min(across, height);
                _corners[0] = new Vector2(across, 0f);
                _corners[1] = new Vector2(width - across, 0f);
                _corners[2] = new Vector2(width, down);
                _corners[3] = new Vector2(width, height);
                _corners[4] = new Vector2(0f, height);
                _corners[5] = new Vector2(0f, down);
                Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _ink.Ink900);
            }
        }

        /// <summary>The chart's measures for a size of the paper, in units.</summary>
        private readonly struct Measures
        {
            private Measures(int barWidth, int fullest, int leastUnderTheTag, int flagOver, int flagOverPar, int countAndPennant)
            {
                BarWidth = barWidth;
                Fullest = fullest;
                LeastUnderTheTag = leastUnderTheTag;
                FlagOver = flagOver;
                FlagOverPar = flagOverPar;
                CountAndPennant = countAndPennant;
            }

            public int BarWidth { get; }

            /// <summary>The fullest bar's height.</summary>
            public int Fullest { get; }

            /// <summary>The least height of the player's own tarp, on which their tag ends over the words under the bar.</summary>
            public int LeastUnderTheTag { get; }

            /// <summary>How far the flag stands over it, and how far one that flies back over par's bar.</summary>
            public int FlagOver { get; }

            public int FlagOverPar { get; }

            /// <summary>What stands over a bar the flag flies over: its count, with the gap under it, and the pennant.</summary>
            public int CountAndPennant { get; }

            public static Measures Of(TicketForm form) => form switch
            {
                TicketForm.Phone or TicketForm.Split => new Measures(barWidth: 27, fullest: 64, leastUnderTheTag: 11, flagOver: 26, flagOverPar: 7, countAndPennant: 30),
                TicketForm.Tall => new Measures(barWidth: 30, fullest: 64, leastUnderTheTag: 11, flagOver: 26, flagOverPar: 7, countAndPennant: 30),
                TicketForm.Square => new Measures(barWidth: 46, fullest: 150, leastUnderTheTag: 17, flagOver: 34, flagOverPar: 34, countAndPennant: 33),
                TicketForm.Wide => new Measures(barWidth: 52, fullest: 290, leastUnderTheTag: 21, flagOver: 34, flagOverPar: 34, countAndPennant: 37),
                _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The chart has no measures for this form of the tickets."),
            };
        }
    }
}
