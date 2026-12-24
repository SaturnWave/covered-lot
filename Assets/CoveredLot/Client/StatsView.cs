using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Stats;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The page of the player's stats (Q101; docs/design-q198/pick/stats.html): one ticket under the bar. It lies over the
    /// settings, whose plate opens it, and its way back leads there again. It shows the stats as they were when it opened, as
    /// nothing changes them while it is there.
    /// </summary>
    public sealed class StatsView : PaperPage
    {
        private readonly PaperBar _bar;
        private readonly VisualElement _body = Classed.Element(StyleNames.ScreenBody, PickingMode.Ignore);
        private Option<StatsPicture> _shown;

        /// <param name="ink">The design's colours.</param>
        /// <param name="leave">Closes the page.</param>
        public StatsView(Ink ink, Action leave)
            : base(ink, StyleNames.Stats)
        {
            _bar = new PaperBar(leave);
            AddToClassList(StyleNames.ScreenPage);

            // The sheet lays the later one on top, as on every page of paper.
            Column.Add(_body);
            Column.Add(_bar);
        }

        public void Show(PlayerStats stats)
        {
            StatsPicture picture = StatsPicture.Of(stats);
            _shown = Option.Some(picture);
            _bar.Title = picture.Title;
            Reprint();
        }

        internal override void Back() => _bar.Back();

        protected override void Reprint()
        {
            if (!_shown.TryGet(out StatsPicture? picture))
            {
                return;
            }

            var ticket = new StatsTicket(Ink, picture, Window.Ticket);
            bool liesOpen = Window.Ticket is TicketForm.Square or TicketForm.Wide;
            _body.Clear();
            _body.Add(liesOpen ? new TicketPlace(StyleNames.StatsPlace, ticket) : ticket);
        }
    }
}
