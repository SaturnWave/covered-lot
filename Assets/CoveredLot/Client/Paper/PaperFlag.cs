using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Par's flag on the paper (docs/design-q198/pick/daily.css, ".flag"): a red pole as wide and as high as its box, and its
    /// word on a pennant from the pole's top, with a notched tail, which flies on from the pole or back from it. The sheet
    /// gives both their sizes.
    /// </summary>
    public sealed class PaperFlag : VisualElement
    {
        /// <summary>How deep the tail's notch is, against the pennant's height.</summary>
        private const float Notch = 5f / 14f;

        private readonly Ink _ink;
        private readonly bool _fliesBack;
        private readonly Label _word = Classed.Label(StyleNames.PaperFlagWord, PickingMode.Ignore);
        private readonly Vector2[] _pennant = new Vector2[5];

        /// <param name="fliesBack">Whether the pennant lies to the left of the pole, over what stands before it.</param>
        public PaperFlag(Ink ink, string word, bool fliesBack)
        {
            _ink = ink;
            _fliesBack = fliesBack;
            AddToClassList(StyleNames.PaperFlag);
            EnableInClassList(StyleNames.PaperFlagBack, fliesBack);
            pickingMode = PickingMode.Ignore;
            _word.text = word;
            Add(_word);
            generateVisualContent += Draw;
            _word.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect word = _word.layout;
            if (!_ink.IsResolved || !(layout.height > 0f) || !(word.width > 0f))
            {
                return;
            }

            // The pennant starts at the pole's far side, so that no seam shows between the two.
            float start = _fliesBack ? layout.width : 0f;
            float end = _fliesBack ? word.xMin : word.xMax;
            float notch = _fliesBack ? end + (Notch * word.height) : end - (Notch * word.height);
            _pennant[0] = new Vector2(start, word.yMin);
            _pennant[1] = new Vector2(end, word.yMin);
            _pennant[2] = new Vector2(notch, word.center.y);
            _pennant[3] = new Vector2(end, word.yMax);
            _pennant[4] = new Vector2(start, word.yMax);
            Shapes.FillRect(context.painter2D, 0f, 0f, layout.width, layout.height, _ink.Accent);
            Shapes.FillPolygon(context, _pennant, _pennant.Length, Vector2.zero, _ink.Accent);
        }
    }
}
