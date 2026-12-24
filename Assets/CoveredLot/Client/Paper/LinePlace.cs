using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The free place for the line that the player can say to their opponent, at the foot of their own half of a duel's ticket
    /// (Q232; docs/design-q198/pick/result.html, the state "line"): SAY IT in the frame of the stamp that will stand there,
    /// which is dashed so long. A press on it offers the lines.
    /// </summary>
    internal sealed class LinePlace : VisualElement
    {
        /// <summary>How long a dash is, and how far about it is from one dash to the next, in thicknesses of the line.</summary>
        private const float Dash = 2.8f;
        private const float Step = 4.8f;

        private readonly Vector2[] _corners = new Vector2[8];
        private StampFrame _frame;

        public LinePlace(string sayIt, Action pressed)
        {
            AddToClassList(StyleNames.LinePlace);
            Add(PaperText.Print(StyleNames.LinePlaceWord, sayIt));
            Classed.OpenByAPress(this, pressed);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadStyle);
        }

        /// <summary>
        /// The dashes of a frame, each as the points its middle runs through. A cut corner is drawn whole, with half a dash on
        /// each side of it, and between two of them stand as many dashes as fit best, all as far from each other.
        /// </summary>
        /// <param name="corners">The frame's corners, as <see cref="StampFrame.Write"/> writes them.</param>
        /// <param name="line">How thick the line is.</param>
        internal static List<Vector2[]> DashesOf(Vector2[] corners, float line)
        {
            float half = line * Dash / 2f;
            var dashes = new List<Vector2[]>();
            for (int side = 0; side < corners.Length; side += 2)
            {
                Vector2 from = corners[side];
                Vector2 to = corners[side + 1];
                Vector2 along = (to - from).normalized * half;
                int steps = Mathf.RoundToInt(Vector2.Distance(from, to) / (line * Step));
                for (int step = 1; step < steps; step++)
                {
                    Vector2 middle = Vector2.Lerp(from, to, (float)step / steps);
                    dashes.Add(new[] { middle - along, middle + along });
                }

                Vector2 next = corners[(side + 2) % corners.Length];
                Vector2 after = corners[(side + 3) % corners.Length];
                dashes.Add(new[] { to - along, to, next, next + ((after - next).normalized * half) });
            }

            return dashes;
        }

        private void ReadStyle(CustomStyleResolvedEvent resolved)
        {
            _frame = StampFrame.Of(resolved.customStyle);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_frame.ShowsIn(width, height))
            {
                return;
            }

            _frame.Write(_corners, width, height);
            foreach (Vector2[] dash in DashesOf(_corners, _frame.Line))
            {
                Vector2[] outline = Shapes.StrokeOutline(dash, _frame.Line / 2f);
                Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, _frame.Colour);
            }
        }
    }
}
