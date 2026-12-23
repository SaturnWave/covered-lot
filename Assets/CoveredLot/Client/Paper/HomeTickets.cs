using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The tickets over the home's levels (docs/design-q198/pick/home.html, "entries"): the Daily Lot's and the duels', side
    /// by side on a phone, a tall and a wide window and one under the other on a square one. A player who has no duels has the
    /// Daily Lot's alone, with the room of the two, so the home around them stands as it does with both.
    /// </summary>
    public sealed class HomeTickets : VisualElement
    {
        private readonly Ink _ink;
        private readonly Action _showDaily;
        private readonly Action _showDuels;

        /// <param name="showDaily">What a press on the Daily Lot's ticket does: open its page.</param>
        /// <param name="showDuels">What a press on the duels' ticket does: open their page.</param>
        public HomeTickets(Ink ink, Action showDaily, Action showDuels)
        {
            _ink = ink;
            _showDaily = showDaily;
            _showDuels = showDuels;
            AddToClassList(StyleNames.HomeTickets);
            pickingMode = PickingMode.Ignore;
        }

        /// <summary>Prints the tickets anew, in this size.</summary>
        /// <param name="duels">The duels' ticket; None for a player who has no duels.</param>
        public void Show(DailyTicketPicture daily, Option<DuelTicketPicture> duels, TicketForm form)
        {
            Clear();
            if (!duels.TryGet(out DuelTicketPicture? duel))
            {
                Add(HomeTicket.Alone(_ink, daily, form, _showDaily));
                return;
            }

            HomeTicket next = HomeTicket.OfTheDuels(_ink, duel, form, _showDuels);
            next.AddToClassList(StyleNames.HomeTicketNext);
            Add(HomeTicket.OfTheDay(_ink, daily, form, _showDaily));
            Add(next);
        }
    }
}
