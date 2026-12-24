using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>The words that belong to a drawing, set by their baseline as the drawing gives it.</summary>
    internal static class DrawnWord
    {
        /// <summary>From the middle of a label's box down to its baseline, against the size of its print.</summary>
        private const float MiddleToBaseline = 0.334f;

        /// <summary>How high the box is, and more than a letter's width, against that size.</summary>
        private const float BoxHeight = 1.2f;
        private const float LetterRoom = 0.95f;

        /// <summary>A word whose middle stands here on its baseline.</summary>
        public static Label Over(Vector2 baseline, string className, string word, float size) =>
            Set(baseline - new Vector2(RoomFor(word, size) / 2f, 0f), className, word, size);

        /// <summary>A word that begins here on its baseline.</summary>
        public static Label From(Vector2 baseline, string className, string word, float size) => Set(baseline, className, word, size);

        private static Label Set(Vector2 baseline, string className, string word, float size)
        {
            Label label = PaperText.Print(StyleNames.RescueDrawnWord, word);
            label.AddToClassList(className);
            label.style.fontSize = size;
            label.style.left = baseline.x;
            label.style.top = baseline.y - (((BoxHeight / 2f) + MiddleToBaseline) * size);
            label.style.width = RoomFor(word, size);
            label.style.height = BoxHeight * size;

            return label;
        }

        private static float RoomFor(string word, float size) => word.Length * LetterRoom * size;
    }
}
