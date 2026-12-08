using System.Collections.Generic;
using System.IO;
using CoveredLot.Client;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient.Analytics;

namespace CoveredLot.Bot
{
    /// <summary>
    /// What the play data's outbox in a leg's folder has told: the survey's answers, in the order told, as its self_blame
    /// events name them. A tester who sends keeps the outbox beside the save; its batches leave it only when the app goes
    /// to the background, which no leg does.
    /// </summary>
    internal static class PlayDataTold
    {
        /// <summary>The member of a self_blame event that names the answer, as the shared analytics schema writes it.</summary>
        private const string AnswerMember = "answer";

        /// <summary>The answers the outbox's self_blame events name, in order; None when the folder holds no outbox the game can read.</summary>
        public static Option<IReadOnlyList<string>> SurveyAnswers(string folder)
        {
            string path = Path.Combine(folder, PlayDataKeeper.OutboxFileName);
            if (!File.Exists(path) || !(OutboxText.Read(File.ReadAllText(path)) is FileLoadResult<Outbox>.Loaded loaded))
            {
                return Option.None<IReadOnlyList<string>>();
            }

            string selfBlame = EventWords.Of(EventName.SelfBlame);
            var answers = new List<string>();
            foreach (OutboxBatch batch in loaded.Value.Batches)
            {
                foreach (JsonObject item in batch.Events)
                {
                    if (item.Find(AnalyticsEvent.NameMember) is JsonString name && name.Value == selfBlame)
                    {
                        answers.Add(item.Find(AnswerMember) is JsonString answer ? answer.Value : "(none)");
                    }
                }
            }

            return Option.Some<IReadOnlyList<string>>(answers);
        }
    }
}
