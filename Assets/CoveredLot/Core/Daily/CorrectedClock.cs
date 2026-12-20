using System;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The UTC time as well as the phone knows it: its own clock, put right by the server's, which each answer tells. The
    /// Daily Lot's day is the server's (E1), so a phone whose clock is hours out still shows the right day once it has had
    /// an answer. The correction is kept in memory only, since a phone's clock may be set right at any time.
    /// </summary>
    public sealed class CorrectedClock
    {
        private readonly Func<UtcInstant> _phone;

        /// <summary>The seconds the server's clock was ahead of the phone's at the last answer; below zero when it was behind.</summary>
        private long _serverAheadSeconds;

        public CorrectedClock(Func<UtcInstant> phone) => _phone = phone;

        public UtcInstant Now => new(Math.Max(0, _phone().UnixSeconds + _serverAheadSeconds));

        /// <summary>The server's clock has just read this.</summary>
        public void ServerSaid(UtcInstant now) => _serverAheadSeconds = now.UnixSeconds - _phone().UnixSeconds;
    }
}
