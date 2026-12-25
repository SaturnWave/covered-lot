using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Surveys;
using CoveredLot.Core.Tests.Support;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// After which fails a player of the store's version is asked whose fault they were (SurveyDesk; Q121): about one in ten,
    /// from Level 12 on, and at most once a UTC day, whether or not the game was started again on it.
    /// </summary>
    public sealed class SurveyDeskTests
    {
        private const long Day = 24 * 60 * 60;

        /// <summary>2026-12-23 00:00 UTC.</summary>
        private static readonly UtcInstant Morning = new(1_797_984_000);

        private readonly MemorySurveyBooks _books = new();

        private UtcInstant _now = Morning;

        [Fact]
        public void About_one_fail_in_ten_is_followed_by_the_question()
        {
            SurveyDesk desk = Desk();

            // One fail a day, each a second later than the day before, so that the day's limit holds none back.
            int asked = Enumerable.Range(0, 10_000).Count(day => AsksAt(desk, new UtcInstant(Morning.UnixSeconds + (day * (Day + 1))), 12));

            Assert.Equal(100, SurveyDesk.Rate.Value);
            Assert.InRange(asked, 900, 1_100);
            Assert.Equal(asked, _books.Written.Count);
        }

        [Fact]
        public void No_fail_of_a_level_before_Level_12_is_drawn()
        {
            SurveyDesk desk = Desk();
            UtcInstant[] drawn = SurveyDraws.From(Morning, drawn: true).Take(11).ToArray();

            Assert.All(drawn.Select((moment, before) => AsksAt(desk, moment, before + 1)), Assert.False);
            Assert.Empty(_books.Written);
            Assert.True(AsksAt(desk, drawn[^1], 12));
        }

        [Fact]
        public void A_fail_that_is_not_drawn_leaves_the_day_s_question_for_a_later_one()
        {
            SurveyDesk desk = Desk();
            UtcInstant passedOver = SurveyDraws.From(Morning, drawn: false).First();

            Assert.False(AsksAt(desk, passedOver, 40));
            Assert.Empty(_books.Written);
            Assert.True(AsksAt(desk, SurveyDraws.From(passedOver, drawn: true).First(), 40));
        }

        [Fact]
        public void The_question_comes_once_a_day_and_the_next_day_again()
        {
            SurveyDesk desk = Desk();
            UtcInstant[] today = SurveyDraws.From(Morning, drawn: true).Take(50).ToArray();
            UtcInstant tomorrow = SurveyDraws.From(new UtcInstant(Morning.UnixSeconds + Day), drawn: true).First();

            bool[] answers = today.Append(tomorrow).Select(moment => AsksAt(desk, moment, 12)).ToArray();

            Assert.True(answers[0]);
            Assert.All(answers[1..^1], Assert.False);
            Assert.True(answers[^1]);
            Assert.Equal(new[] { today[0], tomorrow }, _books.Written.Select(book => book.LastAsked));
        }

        [Fact]
        public void A_game_started_again_knows_that_it_has_asked_today()
        {
            UtcInstant[] today = SurveyDraws.From(Morning, drawn: true).Take(2).ToArray();
            Assert.True(AsksAt(Desk(), today[0], 12));

            Assert.False(AsksAt(Desk(), today[1], 12));
        }

        private SurveyDesk Desk() => new(_books, () => _now);

        private bool AsksAt(SurveyDesk desk, UtcInstant moment, int level)
        {
            _now = moment;

            return desk.AsksAfterAFailOf(new LevelNumber(level));
        }
    }
}
