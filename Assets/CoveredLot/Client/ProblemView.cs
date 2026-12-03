using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The problem screen, which the design does not draw: on the design's backdrop, its one sentence for players and, in a
    /// development build, a line for each problem of the catalogue. No action leaves it.
    /// </summary>
    public sealed class ProblemView : VisualElement
    {
        private readonly BuildKind _build;
        private readonly Ink _ink;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly List<Label> _lines = new();

        public ProblemView(Ink ink, BuildKind build)
        {
            _ink = ink;
            _build = build;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Problems);
            pickingMode = PickingMode.Ignore;
            Label message = Classed.Label(StyleNames.Message);
            message.text = Copy.LevelsNotLoaded;
            _column.Add(message);
            Add(_backdrop);
            Add(_column);
        }

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        public void Show(AppScreen.Problems problems)
        {
            int shown = _build == BuildKind.Development ? problems.List.Count : 0;
            Classed.Resize(_lines, _column, shown, () => Classed.Label(StyleNames.ProblemLine));
            for (int index = 0; index < shown; index++)
            {
                _lines[index].text = Copy.ProblemLine(problems.List[index]);
            }
        }
    }
}
