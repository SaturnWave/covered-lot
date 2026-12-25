using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Randomness;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Surveys
{
    /// <summary>
    /// After which fails the game asks a player of the store's version whose fault they were (Q121): after one in ten, drawn
    /// for each fail, from Level 12 on and at most once a UTC day. The navigator asks it as a fail's card shows, and only for a
    /// player who shares how they play.
    /// </summary>
    public sealed class SurveyDesk
    {
        /// <summary>Tells the survey's draws from any others that begin with a moment.</summary>
        private const ulong DrawsOfTheSurvey = 121;

        private readonly ISurveyBooks _books;
        private readonly Func<UtcInstant> _now;

        private Option<SurveyBook> _book;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="now">The phone's clock.</param>
        public SurveyDesk(ISurveyBooks books, Func<UtcInstant> now)
        {
            _books = books;
            _now = now;
            _book = books.Read();
        }

        /// <summary>How many fails in a thousand are drawn: the one number that sets how often the game asks.</summary>
        public static PerMille Rate { get; } = new(100);

        /// <summary>The first level whose fails are drawn from.</summary>
        public static LevelNumber FirstLevel { get; } = new(12);

        /// <summary>
        /// Whether the question follows the fail of this level, whose card shows now. The day's question is spent with a yes: the
        /// book has it before the player can answer, so that a game closed on the card asks no second one.
        /// </summary>
        public bool AsksAfterAFailOf(LevelNumber level)
        {
            UtcInstant now = _now();
            if (level.Value < FirstLevel.Value || HasAskedOn(now.Day) || !IsDrawnAt(now))
            {
                return false;
            }

            var asked = new SurveyBook(now);
            _book = Option.Some(asked);
            _books.Write(asked);

            return true;
        }

        private bool HasAskedOn(UtcDay day) => _book.TryGet(out SurveyBook? book) && book.LastAsked.Day == day;

        /// <summary>
        /// The draw for a fail whose card shows in this second: each second has its own, and nobody picks the second they fail in.
        /// A clock set before 1970 has one draw for all of them.
        /// </summary>
        private static bool IsDrawnAt(UtcInstant moment) =>
            Pcg32.Seeded((ulong)Math.Max(0, moment.UnixSeconds), DrawsOfTheSurvey).NextIndex(1000) < Rate.Value;
    }
}
