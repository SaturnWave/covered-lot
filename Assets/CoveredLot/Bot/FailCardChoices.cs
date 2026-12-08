using System.Collections;
using CoveredLot.Core;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The choices on a fail's card, as a player makes them, each through its plate. When the survey asks whose fault the
    /// fail was, which it does for a player whose play data is logged, the choice waits for its answer, and the bot gives it.
    /// </summary>
    internal static class FailCardChoices
    {
        /// <summary>RETRY: the level again from its start, in a new session.</summary>
        public static IEnumerator Retry(BotPlayer bot, SelfBlameAnswer answer)
        {
            yield return bot.Press(Copy.Caps(Copy.Retry));
            yield return AnswerTheSurvey(bot, answer);
        }

        private static IEnumerator AnswerTheSurvey(BotPlayer bot, SelfBlameAnswer answer)
        {
            if (!bot.Stopped && bot.Game.Shown() == ShownScreen.SurveyCard)
            {
                yield return bot.Press(Copy.Caps(Copy.SurveyAnswer(answer)));
            }
        }
    }
}
