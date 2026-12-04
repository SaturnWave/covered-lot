using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;

namespace CoveredLot.Client
{
    /// <summary>
    /// The stall clock's hooks on the design's screens (P12 item 8, after the design's merge). Every touch of the play
    /// screen that is no move, mark or Insight (<see cref="PlayView.PlayTouched"/>: every press on a piece while the level
    /// is in play, whatever it then does, Insight's picking or Mark switched on or off, a ledger pill, the mark sheet opened
    /// or closed with DONE) touches the session in play (GameSession.Touched). The Rules view's cover of a level in play
    /// (<see cref="ScreenHost.PlayCovered"/>) holds the play clock while it lasts (FrontPlayClock.BoardCovered) and touches
    /// the session as it opens and as it closes, Back being a touch too: with the clock held, the closing's touch lands on
    /// the play time of the opening's. The mark sheet is the pencil wheel, a tool of play: it covers nothing. A
    /// move, a mark and an Insight touch the session themselves. GameRoot connects the hooks once, with the play data's
    /// clock.
    /// </summary>
    public sealed class StallHooks
    {
        private readonly Navigator _navigator;
        private readonly FrontPlayClock _clock;

        private StallHooks(Navigator navigator, FrontPlayClock clock)
        {
            _navigator = navigator;
            _clock = clock;
        }

        /// <summary>Connects the hooks to the host's screens, for the sessions its navigator plays and the play clock they read.</summary>
        public static void Connect(ScreenHost host, FrontPlayClock clock)
        {
            var hooks = new StallHooks(host.Navigator, clock);
            host.Play.PlayTouched += hooks.Touched;
            host.PlayCovered += hooks.Covered;
        }

        /// <summary>The play screen was touched: the session in play, if any, takes the touch.</summary>
        private void Touched()
        {
            if (_navigator.Screen is AppScreen.Playing playing)
            {
                playing.Session.Touched();
            }
        }

        /// <summary>The Rules view came over the level in play, or Back took it away.</summary>
        private void Covered(bool covered)
        {
            _clock.BoardCovered(covered);
            Touched();
        }
    }
}
