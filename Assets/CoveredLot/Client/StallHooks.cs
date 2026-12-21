using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;

namespace CoveredLot.Client
{
    /// <summary>
    /// The stall clock's hooks on the design's screens (P12 item 8, after the design's merge). Every touch of the play
    /// screen that is no move, mark or Insight (<see cref="PlayView.PlayTouched"/>: every press on a piece while the level
    /// is in play, whatever it then does, Insight's picking or Mark switched on or off, a ledger pill, the mark sheet opened
    /// or closed with DONE) touches the session in play (GameSession.Touched). The cover of a level in play by the Rules
    /// view or the leave card (<see cref="ScreenHost.PlayCovered"/>; P12 item 6) holds the play clock while it lasts
    /// (FrontPlayClock.BoardCovered) and touches the session as it comes and as it goes, Back being a touch too: with the
    /// clock held, the going's touch lands on the play time of the coming's. The mark sheet is the pencil wheel, a tool of
    /// play: it covers nothing. A move, a mark and an Insight touch the session themselves. GameRoot connects the hooks
    /// once, with the play data's clock.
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
            if (_navigator.Screen.SessionInPlay.TryGet(out GameSession? session))
            {
                session.Touched();
            }
        }

        /// <summary>The Rules view or the leave card came over the level in play, or the last of them went.</summary>
        private void Covered(bool covered)
        {
            _clock.BoardCovered(covered);
            Touched();
        }
    }
}
