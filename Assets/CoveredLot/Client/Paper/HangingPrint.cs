using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The large print on what hangs from a ticket, a league's tag or a prize's board: each line stands on the height its drawing
    /// gives it. Raised print is a line with copies of it under it, each a unit lower, in the class that has their colour.
    /// </summary>
    internal static class HangingPrint
    {
        /// <summary>How far over its baseline a line's box begins, for each unit of its size, as the font file has it.</summary>
        private const float Ascent = 0.878f;

        /// <summary>A line whose letters stand this far under the top of the element that it is added to.</summary>
        public static Label Line(string text, float baseline, float size)
        {
            Label line = PaperText.Print(StyleNames.HangingPrint, text);
            line.style.fontSize = size;
            line.style.top = baseline - (Ascent * size);
            return line;
        }

        /// <summary>The same in the element's middle.</summary>
        public static Label MiddleLine(string text, float baseline, float size)
        {
            Label line = Line(text, baseline, size);
            line.style.left = 0f;
            line.style.right = 0f;
            line.AddToClassList(StyleNames.HangingMiddle);
            return line;
        }
    }
}
