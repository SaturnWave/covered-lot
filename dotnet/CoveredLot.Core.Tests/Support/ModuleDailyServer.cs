using System;
using System.Collections.Generic;
using CoveredLot.Core;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using Xunit.Sdk;
using ModuleLot = CoveredLotCloud.DailyLot;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The game's module on Unity Cloud as the phone's Daily Lot meets it, run in memory: each call goes through the module's
    /// own code (<see cref="ModuleLot"/>) over a Cloud Save kept in memory, and its answer comes back through the reply's
    /// JSON, as the phone reads it. The test sets the server's clock, takes the connection away, and can hold the answers
    /// back to let them come later.
    /// </summary>
    internal sealed class ModuleDailyServer : IDailyServer
    {
        private const string Player = "player-of-the-test";

        private readonly MemoryDailyCloud _cloud = new();
        private readonly Queue<Action> _held = new();
        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(3));

        /// <param name="now">What the server's clock reads.</param>
        public ModuleDailyServer(DateTimeOffset now) => Now = now;

        /// <summary>What the server's clock reads at the next calls.</summary>
        public DateTimeOffset Now { get; set; }

        /// <summary>Whether the phone gets no answer, and the server no call, as without a connection.</summary>
        public bool IsOffline { get; set; }

        /// <summary>Whether the server takes the calls but its answers are lost on the way.</summary>
        public bool LosesAnswers { get; set; }

        /// <summary>Whether the answers wait for <see cref="LetOneAnswerCome"/>.</summary>
        public bool HoldsAnswers { get; set; }

        /// <summary>The functions called, in order, whether or not an answer came.</summary>
        public List<string> Calls { get; } = new();

        /// <summary>Puts the board into the pool for the day, such as "2026-12-17".</summary>
        public void Pool(string day, PoolBoard board) => _cloud.Pool(DayOf(day), board);

        /// <summary>The first tries of other players on the day, which its figures count.</summary>
        public void OthersPlayed(string day, params DailyResult[] results) =>
            _cloud.ChangePart(DayOf(day), PartNumber.Of(0), part =>
            {
                foreach (DailyResult result in results)
                {
                    part = part.WithOneMoreOpened().With(result);
                }

                return part;
            });

        /// <summary>The answer that has waited longest comes.</summary>
        public void LetOneAnswerCome() => _held.Dequeue()();

        public void GetDaily(Action<Option<DailyAnswer>> answered)
        {
            Calls.Add(ModuleCall.GetDailyFunction);
            Answer(() => Read(DailyAnswerJson.ReadDaily(Reply(Module().OpenAsync().GetAwaiter().GetResult()))), answered);
        }

        public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered)
        {
            Calls.Add(ModuleCall.SubmitDailyFunction);
            string text = RecordJson.Write(record, ExitJson.Instance);
            Answer(() => Read(DailyAnswerJson.ReadRecordAnswer(Reply(Module().SubmitAsync(text).GetAwaiter().GetResult()))), answered);
        }

        private ModuleLot Module() => new(_cloud.StoreOf(Player), new FixedTimeProvider(Now), _spread);

        private void Answer<T>(Func<T> call, Action<Option<T>> answered)
        {
            Option<T> answer = IsOffline ? Option.None<T>() : Option.Some(call());
            if (LosesAnswers)
            {
                answer = Option.None<T>();
            }

            if (HoldsAnswers)
            {
                _held.Enqueue(() => answered(answer));
            }
            else
            {
                answered(answer);
            }
        }

        /// <summary>The module's answer in Cloud Code's reply, as the phone receives it.</summary>
        private static string Reply(object answer) => "{\"output\":" + JsonConvert.SerializeObject(answer) + "}";

        private static T Read<T>(FileLoadResult<T> read)
            where T : class =>
            read is FileLoadResult<T>.Loaded loaded ? loaded.Value : throw new XunitException("The module's answer does not read as the phone's.");

        private static DailyDay DayOf(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");
    }

    /// <summary>The player's book of Daily Lots, kept in memory as its text, so that every read goes through the text as on the phone.</summary>
    internal sealed class MemoryDailyBooks : IDailyBooks
    {
        /// <summary>The text of the book kept; None before the first write.</summary>
        public Option<string> Kept { get; set; }

        /// <summary>How many times the book was written.</summary>
        public int Writes { get; private set; }

        public Option<DailyBook> Read()
        {
            if (!Kept.TryGet(out string? text))
            {
                return Option.None<DailyBook>();
            }

            return DailyBookJson.Read(text) is FileLoadResult<DailyBook>.Loaded loaded
                ? Option.Some(loaded.Value)
                : throw new XunitException("The kept book does not read: " + text);
        }

        public void Write(DailyBook book)
        {
            Writes++;
            Kept = Option.Some(DailyBookJson.Write(book));
        }
    }
}
