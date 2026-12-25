using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Surveys;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of when the game last asked whose fault a fail was, in memory, with every book written, in order.</summary>
    internal sealed class MemorySurveyBooks : ISurveyBooks
    {
        private Option<SurveyBook> _kept;

        public List<SurveyBook> Written { get; } = new();

        public Option<SurveyBook> Read() => _kept;

        public void Write(SurveyBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }

    /// <summary>What the survey's desk draws for a fail in each second, as one with nothing asked yet answers.</summary>
    internal static class SurveyDraws
    {
        /// <summary>The seconds from this one on in which a fail is drawn, or those in which none is.</summary>
        public static IEnumerable<UtcInstant> From(UtcInstant start, bool drawn) => Enumerable.Range(0, 24 * 60 * 60)
            .Select(second => new UtcInstant(start.UnixSeconds + second))
            .Where(moment => new SurveyDesk(new MemorySurveyBooks(), () => moment).AsksAfterAFailOf(SurveyDesk.FirstLevel) == drawn);
    }
}
