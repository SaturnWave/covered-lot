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
    /// tell the player. Then a cover is marked when its pencil marks leave the colour open: it has no marks, or its marks
    /// hold the colour.
    /// </summary>
    /// <remarks>
    /// The rule by pencil marks is the user's choice (P12 item 4), over the cover's own tags and no narrowing at all: it
    /// shows nothing the player has not worked out, so the board's outlines follow the player's own marks.
    /// <see cref="LeavesOpen"/> is where the rule reads them.
    /// </remarks>
    public static class LedgerHighlight
    {
        /// <summary>
        /// The vehicles the board marks for the colour, in PieceId order: those the session shows covered whose pencil
        /// marks leave the colour open, while one of the covers has the colour; none otherwise.
        /// </summary>
        public static ReadOnlyArray<PieceId> CoversOf(GameSession session, ColourId colour)
        {
            var covers = new List<PieceId>();
            bool aCoverHasTheColour = false;
            foreach (Vehicle vehicle in session.Entry.Level.Vehicles)
            {
                if (!session.IsShownCovered(vehicle.Id))
                {
                    continue;
                }

                aCoverHasTheColour |= vehicle.Colour == colour;
                if (LeavesOpen(session, vehicle.Id, colour))
                {
                    covers.Add(vehicle.Id);
                }
            }

            return aCoverHasTheColour ? ReadOnlyArray.CopyOf(covers) : ReadOnlyArray.Empty<PieceId>();
        }

        /// <summary>Whether the cover may still be the colour by what the player has said of it: it carries no pencil marks, or its marks hold the colour.</summary>
        private static bool LeavesOpen(GameSession session, PieceId cover, ColourId colour)
        {
            MarkedColours marks = session.MarksOn(cover);
            return marks.IsEmpty || marks.Contains(colour);
        }
    }
}
