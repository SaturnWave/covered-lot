using System;
using CoveredLot.Client.Credits;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The page of the credits (Q234; docs/design-q198/pick/settings.html, "credits"): one ticket under the bar. It lies over the
    /// settings, whose plate opens it, and its way back leads there again.
    /// </summary>
    public sealed class CreditsView : PaperPage
    {
        private readonly PaperBar _bar;
        private readonly VisualElement _body = Classed.Element(StyleNames.ScreenBody, PickingMode.Ignore);

        /// <param name="ink">The design's colours.</param>
        /// <param name="leave">Closes the page.</param>
        public CreditsView(Ink ink, Action leave)
            : base(ink, StyleNames.Credits)
        {
            _bar = new PaperBar(leave) { Title = CreditsPicture.OfTheGame.Title };
            AddToClassList(StyleNames.ScreenPage);

            // The sheet lays the later one on top, as on every page of paper.
            Column.Add(_body);
            Column.Add(_bar);
            Reprint();
        }

        internal override void Back() => _bar.Back();

        protected override void Reprint()
        {
            _body.Clear();
            _body.Add(new CreditsTicket(Ink, CreditsPicture.OfTheGame, Window));
        }
    }
}
