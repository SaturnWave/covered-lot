using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The sprocket holes down an edge of a continuous sheet (docs/design-q198/pick/a.css, ".spr"): one every 34 units, each
    /// with the paper's thickness at its top, and only whole ones. The sheet says where on its page they begin and end.
    /// </summary>
    public sealed class SprocketHoles : VisualElement
    {
        private const float Pitch = 34f;
        private const float FromTheEdge = 10f;
        private const float HoleMiddle = 17.6f;
        private const float HoleRadius = 3.75f;
        private const float RimMiddle = 16.6f;
        private const float RimRadius = 4.25f;

        /// <summary>The sides a hole is drawn with: as small as it is, none strays a tenth of a unit from its circle.</summary>
        private const int Sides = 16;

        private readonly Ink _ink;
        private readonly Vector2[] _round = new Vector2[Sides];

        private SprocketHoles(Ink ink, string edge)
        {
            _ink = ink;
            AddToClassList(StyleNames.Sprockets);
            AddToClassList(edge);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>Punches the page's two edges.</summary>
        public static void Punch(Ink ink, VisualElement page)
        {
            PunchLeft(ink, page);
            PunchRight(ink, page);
        }

        /// <summary>Punches the page's left edge alone, on a stub whose right one meets another's.</summary>
        public static void PunchLeft(Ink ink, VisualElement page) => page.Add(new SprocketHoles(ink, StyleNames.SprocketsLeft));

        /// <summary>Punches the page's right edge alone.</summary>
        public static void PunchRight(Ink ink, VisualElement page) => page.Add(new SprocketHoles(ink, StyleNames.SprocketsRight));

        /// <summary>
        /// The lowest line down to this height that runs between two holes of a page whose holes begin at its head, and
        /// through none.
        /// </summary>
        public static float LastLineClearOfHoles(float height)
        {
            const float overAHole = RimMiddle - RimRadius;
            const float underAHole = HoleMiddle + HoleRadius;
            float down = Mathf.Repeat(height, Pitch);
            return down > overAHole && down < underAHole ? height - (down - overAHole) : height;
        }

        private void Draw(MeshGenerationContext context)
        {
            float height = layout.height;
            if (!_ink.IsResolved || !(height > 0f))
            {
                return;
            }

            int holes = Whole.Floor(height / Pitch);
            for (int hole = 0; hole < holes; hole++)
            {
                FillRound(context, (hole * Pitch) + RimMiddle, RimRadius, _ink.HoleRim);
                FillRound(context, (hole * Pitch) + HoleMiddle, HoleRadius, _ink.Well);
            }
        }

        private void FillRound(MeshGenerationContext context, float down, float radius, Color colour)
        {
            var middle = new Vector2(FromTheEdge, down);
            for (int side = 0; side < Sides; side++)
            {
                _round[side] = Crescent.On(middle, radius, 2f * Mathf.PI * side / Sides);
            }

            Shapes.FillPolygon(context, _round, Sides, Vector2.zero, colour);
        }
    }
}
