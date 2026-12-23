using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A plate with one word on it, under a ticket or on a slip's foot: PLAY, TRY AGAIN, BACK. Its class, and those a screen
    /// adds, give its height and its word's size.
    /// </summary>
    public sealed class WordPlate : PlateButton
    {
        /// <summary>The stroke of an icon before the word, on its 24-unit square.</summary>
        private const float IconStrokeWidth = 2.3f;

        private readonly Label _word = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);

        private WordPlate(int chamfer, int depth, string press, Action? pressed)
            : base(chamfer, depth, pressed)
        {
            AddToClassList(StyleNames.WordPlate);
            AddToClassList(press);
        }

        public string Word
        {
            get => _word.text;
            set => _word.text = value;
        }

        /// <summary>The high plate: a face of 66 with corners cut 10, on a base of 7.</summary>
        public static WordPlate High(Action pressed) => With(new WordPlate(chamfer: 10, depth: 7, StyleNames.Press6, pressed));

        /// <summary>The high plate that plays: a triangle of 22 before its word.</summary>
        public static WordPlate HighToPlay(Action pressed) => WithTriangle(22f, new WordPlate(chamfer: 10, depth: 7, StyleNames.Press6, pressed));

        /// <summary>The lower plate: a face of 58 with corners cut 8, on a base of 6.</summary>
        public static WordPlate Low(Action pressed) => With(LowWithoutAWord(pressed));

        /// <summary>The lower plate that plays: a triangle of 20 before its word.</summary>
        public static WordPlate LowToPlay(Action pressed) => WithTriangle(20f, LowWithoutAWord(pressed));

        /// <summary>The second plate under a phone's or a tall window's ticket: a face of 54 with corners cut 8, on a base of 5, its word small.</summary>
        public static WordPlate Second(Action pressed)
        {
            WordPlate plate = With(new WordPlate(chamfer: 8, depth: 5, StyleNames.Press4, pressed));
            plate.AddToClassList(StyleNames.WordPlateSecond);
            return plate;
        }

        /// <summary>The slim plate over a page's red one or beside it: a face of 52 with corners cut 7, on a base of 5, its word small.</summary>
        public static WordPlate Slim(Action pressed) => With(SlimWithoutAWord(pressed));

        /// <summary>The slim plate that watches a try: a triangle of this size before its word.</summary>
        public static WordPlate SlimToWatch(float triangle, Action pressed) => WithTriangle(triangle, SlimWithoutAWord(pressed));

        /// <summary>A slip's lesser plate on a phone or a tall window: a face of 54 with corners cut 8, on a base of 7.</summary>
        public static WordPlate Lesser(Action pressed) => With(new WordPlate(chamfer: 8, depth: 7, StyleNames.Press6, pressed));

        /// <summary>The plate that gets a skin: corners cut 9, on a base of 4.</summary>
        /// <param name="pressed">What a press does; null while it takes none.</param>
        public static WordPlate Flat(Action? pressed) => With(new WordPlate(chamfer: 9, depth: 4, StyleNames.Press4, pressed));

        /// <summary>Puts a drawn icon of this size before the word.</summary>
        internal void SetIcon(Icon icon, float size) => Face.Insert(0, new IconFigure(icon, size, IconStrokeWidth, IconStroke.Round));

        private static WordPlate LowWithoutAWord(Action pressed)
        {
            var plate = new WordPlate(chamfer: 8, depth: 6, StyleNames.Press5, pressed);
            plate.AddToClassList(StyleNames.WordPlateLow);
            return plate;
        }

        private static WordPlate SlimWithoutAWord(Action pressed)
        {
            var plate = new WordPlate(chamfer: 7, depth: 5, StyleNames.Press4, pressed);
            plate.AddToClassList(StyleNames.WordPlateSlim);
            return plate;
        }

        private static WordPlate WithTriangle(float size, WordPlate plate)
        {
            plate.Face.Add(new IconFigure(Icon.Play, size, 0f, IconStroke.Filled));
            return With(plate);
        }

        private static WordPlate With(WordPlate plate)
        {
            plate.Face.Add(plate._word);
            return plate;
        }
    }
}
