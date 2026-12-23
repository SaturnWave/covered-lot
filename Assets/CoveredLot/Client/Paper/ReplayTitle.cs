using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The plate over a replay (docs/design-q198/pick/replay.html): the name of the player whose try it is, with their sign
    /// after it, and what the try came to. A wide window has it as a board with each word of the name on a line of its own;
    /// the others have it in the page's bar.
    /// </summary>
    public sealed class ReplayTitle : PlateButton
    {
        public ReplayTitle(ReplayTitlePicture title, WindowShape window)
            : base(chamfer: 8, depth: 5, clicked: null)
        {
            AddToClassList(StyleNames.ReplayTitle);
            SetTone(PlateTone.Panel);
            Face.Add(new FittedBox(StyleNames.ReplayNamePlace, NameOf(title, window)));
            Face.Add(ResultOf(title));
        }

        private static VisualElement NameOf(ReplayTitlePicture title, WindowShape window)
        {
            ReadOnlyArray<string> lines = window.Ticket == TicketForm.Wide ? title.NameLines : ReadOnlyArray.Of(title.Name);
            VisualElement name = Classed.Element(StyleNames.ReplayName, PickingMode.Ignore);
            for (int index = 0; index < lines.Count - 1; index++)
            {
                name.Add(PaperText.Print(StyleNames.ReplayNameLine, lines[index]));
            }

            VisualElement last = Classed.Box(StyleNames.ReplayNameEnd, PaperText.Print(StyleNames.ReplayNameLine, lines[lines.Count - 1]));
            if (title.Sign.TryGet(out Icon sign))
            {
                VisualElement figure = LeaguePrint.SignFigure(sign, SignSizeIn(window));
                figure.AddToClassList(StyleNames.ReplaySign);
                last.Add(figure);
            }

            name.Add(last);
            return name;
        }

        /// <summary>The bays the try needed, or that it was not solved, and the lot's par beside it.</summary>
        private static VisualElement ResultOf(ReplayTitlePicture title)
        {
            VisualElement result = Classed.Box(StyleNames.ReplayResult, PaperText.Print(StyleNames.ReplayTry, title.Try));
            if (title.Par.TryGet(out string? par))
            {
                result.Add(PaperText.Print(StyleNames.ReplayPar, par));
            }

            return result;
        }

        private static float SignSizeIn(WindowShape window) => window.Ticket switch
        {
            TicketForm.Wide => 58f,
            TicketForm.Square => 26f,
            _ => 20f,
        };
    }
}
