using System.Collections.Generic;
using CoveredLot.Core.Drawing;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// A word of the home screen's title (Core's <see cref="TitleWord"/>) filled on its plate, a w x h box whose east
    /// corners its nose cuts. Each letter's curves are cut into chords that keep within a fiftieth of a unit of them and
    /// filled as polygons: the outer outlines in the ink, then the counters (an O's, an R's) in the plate's colour over
    /// them, so that no fill holds a hole and every edge is smoothed. The painter's own curves came out coarser, and a
    /// filled hole lost its smoothing near where its outline closes. A letter whose box reaches past where the nose starts
    /// is cut along the plate's outline by geometry, as the prototype's clip-path cuts LOT's T. The word's capitals, up to
    /// the O's top, are centred on the plate, as the drawing Q177 chose sets them. Its polygons are worked out again only
    /// when the start or the plate changes.
    /// </summary>
    public sealed class Lettering
    {
        /// <summary>How far, at most, a chord of a letter's curve strays from the curve, in units: a fiftieth.</summary>
        private const float ChordTolerance = 0.02f;

        private readonly TitleWord _word;
        private readonly float _scale;
        private readonly Vector2[] _plate = new Vector2[6];

        /// <summary>The word's outlines as placed for the plate below, each a letter's outer outline or a counter.</summary>
        private readonly List<(Vector2[] Outline, bool Counter)> _outlines = new();

        private (float Start, float W, float H, float Cut) _placedFor = (float.NaN, float.NaN, float.NaN, float.NaN);

        public Lettering(TitleWord word)
        {
            _word = word;
            _scale = (float)word.Size / TitleWord.EmUnits;
        }

        /// <summary>Fills the word on the plate, its first letter's origin start units from the plate's west edge.</summary>
        public void Fill(MeshGenerationContext context, float start, float w, float h, float cut, Color ink, Color plate)
        {
            if ((start, w, h, cut) != _placedFor)
            {
                Place(start, w, h, cut);
            }

            foreach ((Vector2[] outline, bool counter) in _outlines)
            {
                if (!counter)
                {
                    Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, ink);
                }
            }

            foreach ((Vector2[] outline, bool counter) in _outlines)
            {
                if (counter)
                {
                    Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, plate);
                }
            }
        }

        private void Place(float start, float w, float h, float cut)
        {
            _outlines.Clear();
            Shapes.Nose(_plate, w, h, Facing.East, cut);
            var centre = new Vector2(w / 2f, h / 2f);
            for (int corner = 0; corner < _plate.Length; corner++)
            {
                _plate[corner] += centre;
            }

            float baseline = (h / 2f) + (TitleWord.CapitalHeight / 2f * _scale);
            for (int index = 0; index < _word.Letters.Count; index++)
            {
                float origin = start + (_word.Origins[index] * _scale);
                bool reachesNose = origin + (_word.Advances[index] * _scale) > w - cut;
                List<Vector2[]> outlines = Shapes.Contours(_word.Letters[index], new Vector2(origin, baseline), _scale, ChordTolerance);
                float outward = outlines.Count > 0 ? Mathf.Sign(Shapes.SignedArea(outlines[0], outlines[0].Length)) : 1f;
                foreach (Vector2[] outline in outlines)
                {
                    bool counter = Mathf.Sign(Shapes.SignedArea(outline, outline.Length)) != outward;
                    Vector2[] placed = reachesNose ? Shapes.ClipToConvex(outline, _plate, _plate.Length) : outline;
                    if (placed.Length >= 3)
                    {
                        _outlines.Add((placed, counter));
                    }
                }
            }

            _placedFor = (start, w, h, cut);
        }
    }
}
