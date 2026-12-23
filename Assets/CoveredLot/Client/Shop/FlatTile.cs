using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The flat tile in the place of a plate that has done what it is for (docs/design-q198/pick/shop.css, ".done"): what it
    /// says, and a tick at its end. It takes no press.
    /// </summary>
    internal static class FlatTile
    {
        /// <summary>The stroke of its icons, on their 24-unit square.</summary>
        private const float IconStrokeWidth = 2.3f;

        /// <param name="icon">Stands before the words.</param>
        public static VisualElement With(Icon icon, string words)
        {
            VisualElement tile = Saying(words);
            tile.Insert(0, new IconFigure(icon, 26f, IconStrokeWidth, IconStroke.Round));
            return tile;
        }

        public static VisualElement Saying(string words)
        {
            var tile = new PlateFace(PlateOutline.Cut(8)) { pickingMode = PickingMode.Ignore };
            tile.AddToClassList(StyleNames.FlatTile);
            tile.Add(PaperText.Print(StyleNames.FlatTileWords, words));
            tile.Add(new IconFigure(Icon.Check, 24f, IconStrokeWidth, IconStroke.Round));
            return tile;
        }
    }
}
