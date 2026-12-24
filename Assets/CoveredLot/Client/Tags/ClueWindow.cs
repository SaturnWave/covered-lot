using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// A window cut in a ticket, with a tag in it as the list beside the lot has it, larger (docs/design-q198/pick/tag.css,
    /// ".clue"). The paper's cut edge shows along the window's head: its lit rim, and under that its dark wall.
    /// </summary>
    internal sealed class ClueWindow : VisualElement
    {
        /// <summary>The colour behind the tag, which the sheet gives.</summary>
        private static readonly CustomStyleProperty<Color> FaceProperty = new("--cl-face");

        private const float Cut = 7f;

        /// <summary>How far down from the window's head the rim ends, and the wall.</summary>
        private const float RimEnds = 2f;
        private const float WallEnds = 5f;

        private const float Token = 17f;

        private readonly Ink _ink;
        private readonly Vector2[] _outline = new Vector2[8];
        private Color _face;

        public ClueWindow(Ink ink, NewTagPicture picture)
        {
            _ink = ink;
            pickingMode = PickingMode.Ignore;
            AddToClassList(StyleNames.ClueWindow);
            Add(TagBadge.OnACard(ink, picture.Number));
            Add(TagWords.Of(ink, picture.Clue, Token));
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ReadTheFace);
        }

        private void ReadTheFace(CustomStyleResolvedEvent resolved)
        {
            resolved.customStyle.TryGetValue(FaceProperty, out _face);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_ink.IsResolved || !(width > 0f) || !(height > WallEnds))
            {
                return;
            }

            Shapes.Octagon(_outline, 0f, 0f, width, height, Cut);
            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, _ink.HoleRim);
            FillFrom(context, RimEnds, _ink.HoleWall);
            FillFrom(context, WallEnds, _face);
        }

        /// <summary>Fills the window from this far under its head to its foot.</summary>
        private void FillFrom(MeshGenerationContext context, float top, Color colour)
        {
            Vector2[] rest = { new(0f, top), new(layout.width, top), new(layout.width, layout.height), new(0f, layout.height) };
            Vector2[] part = Shapes.ClipToConvex(_outline, rest, rest.Length);
            Shapes.FillPolygon(context, part, part.Length, Vector2.zero, colour);
        }
    }
}
