using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>What came of asking the server for today's lot (<see cref="DailyDesk.AskForToday"/>). Closed set.</summary>
    public abstract class DailyAsk
    {
        private DailyAsk()
        {
        }

        /// <summary>The day's lot is here, with the player's first try at it open.</summary>
        public sealed class Open : DailyAsk
        {
            internal Open(UtcDay day) => Day = day;

            /// <summary>The lot's day, which the server's clock names.</summary>
            public UtcDay Day { get; }
        }

        /// <summary>
        /// The day's lot is here, and the player's first try at it has ended already: the server had counted it and the phone
        /// had lost it, or the phone's clock was ahead of the day it had ended on.
        /// </summary>
        public sealed class Played : DailyAsk
        {
            internal Played(UtcDay day) => Day = day;

            /// <summary>The lot's day, which the server's clock names.</summary>
            public UtcDay Day { get; }
        }

        /// <summary>There is no lot today, or it is not one this version of the game can play.</summary>
        public sealed class NoLot : DailyAsk
        {
            internal NoLot()
            {
            }
        }

        /// <summary>No answer came: the phone is offline, or a service failed.</summary>
        public sealed class NoAnswer : DailyAsk
        {
            internal NoAnswer()
            {
            }
        }
    }
}
