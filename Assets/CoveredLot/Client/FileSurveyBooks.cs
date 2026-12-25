using CoveredLot.Core.Surveys;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>When the game last asked whose fault a fail was, as a file on the phone (Q121): covered-lot-survey.json beside the save (<see cref="KeptBook{T}"/>).</summary>
    public sealed class FileSurveyBooks : ISurveyBooks
    {
        public const string FileName = "covered-lot-survey.json";

        private readonly KeptBook<SurveyBook> _book;

        public FileSurveyBooks(string folder) => _book = new KeptBook<SurveyBook>(folder, FileName, "survey", SurveyBookJson.Read, SurveyBookJson.Write);

        public Option<SurveyBook> Read() => _book.Read();

        public void Write(SurveyBook book) => _book.Write(book);
    }
}
