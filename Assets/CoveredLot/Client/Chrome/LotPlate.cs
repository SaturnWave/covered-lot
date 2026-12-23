using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The red LOT plate of the title: a red piece whose right corners are cut, on its dark base 4 units below, with a
    /// gleam along its top, the mark colour's disc and LOT. The word is drawn from its letters' outlines (Core's
    /// <see cref="LotWord"/>), cut by the plate's outline as the prototype's clip-path cuts it: its T runs past the cut
    /// corner. It starts after the disc and its margin, as the prototype's flex row sets it, on the baseline of a line as
    /// high as its size, centred on the plate.
    /// </summary>
    internal sealed class LotPlate : VisualElement
    {
        private const float Cut = 15f;

        /// <summary>How far, at most, a chord of a letter's curve strays from the curve, in units: a fiftieth.</summary>
        private const float ChordTolerance = 0.02f;

        private readonly Ink _ink;
        private readonly VisualElement _disc = Classed.Element(StyleNames.Token, PickingMode.Ignore);
        private readonly Vector2[] _points = new Vector2[6];

        /// <summary>The word's outlines as placed for the layout below, each a letter's outer outline or a counter.</summary>
        private readonly List<(Vector2[] Outline, bool Counter)> _word = new();
        private float _wordStart = float.NaN;
        private float _wordBaseline;
        private float _wordWidth;
        private float _wordHeight;

        public LotPlate(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.TitleLot);
            pickingMode = PickingMode.Ignore;
            usageHints = UsageHints.DynamicTransform;
            _disc.generateVisualContent += context =>
            {
                if (_ink.IsResolved)
                {
                    Shapes.FillCircle(context.painter2D, new Vector2(6f, 6f), 6f, _ink.Mark);
                }
            };
            Add(_disc);
            generateVisualContent += Draw;
            _disc.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            float w = resolvedStyle.width;
            float h = resolvedStyle.height;
            SetPlate(w, h);
            Shapes.FillPolygon(context, _points, 6, new Vector2(0f, 4f), _ink.AccentBase);
            Shapes.FillPolygon(context, _points, 6, Vector2.zero, _ink.Accent);
            _points[0] = new Vector2(0f, 0f);
            _points[1] = new Vector2(w - Cut, 0f);
            _points[2] = new Vector2(w - Cut + 2f, 2f);
            _points[3] = new Vector2(0f, 2f);
            Shapes.FillPolygon(context, _points, 4, Vector2.zero, _ink.Gleam30);
            DrawWord(context, w, h);
        }

        /// <summary>
        /// LOT in white, from the shipped font's outlines (Core's LotWord): each letter's curves cut into chords that keep
        /// within a fiftieth of a unit of them and filled as polygons, the outer outline in white and a counter (the O's)
        /// in the plate's red over it, so that no fill holds a hole and every edge is smoothed; the painter's own curves
        /// came out coarser, and a filled hole lost its smoothing near where its outline closes. The T, which reaches the
        /// plate's cut corner, is cut along the plate's outline by geometry, as the prototype's clip-path cuts it.
        /// </summary>
        private void DrawWord(MeshGenerationContext context, float w, float h)
        {
            float start = _disc.layout.xMax + _disc.resolvedStyle.marginRight;
            if (float.IsNaN(start))
            {
                return;
            }

            const float scale = (float)LotWord.Size / LotWord.EmUnits;
            float lineTop = (h - LotWord.Size) / 2f;
            float baseline = lineTop + ((LotWord.Size - ((LotWord.Ascent + LotWord.Descent) * scale)) / 2f) + (LotWord.Ascent * scale);
            if (start != _wordStart || baseline != _wordBaseline || w != _wordWidth || h != _wordHeight)
            {
                PlaceWord(start, baseline, w, h, scale);
            }

            foreach ((Vector2[] outline, bool counter) in _word)
            {
                if (!counter)
                {
                    Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, _ink.White);
                }
            }

            foreach ((Vector2[] outline, bool counter) in _word)
            {
                if (counter)
                {
                    Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, _ink.Accent);
                }
            }
        }

        /// <summary>The letters' outlines where the plate's layout puts them, worked out again only when that layout changes.</summary>
        private void PlaceWord(float start, float baseline, float w, float h, float scale)
        {
            _word.Clear();
            SetPlate(w, h);
            var plate = (Vector2[])_points.Clone();
            for (int index = 0; index < LotWord.Letters.Count; index++)
            {
                float origin = start + (LotWord.Origins[index] * scale);
                bool reachesCut = origin + (LotWord.Advances[index] * scale) > w - Cut;
                List<Vector2[]> outlines = Shapes.Contours(LotWord.Letters[index], new Vector2(origin, baseline), scale, ChordTolerance);
                float outward = outlines.Count > 0 ? Mathf.Sign(Shapes.SignedArea(outlines[0], outlines[0].Length)) : 1f;
                foreach (Vector2[] outline in outlines)
                {
                    bool counter = Mathf.Sign(Shapes.SignedArea(outline, outline.Length)) != outward;
                    Vector2[] placed = reachesCut ? Shapes.ClipToConvex(outline, plate, plate.Length) : outline;
                    if (placed.Length >= 3)
                    {
                        _word.Add((placed, counter));
                    }
                }
            }

            _wordStart = start;
            _wordBaseline = baseline;
            _wordWidth = w;
            _wordHeight = h;
        }

        private void SetPlate(float w, float h)
        {
            _points[0] = new Vector2(0f, 0f);
            _points[1] = new Vector2(w - Cut, 0f);
            _points[2] = new Vector2(w, Cut);
            _points[3] = new Vector2(w, h - Cut);
            _points[4] = new Vector2(w - Cut, h);
            _points[5] = new Vector2(0f, h);
        }
    }
}
