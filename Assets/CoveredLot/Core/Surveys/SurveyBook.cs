using SharedClient;

namespace CoveredLot.Core.Surveys
{
    /// <summary>What the phone keeps of the question whose fault a fail was (Q121): when it last asked it. Immutable.</summary>
    public sealed class SurveyBook
    {
        public SurveyBook(UtcInstant lastAsked) => LastAsked = lastAsked;

        /// <summary>When the last fail was drawn for the question, by the phone's clock.</summary>
        public UtcInstant LastAsked { get; }
    }
}
