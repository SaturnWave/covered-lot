using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>What the settings are made of: headings, each over a row of plates.</summary>
    internal static class SettingParts
    {
        public static Label Head(string heading)
        {
            Label head = Classed.Label(StyleNames.SettingHead, PickingMode.Ignore);
            head.text = heading;

            return head;
        }

        /// <summary>A row across the column, whose two plates, if it has two, stand clear of a fold between them.</summary>
        public static VisualElement Row(params VisualElement[] parts)
        {
            VisualElement row = Classed.Box(StyleNames.SettingRow, parts);
            row.EnableInClassList(StyleNames.SettingPair, parts.Length == 2);

            return row;
        }

        /// <summary>A dark plate that opens something, or does it.</summary>
        public static PlateButton Way(string words, System.Action pressed)
        {
            var plate = new PlateButton(chamfer: 7, depth: 5, pressed);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.SettingChoice);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(Words(words));

            return plate;
        }

        /// <summary>A plate as wide as the column that opens a list: what is chosen there, and the sign that it opens.</summary>
        public static PlateButton Opening(string chosen, System.Action pressed)
        {
            var plate = new PlateButton(chamfer: 8, depth: 5, pressed);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.SettingChoice);
            plate.AddToClassList(StyleNames.SettingsOpening);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(Words(chosen));
            plate.Face.Add(new IconFigure(Icon.Chevron, 20f, 2.3f, IconStroke.Round));

            return plate;
        }

        public static Label Words(string words)
        {
            Label label = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            label.text = words;

            return label;
        }
    }
}
