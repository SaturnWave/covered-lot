using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Prize;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The card of a ground that the Daily Lot has just given the player (Q103, Q222; docs/design-q198/pick/reward.html), shown
    /// once before the day's page: its ticket, the board that hangs from it, and the choice between the new ground and the one
    /// in use. It has no bar, as its two plates are all there is to do; Android's Back is the one that changes nothing.
    /// </summary>
    public sealed class PrizeView : PaperPage
    {
        private readonly Action _use;
        private readonly Action _keep;
        private Option<AppScreen.DailyPrize> _shown;

        public PrizeView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.PrizePage)
        {
            _use = () =>
            {
                navigator.UsePrize();
                screenChanged();
            };
            _keep = () =>
            {
                navigator.LeavePrize();
                screenChanged();
            };
        }

        /// <summary>Shows this prize.</summary>
        public void Show(AppScreen.DailyPrize screen)
        {
            if (!_shown.TryGet(out AppScreen.DailyPrize? shown) || !ReferenceEquals(shown, screen))
            {
                _shown = Option.Some(screen);
                Print(PrizePicture.Of(screen));
            }
        }

        internal override void Back() => _keep();

        protected override void Reprint()
        {
            if (_shown.TryGet(out AppScreen.DailyPrize? shown))
            {
                Print(PrizePicture.Of(shown));
            }
        }

        private void Print(PrizePicture prize)
        {
            Column.Clear();
            Column.Add(new TicketPlace(StyleNames.PrizePlace, new PrizeSheet(Ink, prize, Window, _use, _keep)));
        }
    }
}
