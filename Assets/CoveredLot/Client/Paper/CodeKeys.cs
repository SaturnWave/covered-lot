using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The game's own keys for a friend's code (docs/design-q198/pick/friend.css, ".keys"): a small plate for each letter a
    /// code can hold, then PASTE, and the key that takes the last letter back, its left side a nose that points there. Six
    /// stand in a row on a phone and a tall window; on the others four do, as in the code itself, and the last two have a row of
    /// their own.
    /// </summary>
    public sealed class CodeKeys : VisualElement
    {
        /// <summary>
        /// The row, counted from 1, under which the keys leave the room of the fold that runs across a window (friend.css,
        /// ".o-side.typing .kr:nth-child(4)").
        /// </summary>
        private const int RowOverTheFold = 4;

        private readonly bool _isLarge;
        private readonly int _inARow;

        private CodeKeys(WindowShape window)
        {
            _isLarge = window.Ticket is TicketForm.Square or TicketForm.Wide;
            _inARow = _isLarge ? 4 : 6;
            AddToClassList(StyleNames.Keys);
            pickingMode = PickingMode.Ignore;
        }

        /// <param name="type">Types a letter.</param>
        /// <param name="paste">Takes the code from what the player copied.</param>
        /// <param name="delete">Takes the last letter back.</param>
        public static CodeKeys In(WindowShape window, TypingCodePicture typing, Action<char> type, Action paste, Action delete)
        {
            var keys = new CodeKeys(window);
            foreach (CodeKeyPicture key in typing.Keys)
            {
                keys.AddKey(keys.WithWord(StyleNames.KeyLetter, key.Text, () => type(key.Letter)));
            }

            PlateButton pasting = keys.WithWord(StyleNames.KeyWord, typing.PasteKey, paste);
            pasting.SetTone(PlateTone.Raised);
            keys.AddKey(pasting);
            keys.AddKey(keys.BackKey(delete));
            return keys;
        }

        private PlateButton WithWord(string className, string word, Action pressed)
        {
            PlateButton key = _isLarge ? new PlateButton(chamfer: 9, depth: 6, pressed) : new PlateButton(chamfer: 6, depth: 5, pressed);
            key.SetTone(PlateTone.Dark);
            key.Face.Add(PaperText.Print(className, word));
            return key;
        }

        private PlateButton BackKey(Action pressed)
        {
            PlateButton key = _isLarge
                ? new PlateButton(PlateOutline.WithANose(chamfer: 9, nose: 26), depth: 6, pressed)
                : new PlateButton(PlateOutline.WithANose(chamfer: 6, nose: 16), depth: 5, pressed);
            key.SetTone(PlateTone.Raised);
            key.Face.Add(new IconFigure(Icon.Delete, _isLarge ? 30f : 21f, 2.3f, IconStroke.Round));
            return key;
        }

        /// <summary>Puts the key after the others, in a new row when the last is full.</summary>
        private void AddKey(PlateButton key)
        {
            key.AddToClassList(StyleNames.Key);
            key.AddToClassList(StyleNames.Press4);
            if (childCount == 0 || this[childCount - 1].childCount == _inARow)
            {
                VisualElement row = Classed.Element(StyleNames.KeysRow, PickingMode.Ignore);
                row.EnableInClassList(StyleNames.KeysRowOverTheFold, childCount + 1 == RowOverTheFold);
                Add(row);
            }

            this[childCount - 1].Add(key);
        }
    }
}
