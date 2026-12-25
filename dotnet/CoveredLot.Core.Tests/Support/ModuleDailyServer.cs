using System;
using System.Collections.Generic;
using CoveredLot.Core;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLotCloud;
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
        /// <summary>The player whose phone it is.</summary>
        public const string Player = "player-of-the-test";

        /// <summary>A call of GetDaily that only looks, as <see cref="Calls"/> tells it.</summary>
        public const string Look = "GetDaily to look";

        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(3));

        /// <param name="now">What the server's clock reads.</param>
        public ModuleDailyServer(DateTimeOffset now) => Now = now;

        /// <summary>What the server's clock reads at the next calls.</summary>
        public DateTimeOffset Now { get; set; }

        /// <summary>The phone's line to the server, which the league's calls go over too (<see cref="ModuleLeagueServer"/>).</summary>
        public PhoneLine Line { get; } = new();

        /// <summary>The Cloud Save the daily is kept in, whose records the league counts.</summary>
        public MemoryDailyCloud Cloud { get; } = new();

        /// <inheritdoc cref="PhoneLine.IsOffline"/>
        public bool IsOffline
        {
            get => Line.IsOffline;
            set => Line.IsOffline = value;
        }

        /// <inheritdoc cref="PhoneLine.LosesAnswers"/>
        public bool LosesAnswers
        {
            get => Line.LosesAnswers;
            set => Line.LosesAnswers = value;
        }

        /// <inheritdoc cref="PhoneLine.HoldsAnswers"/>
        public bool HoldsAnswers
        {
            get => Line.HoldsAnswers;
            set => Line.HoldsAnswers = value;
        }

        /// <inheritdoc cref="PhoneLine.Calls"/>
        public List<string> Calls => Line.Calls;

        /// <summary>Puts the board into the pool for the day, such as "2026-12-17".</summary>
        public void Pool(string day, PoolBoard board) => Cloud.Pool(DayOf(day), board);

        /// <summary>The first tries of other players on the day, which its figures count.</summary>
        public void OthersPlayed(string day, params DailyResult[] results) =>
            Cloud.ChangePart(DayOf(day), PartNumber.Of(0), part =>
            {
                foreach (DailyResult result in results)
                {
                    part = part.WithOneMoreOpened().With(result);
                }

                return part;
            });

        /// <summary>The answer that has waited longest comes.</summary>
        public void LetOneAnswerCome() => Line.LetOneAnswerCome();

        public void GetDaily(Action<Option<DailyAnswer>> answered) =>
            Line.Ask(ModuleCall.GetDailyFunction, () => PhoneLine.Read(DailyAnswerJson.ReadDaily(PhoneLine.Reply(Module().OpenAsync().GetAwaiter().GetResult()))), answered);

        public void LookAtDaily(Action<Option<DailyAnswer>> answered) =>
            Line.Ask(Look, () => PhoneLine.Read(DailyAnswerJson.ReadDaily(PhoneLine.Reply(Module().LookAsync().GetAwaiter().GetResult()))), answered);

        public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered)
        {
            string text = RecordJson.Write(record, ExitJson.Instance);
            Line.Ask(
                ModuleCall.SubmitDailyFunction,
                () => PhoneLine.Read(DailyAnswerJson.ReadRecordAnswer(PhoneLine.Reply(Module().SubmitAsync(text).GetAwaiter().GetResult()))),
                answered);
        }

        private ModuleLot Module() => new(Cloud.StoreOf(Player), new FixedTimeProvider(Now), _spread);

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
