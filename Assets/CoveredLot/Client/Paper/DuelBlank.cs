using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What stands in place of the list before the player's first duel is over (docs/design-q198/pick/duel.html, ".blank"):
    /// one ticket that is not printed yet, which fills the room, with the same covered lot on both its halves. The halves lie
    /// side by side, or on a square window, whose pane is high, one over the other.
    /// </summary>
    internal static class DuelBlank
    {
        public static VisualElement Of(Ink ink, DuelsPicture duels)
        {
            VisualElement head = Classed.Box(StyleNames.DuelBlankHead, PaperText.Print(StyleNames.DuelBlankSay, duels.NoResults));
            VisualElement mine = Classed.Box(StyleNames.DuelBlankHalf, CoveredLotFigure.StillToCome(ink));
            VisualElement theirs = Classed.Box(StyleNames.DuelBlankHalf, CoveredLotFigure.StillToCome(ink));
            var paper = new TicketPaper(ink, PaperCut.Large, StyleNames.DuelBlank) { NotchesInside = false };
            paper.Add(head);
            paper.Add(Classed.Box(StyleNames.DuelBlankHalves, mine, theirs, new InkPlate(ink, StyleNames.DuelBlankTo, duels.To, corner: 5f)));
            paper.MakeOf(head, mine, theirs);
            return paper;
        }
    }
}
