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
    /// The rule by pencil marks is provisional: the user has yet to choose between the cover's pencil marks, its own tags
    /// and no narrowing at all, and the choice must be settled before P12 item 9's first upload. <see cref="LeavesOpen"/>
    /// is the one place the choice changes.
    /// </remarks>
    public static class LedgerHighlight
    {
        /// <summary>
        /// The vehicles the board marks for the colour, in PieceId order: those the session shows covered whose pencil
        /// marks leave the colour open, while one of the covers has the colour; none otherwise.
        /// </summary>
        public static ReadOnlyArray<PieceId> CoversOf(GameSession session, ColourId colour)
        {
            LotLevel level = session.Entry.Level;
            var covers = new List<PieceId>();
            bool aCoverHasTheColour = false;
            for (int index = 0; index < level.VehicleCount; index++)
            {
                var piece = new PieceId((byte)index);
                if (!session.IsShownCovered(piece))
                {
                    continue;
                }

                aCoverHasTheColour |= level.VehicleOf(piece).Colour == colour;
                if (LeavesOpen(session, piece, colour))
                {
                    covers.Add(piece);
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
