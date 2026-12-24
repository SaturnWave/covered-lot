using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// All that is printed on a prize's card for one window: the ticket with the board that hangs from it, and at the foot the
    /// two plates, under a phone's ticket with the sentence that the ground is the player's over them. The board keeps clear
    /// of these; where a window leaves it less room than the design's, it is smaller.
    /// </summary>
    internal sealed class PrizeSheet : VisualElement
    {
        /// <summary>The least room between the board and the sentence under it.</summary>
        private const float OverTheSentence = 3f;

        private readonly PrizeTicket _ticket;
        private readonly VisualElement _ends;
        private readonly bool _liesOpen;

        /// <param name="use">What the first plate does: the ground comes to lie under every lot.</param>
        /// <param name="keep">What the second does: the player's lots keep the skin they have.</param>
        public PrizeSheet(Ink ink, PrizePicture prize, WindowShape window, Action use, Action keep)
        {
            _liesOpen = window.Ticket is TicketForm.Square or TicketForm.Wide;
            _ticket = new PrizeTicket(ink, prize, window);
            _ends = Classed.Element(StyleNames.PrizeEnds, PickingMode.Ignore);
            if (!_liesOpen)
            {
                _ends.Add(PaperText.Print(StyleNames.PrizeTheirs, prize.Theirs));
            }

            _ends.Add(PlateOf(WordPlate.High(use), PlateTone.Accent, prize.Use));
            WordPlate other = PlateOf(WordPlate.Lesser(keep), PlateTone.Dark, prize.Keep);
            other.AddToClassList(StyleNames.SlipOther);
            _ends.Add(other);
            AddToClassList(StyleNames.PrizeSheet);
            AddToClassList(PrizeTotals.Pick(
                prize.Skin, week: StyleNames.PrizeCobble, month: StyleNames.PrizeTimber, hundred: StyleNames.PrizeMarble, year: StyleNames.PrizeBrass));
            pickingMode = PickingMode.Ignore;
            Add(_ticket);
            Add(_ends);
            _ticket.RegisterCallback<GeometryChangedEvent>(_ => FitTheBoard());
            _ends.RegisterCallback<GeometryChangedEvent>(_ => FitTheBoard());
        }

        private static WordPlate PlateOf(WordPlate plate, PlateTone tone, string word)
        {
            plate.SetTone(tone);
            plate.Word = word;
            return plate;
        }

        /// <summary>The board ends over the sentence, or over the foot of the paper it hangs before.</summary>
        private void FitTheBoard() => _ticket.KeepTheBoardOver(_liesOpen ? _ticket.layout.height : _ends.layout.yMin - OverTheSentence - _ticket.layout.yMin);
    }
}
