using System;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit.Sdk;
using ModuleLeague = CoveredLotCloud.League;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The game's module on Unity Cloud as the phone's league meets it, run in memory beside the daily's
    /// (<see cref="ModuleDailyServer"/>), over the same phone's line and clock and on the same player's counted days: each
    /// call goes through the module's own code (<see cref="ModuleLeague"/>, <see cref="PlayerBadges"/>), and its answer comes
    /// back through the reply's JSON, as the phone reads it.
    /// </summary>
    internal sealed class ModuleLeagueServer : ILeagueServer
    {
        private const string Player = ModuleDailyServer.Player;

        private readonly ModuleDailyServer _daily;
        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(3));
        private readonly LeagueNames _names = new(_ => 7);

        public ModuleLeagueServer(ModuleDailyServer daily)
        {
            _daily = daily;
            Cloud = new MemoryLeagueCloud(daily.Cloud);
        }

        /// <summary>The Cloud Save the league is kept in.</summary>
        public MemoryLeagueCloud Cloud { get; }

        /// <summary>Another player of the week and the month: their counted day, and the call that puts them into the groups.</summary>
        public void Joins(string player, string day, DailyResult result)
        {
            DailyDay counted = DailyDay.Parse(day).TryGet(out DailyDay read) ? read : throw new XunitException(day + " is no day.");
            _daily.Cloud.ChangeRecord(player, record => record.Opening(counted).Counting(counted, result));
            _ = LeagueOf(player).GetAsync(withMonth: false).GetAwaiter().GetResult();
        }

        public void GetLeague(bool withMonth, Action<Option<LeagueAnswer>> answered) => _daily.Line.Ask(
            ModuleCall.GetLeagueFunction + (withMonth ? " with the month" : string.Empty),
            () => PhoneLine.Read(LeagueAnswerJson.ReadLeague(PhoneLine.Reply(LeagueOf(Player).GetAsync(withMonth).GetAwaiter().GetResult()))),
            answered);

        public void LeaveLeague(Action<bool> answered) => _daily.Line.Ask(
            ModuleCall.LeaveLeagueFunction,
            () =>
            {
                LeagueOf(Player).LeaveAsync().GetAwaiter().GetResult();
                return true;
            },
            answer => answered(answer.HasValue));

        public void ChooseSign(Option<PlayerSign> sign, Action<bool> answered) => _daily.Line.Ask(
            ModuleCall.ChooseSignFunction + " " + LeagueAnswerJson.ChoiceOf(sign),
            () =>
            {
                Keep(sign);
                return true;
            },
            answer => answered(answer.HasValue));

        /// <summary>The module keeps the sign over the duels' store, which holds the same league record as the league's does.</summary>
        private void Keep(Option<PlayerSign> sign)
        {
            var store = new MemoryDuelCloud();
            store.WriteLeagueRecord(Player, Cloud.RecordOf(Player));
            new PlayerBadges(store, Player, _names).ChooseSignAsync(LeagueAnswerJson.ChoiceOf(sign)).GetAwaiter().GetResult();
            Cloud.ChangeRecord(Player, _ => store.LeagueRecordOf(Player));
        }

        private ModuleLeague LeagueOf(string player) => new(Cloud, player, new FixedTimeProvider(_daily.Now), _spread, _names);
    }

    /// <summary>The player's league, kept in memory as its text, so that every read goes through the text as on the phone.</summary>
    internal sealed class MemoryLeagueBooks : ILeagueBooks
    {
        /// <summary>The text of the book kept; None before the first write.</summary>
        public Option<string> Kept { get; set; }

        public Option<LeagueBook> Read()
        {
            if (!Kept.TryGet(out string? text))
            {
                return Option.None<LeagueBook>();
            }

            return LeagueBookJson.Read(text) is FileLoadResult<LeagueBook>.Loaded loaded
                ? Option.Some(loaded.Value)
                : throw new XunitException("The kept book does not read: " + text);
        }

        public void Write(LeagueBook book) => Kept = Option.Some(LeagueBookJson.Write(book));
    }
}
