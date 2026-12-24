using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// The number that a row of tags begins with, as its piece wears it (the prototype's badge span): a white luggage tag, its left
    /// corners cut, with a grey hole before the number. The sheet gives its height and its print.
    /// </summary>
    internal sealed class TagBadge : VisualElement
    {
        private readonly Ink _ink;
        private readonly float _cut;
        private readonly float _hole;
        private readonly float _radius;
        private readonly Vector2[] _outline = new Vector2[6];

        /// <param name="cut">How far the left corners are cut.</param>
        /// <param name="hole">From the left edge to the hole's middle.</param>
        /// <param name="radius">The hole's radius.</param>
        private TagBadge(Ink ink, string number, float cut, float hole, float radius)
        {
            _ink = ink;
            _cut = cut;
            _hole = hole;
            _radius = radius;
            AddToClassList(StyleNames.TagBadge);
            pickingMode = PickingMode.Ignore;
            Label label = Classed.Label(StyleNames.BadgeNumber, PickingMode.Ignore);
            label.text = number;
            Add(label);
            generateVisualContent += Draw;
        }

        /// <summary>The badge in the list beside the lot.</summary>
        public static TagBadge InTheList(Ink ink, string number) => new(ink, number, cut: 4f, hole: 4.5f, radius: 1.5f);

        /// <summary>The larger one on a card (docs/design-q198/pick/tag.css, ".clue .no").</summary>
        public static TagBadge OnACard(Ink ink, string number) => new(ink, number, cut: 5f, hole: 7f, radius: 2f);

        private void Draw(MeshGenerationContext context)
        {
            float w = resolvedStyle.width;
            float h = resolvedStyle.height;
            if (!_ink.IsResolved || !(w > 0f) || !(h > 0f))
            {
                return;
            }

            _outline[0] = new Vector2(_cut, 0f);
            _outline[1] = new Vector2(w, 0f);
            _outline[2] = new Vector2(w, h);
            _outline[3] = new Vector2(_cut, h);
            _outline[4] = new Vector2(0f, h - _cut);
            _outline[5] = new Vector2(0f, _cut);
            Shapes.FillPolygon(context, _outline, 6, Vector2.zero, _ink.White);
            Shapes.FillCircle(context.painter2D, new Vector2(_hole, h / 2f), _radius, _ink.TarpSide);
        }
    }
}
