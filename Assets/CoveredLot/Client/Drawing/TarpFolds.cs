using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The two folds in the tarp over one piece, each a bend across its shorter side (the prototype's
    /// covered-lot-game-v2.js, "shape", whose cell is 50): the same on the play stage and in the lots the pages picture.
    /// </summary>
    internal static class TarpFolds
    {
        /// <summary>How far in from the tarp's edges a fold begins and ends, in cells.</summary>
        private const float Inset = 0.08f;

        /// <summary>How thick a fold's line is, in cells, and in units at the least.</summary>
        private const float Thickness = 0.032f;
        private const float LeastThickness = 1f;

        /// <param name="middle">The middle of the tarp.</param>
        /// <param name="size">The tarp's width and height.</param>
        /// <param name="cell">The size of a cell of the lot it lies on.</param>
        public static void Draw(Painter2D painter, Vector2 middle, Vector2 size, float cell, Color colour)
        {
            bool isWider = size.x > size.y;
            float length = Mathf.Max(size.x, size.y);
            float breadth = Mathf.Min(size.x, size.y);
            float edge = (breadth / 2f) - (Inset * cell);
            painter.strokeColor = colour;
            painter.lineWidth = Mathf.Max(LeastThickness, Thickness * cell);
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            Fold(from: -0.18f, bend: -0.3f, to: -0.1f, lean: 0.05f);
            Fold(from: 0.16f, bend: 0.26f, to: 0.1f, lean: -0.05f);
            painter.Stroke();
            painter.lineCap = LineCap.Butt;

            // The first three are shares of the tarp's length from its middle; the bend leans by a share of its breadth.
            void Fold(float from, float bend, float to, float lean)
            {
                painter.MoveTo(At(-edge, from));
                painter.QuadraticCurveTo(At(lean * breadth, bend), At(edge, to));
            }

            Vector2 At(float across, float along) =>
                middle + (isWider ? new Vector2(along * length, across) : new Vector2(across, along * length));
        }
    }
}
