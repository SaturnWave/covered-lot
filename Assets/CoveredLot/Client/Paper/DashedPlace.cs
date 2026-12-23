using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>A place on the ground that is still free: a dashed frame as large as its element (docs/design-q198/pick/duel.css, ".gone").</summary>
    public sealed class DashedPlace : VisualElement
    {
        private const float Thickness = 2f;

        private readonly Ink _ink;

        public DashedPlace(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.DashedPlace);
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

            const float middle = Thickness / 2f;
            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.FreePlace;
            painter.lineWidth = Thickness;
            Side(new Vector2(0f, middle), new Vector2(width, middle));
            Side(new Vector2(0f, height - middle), new Vector2(width, height - middle));

            // The upright sides end at the others, as a corner dashed twice would stand out.
            Side(new Vector2(middle, Thickness), new Vector2(middle, height - Thickness));
            Side(new Vector2(width - middle, Thickness), new Vector2(width - middle, height - Thickness));

            void Side(Vector2 from, Vector2 to) => Shapes.StrokeBorderDashes(painter, from, to, Thickness);
        }
    }
}
