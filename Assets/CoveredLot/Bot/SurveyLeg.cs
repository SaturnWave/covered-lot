using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The survey leg (P12 item 8): the tester at Level 5 who sends play data, whom the survey asks whose fault a fail was
    /// once they have chosen on its card. Each answer is given once after RETRY, My mistake, Unfair and I didn't know: each
    /// must make the choice it waited on, a new attempt, and be told to the play data's outbox as self_blame with its
    /// answer. SKIP makes the choice and tells nothing. The free spare taken on a near miss waits for the survey too, and
    /// so does the leave card's HOME, which keeps the level for later; the outbox keeps every answer after the app starts
    /// again.
    /// </summary>
    internal static class SurveyLeg
    {
        private static readonly LevelNumber Five = new(5);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Survey, folder, BotStart.SendingTesterAtLevelFive);
            if (!HomeCheck.Offers(bot, Five, "at the start"))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            var told = new List<SelfBlameAnswer>();
            int attempt = 1;
            foreach (SelfBlameAnswer answer in Copy.SurveyAnswers)
            {
                yield return LevelPlay.ToAFail(bot, attempt++, WantedFail.NoNearMiss);
                yield return FailCardChoices.RetryReplying(bot, Copy.SurveyAnswer(answer));
                told.Add(answer);
                Told(bot, told, "after the answer \"" + Copy.SurveyAnswer(answer) + "\"");
            }

            yield return LevelPlay.ToAFail(bot, attempt++, WantedFail.NoNearMiss);
            yield return FailCardChoices.RetryReplying(bot, Copy.Skip);
            Told(bot, told, "after SKIP");

            yield return LevelPlay.ToAFail(bot, attempt, WantedFail.NearMiss);
            yield return FailCardChoices.TakeTheFreeSpare(bot);
            told.Add(FailCardChoices.AnswerAtAnOffer);
            Told(bot, told, "after the free spare was taken");
            yield return LevelPlay.OneMoveOn(bot, attempt++);
            yield return bot.PressTheTopBarsRestart();

            yield return LevelPlay.ToAFail(bot, attempt, WantedFail.NoNearMiss);
            yield return FailCardChoices.Leave(bot);
            yield return bot.Press(Copy.Caps(Copy.Home));
            yield return FailCardChoices.AnswerTheSurvey(bot, SelfBlameAnswer.Unfair);
            told.Add(SelfBlameAnswer.Unfair);
            yield return HomeCheck.OffersKept(bot, Five, "after a fail of Level 5 was left for later,");
            Told(bot, told, "after the app started again");
        }

        /// <summary>Records a failed check unless the outbox tells the answers, in order, and no other.</summary>
        private static void Told(BotPlayer bot, IReadOnlyList<SelfBlameAnswer> answers, string when)
        {
            if (bot.Stopped)
            {
                return;
            }

            if (!PlayDataTold.SurveyAnswers(bot.Folder).TryGet(out IReadOnlyList<string>? told))
            {
                bot.Fail("play data", when + " the leg's folder holds no outbox the game can read");
                return;
            }

            List<string> expected = answers.Select(answer => EventWords.Of(answer)).ToList();
            if (!told.SequenceEqual(expected))
            {
                bot.Fail("survey", when + " the outbox tells the answers [" + string.Join(", ", told) + "], not [" + string.Join(", ", expected) + "]");
            }
        }
    }
}
