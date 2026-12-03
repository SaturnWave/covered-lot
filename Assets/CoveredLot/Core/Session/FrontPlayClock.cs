using System;
using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The game's play clock (P12 item 8): the time a steady clock, which the Client reads, has run while the game was in
    /// front, focused and not paused, with the board in view. So the times a record keeps and the idle time a stall counts
    /// are the player's own: the clock stands still in the background, under the notification shade (the P13 rehearsal's
    /// note on stalls), and while a view that hides the board covers it, such as the Rules view over a level in play,
    /// which the screens tell (<see cref="BoardCovered"/>). It runs from the moment it is made, the game being in front
    /// then. The steady clock must only go forward, as Stopwatch does, for the play time never to go back; a reading
    /// before the run began counts as no time.
    /// </summary>
    public sealed class FrontPlayClock : IPlayClock
    {
        /// <summary>The steady clock's reading in milliseconds, which only goes forward.</summary>
        private readonly Func<long> _steadyMs;

        /// <summary>The play time of the runs that have stopped.</summary>
        private long _banked;

        /// <summary>The steady reading when the clock last started running; read only while it runs.</summary>
        private long _runningSince;

        private bool _focused = true;

        private bool _paused;

        private bool _covered;

        /// <param name="steadyMs">Reads the steady clock in milliseconds.</param>
        public FrontPlayClock(Func<long> steadyMs)
        {
            _steadyMs = steadyMs;
            _runningSince = steadyMs();
        }

        public ElapsedMs Elapsed => new ElapsedMs(IsRunning ? _banked + SinceStart(_steadyMs()) : _banked);

        /// <summary>The game gained or lost the focus: while it has none, the clock stands still.</summary>
        public void Focused(bool focused) => Follow(focused, _paused, _covered);

        /// <summary>The game was paused, in the background, or came back: while it is paused, the clock stands still.</summary>
        public void Paused(bool paused) => Follow(_focused, paused, _covered);

        /// <summary>
        /// A view that hides the board came over it, the Rules view over a level in play, or every such view over it
        /// closed: while the board is covered, the clock stands still. The design's mark sheet is the pencil wheel, a tool
        /// of play that covers nothing in this sense. It is one flag for all those views, not a count: the screens tell it
        /// whether any covers the board whenever that changes, so one closing under another does not start the clock.
        /// </summary>
        public void BoardCovered(bool covered) => Follow(_focused, _paused, covered);

        private bool IsRunning => _focused && !_paused && !_covered;

        private void Follow(bool focused, bool paused, bool covered)
        {
            long now = _steadyMs();
            if (IsRunning)
            {
                _banked += SinceStart(now);
            }

            _focused = focused;
            _paused = paused;
            _covered = covered;
            if (IsRunning)
            {
                _runningSince = now;
            }
        }

        private long SinceStart(long now) => Math.Max(0, now - _runningSince);
    }
}
