using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A small plate in the print's ink that lies over a tear line and holds the two stubs together, with a word on it: "TO"
    /// between the halves of a duel (docs/design-q198/pick/duel.css, ".pr .to"). Its class gives its place and its size.
    /// </summary>
    public sealed class InkPlate : VisualElement
    {
        private readonly Ink _ink;
        private readonly float _corner;
        private readonly Vector2[] _outline = new Vector2[8];

        /// <param name="corner">How far its corners are cut.</param>
        public InkPlate(Ink ink, string className, string word, float corner)
        {
            _ink = ink;
            _corner = corner;
            AddToClassList(StyleNames.InkPlate);
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            Add(PaperText.Print(StyleNames.InkPlateWord, word));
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

            Shapes.Octagon(_outline, 0f, 0f, width, height, _corner);
            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, _ink.Ink900);
        }
    }
}
