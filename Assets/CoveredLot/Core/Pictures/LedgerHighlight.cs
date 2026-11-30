using System.Collections.Generic;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The ledger highlight (CoveredLot.md, "Input"; P12 item 4): a tap on a pill of the ledger picks its colour, and the
    /// board marks the covers that could still be that colour. A cover can be only while some vehicle of the colour is
    /// still behind a cover nobody has seen, which the ledger and the covers seen so far (lifted, or shown by Insight)
    /// tell the player; then every vehicle the screen shows covered can be.
    /// </summary>
    public static class LedgerHighlight
    {
        /// <summary>
        /// The vehicles the board marks for the colour, in PieceId order: those the session shows covered, while one of
        /// them has the colour; none otherwise.
        /// </summary>
        public static ReadOnlyArray<PieceId> CoversOf(GameSession session, ColourId colour)
        {
            LotLevel level = session.Entry.Level;
            var covers = new List<PieceId>();
            bool aCoverHasTheColour = false;
            for (int index = 0; index < level.VehicleCount; index++)
            {
                var piece = new PieceId((byte)index);
                if (session.IsShownCovered(piece))
                {
                    covers.Add(piece);
                    aCoverHasTheColour |= level.VehicleOf(piece).Colour == colour;
                }
            }

            return aCoverHasTheColour ? ReadOnlyArray.CopyOf(covers) : ReadOnlyArray.Empty<PieceId>();
        }
    }
}
