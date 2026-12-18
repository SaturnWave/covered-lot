using System;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A player's result in a closed league period (docs/league-server.md): the period's kind and key, the player's final
    /// place, how many players the group ranked, the player's points, and the place's band as the close gave it. The
    /// module writes it into the player's league record when it closes the group, and GetLeague answers it once.
    /// </summary>
    public sealed class LeagueResult
    {
        public LeagueResult(LeagueKind kind, string period, LeaguePlace place, int size, LeaguePoints points, LeagueBand band)
        {
            if (place.Value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(place), "A result has a place, which counts from 1.");
            }

            if (size < place.Value)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "A group ranks at least as many players as its last place.");
            }

            Kind = kind;
            Period = period;
            Place = place;
            Size = size;
            Points = points;
            Band = band;
        }

        public LeagueKind Kind { get; }

        /// <summary>The period's key: a week's Monday, yyyy-MM-dd, or a month, yyyy-MM.</summary>
        public string Period { get; }

        public LeaguePlace Place { get; }

        /// <summary>How many players the group ranked at its close.</summary>
        public int Size { get; }

        public LeaguePoints Points { get; }

        public LeagueBand Band { get; }
    }
}
