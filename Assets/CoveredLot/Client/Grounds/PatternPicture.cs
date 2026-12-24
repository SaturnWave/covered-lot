using System;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// Lays a ground's pattern into a picture that is made pixel by pixel, as the veil over a lost lot is
    /// (<see cref="Stage.FloorVeil"/>): each layer's tone over what lies there, by the share of the pixel the layer covers.
    /// To know the shares, every side of a shape notes in the pixels it runs through how much more of a pixel lies to its right
    /// than of the one before; what a row's notes add up to, from its left end to a pixel, is that pixel's share. It keeps
    /// its room for the notes from one band to the next.
    /// </summary>
    internal sealed class PatternPicture
    {
        /// <summary>A share too small to change a colour. It is also far above what is left over when the notes of a row are added up.</summary>
        private const float Nothing = 1f / 512f;

        /// <summary>A share that covers the whole pixel, but for the same.</summary>
        private const float All = 1f - Nothing;

        /// <summary>The notes of a band, row after row, each row with one place past its last pixel.</summary>
        private float[] _notes = Array.Empty<float>();

        private PictureBand _band;

        /// <summary>Where the pattern's own zero lies in the picture, in units from its first pixel's corner.</summary>
        private Vector2 _corner;

        private int Stride => _band.Pixels.x + 1;

        /// <summary>Lays the pattern over the band.</summary>
        /// <param name="picture">All the picture's bytes.</param>
        /// <param name="band">The rows to lay it over.</param>
        /// <param name="pattern">What the ground has.</param>
        /// <param name="toneOf">The colour of each tone, told by its number.</param>
        /// <param name="corner">Where the upper left corner of the slab's first cell lies.</param>
        public void Lay(Span<byte> picture, PictureBand band, GroundPattern pattern, Func<int, Color> toneOf, Vector2 corner)
        {
            if (pattern.Layers.Count == 0)
            {
                return;
            }

            _band = band;
            _corner = corner - band.TopLeft;
            int room = Stride * (band.End - band.Start);
            if (_notes.Length < room)
            {
                _notes = new float[room];
            }

            foreach (PatternLayer layer in pattern.Layers)
            {
                Note(layer);
                LayWhatIsNoted(picture, toneOf(layer.Tone));
            }
        }

        private void Note(PatternLayer layer)
        {
            switch (layer)
            {
                case PatternLayer.Polygons polygons:
                    foreach (Vector2[] shape in polygons.Shapes)
                    {
                        NotePolygon(shape);
                    }

                    break;
                case PatternLayer.Ribbons ribbons:
                    foreach (Vector2[] ribbon in ribbons.Outlines)
                    {
                        NotePolygon(ribbon);
                    }

                    break;
                case PatternLayer.Area area:
                    foreach (Vector2[] outline in area.Outlines)
                    {
                        NoteOutline(outline, turn: 1f);
                    }

                    break;
                case PatternLayer.Lines lines:
                    foreach (Vector2[] line in lines.Outlines)
                    {
                        NotePolygon(line);
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer), "The pattern has a layer that cannot be laid.");
            }
        }

        /// <summary>Notes a polygon, whichever way round it runs.</summary>
        private void NotePolygon(Vector2[] shape) => NoteOutline(shape, Mathf.Sign(Shapes.SignedArea(shape, shape.Length)));

        private void NoteOutline(Vector2[] outline, float turn)
        {
            Vector2 from = InPixels(outline[outline.Length - 1]);
            foreach (Vector2 corner in outline)
            {
                Vector2 to = InPixels(corner);
                NoteSide(from, to, turn);
                from = to;
            }
        }

        /// <summary>A place in pixels from the whole picture's upper left corner.</summary>
        private Vector2 InPixels(Vector2 point) => (_corner + point) / _band.UnitsPerPixel;

        /// <summary>
        /// Notes a side in every row of the band that it runs through. Where the shape turns clockwise on the screen (a turn of
        /// 1), it lies to the right of its sides that run up, and to the left of those that run down. The rows are told from the
        /// whole picture's head, so that a row's shares are the same to the last bit whichever band it is painted in.
        /// </summary>
        private void NoteSide(Vector2 from, Vector2 to, float turn)
        {
            bool runsUp = from.y > to.y;
            Vector2 top = runsUp ? to : from;
            Vector2 foot = runsUp ? from : to;
            int first = Mathf.Max(_band.Start, Mathf.FloorToInt(top.y));
            int last = Mathf.Min(_band.End, Mathf.CeilToInt(foot.y)) - 1;
            if (last < first || !(foot.y > top.y))
            {
                return;
            }

            float slope = (foot.x - top.x) / (foot.y - top.y);
            float sign = runsUp ? turn : -turn;
            for (int row = first; row <= last; row++)
            {
                float start = Mathf.Max(row, top.y);
                float end = Mathf.Min(row + 1, foot.y);
                float one = top.x + ((start - top.y) * slope);
                float other = top.x + ((end - top.y) * slope);
                NoteInARow(row, sign * (end - start), Mathf.Min(one, other), Mathf.Max(one, other));
            }
        }

        /// <summary>Notes the part of a side in one row: how much of the row's height it runs through, and between which places.</summary>
        private void NoteInARow(int row, float height, float left, float right)
        {
            float from = Mathf.Clamp(left, 0f, _band.Pixels.x);
            float to = Mathf.Clamp(right, 0f, _band.Pixels.x);
            int last = Mathf.CeilToInt(to);
            int at = (row - _band.Start) * Stride;
            float before = 0f;
            for (int column = Mathf.FloorToInt(from); column <= last; column++)
            {
                float share = column >= to ? 1f : LiesPast(from, to, column + 1) - LiesPast(from, to, column);
                _notes[at + column] += height * (share - before);
                before = share;
            }
        }

        /// <summary>How much of the row up to this place lies to the right of a line that crosses the row evenly between two others.</summary>
        private static float LiesPast(float from, float to, float place)
        {
            if (place <= from)
            {
                return 0f;
            }

            return place >= to ? place - ((from + to) / 2f) : (place - from) * (place - from) / (2f * (to - from));
        }

        /// <summary>Lays the tone over the band's pixels by the shares that are noted, and wipes the notes.</summary>
        private void LayWhatIsNoted(Span<byte> picture, Color32 tone)
        {
            for (int row = _band.Start; row < _band.End; row++)
            {
                int notes = (row - _band.Start) * Stride;
                int bytes = _band.ByteOf(row, 0);
                float share = 0f;
                for (int column = 0; column < _band.Pixels.x; column++)
                {
                    share += _notes[notes + column];
                    _notes[notes + column] = 0f;
                    if (share > Nothing)
                    {
                        PictureBand.Lay(picture, bytes + (column * 4), tone, share > All ? 1f : share);
                    }
                }

                _notes[notes + _band.Pixels.x] = 0f;
            }
        }
    }
}
