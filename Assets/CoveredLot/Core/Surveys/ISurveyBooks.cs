using PuzzleCore;

namespace CoveredLot.Core.Surveys
{
    /// <summary>Where the phone keeps when it last asked whose fault a fail was (<see cref="SurveyBook"/>).</summary>
    public interface ISurveyBooks
    {
        /// <summary>The book kept; None before the first question, or when it does not read.</summary>
        Option<SurveyBook> Read();

        void Write(SurveyBook book);
    }
}
