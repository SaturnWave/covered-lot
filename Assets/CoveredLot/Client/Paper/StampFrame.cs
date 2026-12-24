using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The frame that a rubber stamp leaves on the paper, a line along an octagon: its colour, how thick the line is and how
    /// far its corners are cut come from the sheet, which has them for each size of the paper.
    /// </summary>
    internal readonly struct StampFrame
    {
        /// <summary>
        /// How much less than the frame's outer corner the line's middle is cut, as a fraction of the line's width: half of
        /// what the inner corner loses against the outer one, two less the root of two.
        /// </summary>
        private const float CutLostAtMiddle = 0.293f;

        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-stamp-colour");
        private static readonly CustomStyleProperty<float> LineProperty = new("--cl-stamp-line");
        private static readonly CustomStyleProperty<float> CornerProperty = new("--cl-stamp-corner");

        private readonly float _corner;

        private StampFrame(Color colour, float line, float corner)
        {
            Colour = colour;
            Line = line;
            _corner = corner;
        }

        public Color Colour { get; }

        /// <summary>How thick the line is.</summary>
        public float Line { get; }

        public static StampFrame Of(ICustomStyle style) => new(
            style.TryGetValue(ColourProperty, out Color colour) ? colour : Color.clear,
            style.TryGetValue(LineProperty, out float line) ? line : 0f,
            style.TryGetValue(CornerProperty, out float corner) ? corner : 0f);

        /// <summary>Whether a box of this size has room for the frame, and the sheet a colour for it.</summary>
        public bool ShowsIn(float width, float height) => Colour.a > 0f && width > Line && height > Line;

        /// <summary>
        /// Writes the eight corners of the line's middle in a box of this size, clockwise from the left end of its top side:
        /// from each even one to the next runs a side of the box, and from that to the one after it a cut corner.
        /// </summary>
        public void Write(Vector2[] into, float width, float height)
        {
            float half = Line / 2f;
            Shapes.Octagon(into, half, half, width - Line, height - Line, _corner - (CutLostAtMiddle * Line));
        }
    }
}
