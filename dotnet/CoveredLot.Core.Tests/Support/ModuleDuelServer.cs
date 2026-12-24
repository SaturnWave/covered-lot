using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using Xunit.Sdk;
using ModuleDuels = CoveredLotCloud.Duels;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The game's module on Unity Cloud as the phone's duels meet it, run in memory: each call goes through the module's own
    /// code (<see cref="ModuleDuels"/>, <see cref="RatingBoard"/>) over a Cloud Save and a pool of boards kept in memory, and
    /// its answer comes back through the reply's JSON, as the phone reads it. The test sets the server's clock and the phone's
    /// line, and has other players play against the phone's.
    /// </summary>
    internal sealed class ModuleDuelServer : IDuelServer
    {
        /// <summary>The player whose phone it is.</summary>
        public const string Player = "player-of-the-test";

        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(0));
        private readonly LeagueNames _names;
        private int _numbersDrawn;
        private int _idsGiven;
        private int _codesGiven;

        /// <param name="now">What the server's clock reads.</param>
        /// <param name="boards">The boards new duels are given, in order.</param>
        public ModuleDuelServer(DateTimeOffset now, IEnumerable<PoolBoard> boards)
        {
            Now = now;
            Pool.Fill(boards);
            _names = new LeagueNames(count => _numbersDrawn++ % count);
        }

        /// <summary>What the server's clock reads at the next calls.</summary>
        public DateTimeOffset Now { get; set; }

        /// <summary>The phone's line to the server.</summary>
        public PhoneLine Line { get; } = new();

        /// <summary>The Cloud Save the duels are kept in.</summary>
        public MemoryDuelCloud Cloud { get; } = new();

        public MemoryDuelPool Pool { get; } = new();

        public void StartDuel(Action<Option<DuelStartAnswer>> answered) =>
            Ask(ModuleCall.StartDuelFunction, duels => duels.StartAsync(), DuelAnswerJson.ReadStart, answered);

        public void CreateFriendDuel(Action<Option<DuelStartAnswer>> answered) =>
            Ask(ModuleCall.CreateFriendDuelFunction, duels => duels.CreateFriendAsync(), DuelAnswerJson.ReadStart, answered);

        public void JoinFriendDuel(FriendCode code, Action<Option<DuelJoinAnswer>> answered) =>
            Ask(ModuleCall.JoinFriendDuelFunction, duels => duels.JoinFriendAsync(code.Text), DuelAnswerJson.ReadJoin, answered);

        public void SubmitDuel(ActionRecord<Exit> record, Action<Option<DuelRecordAnswer>> answered) =>
            Ask(ModuleCall.SubmitDuelFunction, duels => duels.SubmitAsync(TextOf(record)), DuelAnswerJson.ReadRecordAnswer, answered);

        public void GetDuels(Action<Option<DuelsAnswer>> answered) =>
            Ask(ModuleCall.GetDuelsFunction, duels => duels.GetAsync(), DuelAnswerJson.ReadDuels, answered);

        public void GetDuel(DuelId duel, Action<Option<DuelReplaysAnswer>> answered) =>
            Ask(ModuleCall.GetDuelFunction, duels => duels.ReplaysAsync(duel.Hex), DuelAnswerJson.ReadReplays, answered);

        public void BlockOpponent(DuelId duel, Action<Option<DuelBlockAnswer>> answered) =>
            Ask(ModuleCall.BlockOpponentFunction, duels => duels.BlockAsync(duel.Hex), DuelAnswerJson.ReadBlock, answered);

        public void SayLine(DuelId duel, DuelLine line, Action<Option<DuelSayAnswer>> answered) =>
            Ask(ModuleCall.SayLineFunction, duels => duels.SayAsync(duel.Hex, DuelAnswerJson.NameOf(line)), DuelAnswerJson.ReadSay, answered);

        public void GetRatingBoard(Action<Option<RatingBoardAnswer>> answered) => Line.Ask(
            ModuleCall.GetRatingBoardFunction,
            () => PhoneLine.Read(RatingBoardJson.ReadBoard(PhoneLine.Reply(new RatingBoard(Cloud, Player, new FixedTimeProvider(Now)).GetAsync().GetAwaiter().GetResult()))),
            answered);

        /// <summary>Another player's whole rated try, in the duel the server gives them: they solve its lot at par, or fail it.</summary>
        public DuelId PlaysRated(string rival, bool solves)
        {
            DuelStartAnswer answer = Read(DuelsOf(rival).StartAsync(), DuelAnswerJson.ReadStart);
            return Plays(rival, answer is DuelStartAnswer.Playing playing ? playing.Attempt : throw new XunitException(rival + " has no duel to play."), solves);
        }

        /// <summary>Another player opens a rated try, in the duel the server gives them, and has not played it yet.</summary>
        public void Opens(string rival) => _ = Read(DuelsOf(rival).StartAsync(), DuelAnswerJson.ReadStart);

        /// <summary>A friend's whole try in the duel the code leads to: they solve its lot at par, or fail it.</summary>
        public DuelId PlaysWith(string friend, FriendCode code, bool solves)
        {
            DuelJoinAnswer answer = Read(DuelsOf(friend).JoinFriendAsync(code.Text), DuelAnswerJson.ReadJoin);
            return Plays(friend, answer is DuelJoinAnswer.Playing playing ? playing.Attempt : throw new XunitException(friend + " has no duel to play."), solves);
        }

        /// <summary>A friend takes the duel the code leads to, and has not played it yet.</summary>
        public void Takes(string friend, FriendCode code) => _ = Read(DuelsOf(friend).JoinFriendAsync(code.Text), DuelAnswerJson.ReadJoin);

        /// <summary>A friend duel of another player's, whose first try they have sent: its code.</summary>
        public FriendCode Invites(string friend, bool solves)
        {
            DuelStartAnswer answer = Read(DuelsOf(friend).CreateFriendAsync(), DuelAnswerJson.ReadStart);
            DuelId duel = Plays(friend, answer is DuelStartAnswer.Playing playing ? playing.Attempt : throw new XunitException(friend + " has no duel to play."), solves);
            DuelsAnswer theirs = Read(DuelsOf(friend).GetAsync(), DuelAnswerJson.ReadDuels);
            foreach (DuelWaiting waiting in theirs.Waiting)
            {
                if (waiting.Duel.Equals(duel) && waiting.Code.TryGet(out FriendCode? code))
                {
                    return code;
                }
            }

            throw new XunitException("The friend duel has no code.");
        }

        /// <summary>The player's own code calls of another phone, over the same Cloud Save.</summary>
        public ModuleDuels DuelsOf(string player)
        {
            var clock = new FixedTimeProvider(Now);
            return new ModuleDuels(
                Cloud, new DuelPool(Pool, _spread, clock), player, clock, _names, () => Id(++_idsGiven), () => Code(++_codesGiven));
        }

        /// <summary>Another player says the line to their opponent in the duel.</summary>
        public void Says(string rival, DuelId duel, DuelLine line)
        {
            DuelSayAnswer answer = Read(DuelsOf(rival).SayAsync(duel.Hex, DuelAnswerJson.NameOf(line)), DuelAnswerJson.ReadSay);
            if (!(answer is DuelSayAnswer.Said said && said.Line == line))
            {
                throw new XunitException(rival + " has not said the line.");
            }
        }

        /// <summary>The line the opponent of the duel has from the player, as the server would tell them; None when they have none.</summary>
        public Option<DuelLine> HeardBy(string rival, DuelId duel)
        {
            DuelsAnswer theirs = Read(DuelsOf(rival).GetAsync(), DuelAnswerJson.ReadDuels);
            return theirs.Results.OfType<DuelResult.Played>().Single(result => result.Duel.Equals(duel)).Talk.Heard;
        }

        /// <summary>Another player deletes their online data.</summary>
        public void DeletesTheirData(string rival) => new DuelDeletion(Cloud, rival, new FixedTimeProvider(Now)).RunAsync().GetAwaiter().GetResult();

        /// <summary>The cleanup runs, as its schedule has it.</summary>
        public void CleansUp() => new DuelCleanup(Cloud, new FixedTimeProvider(Now)).RunAsync().GetAwaiter().GetResult();

        private static DuelId Id(int number) => DuelId.Parse(number.ToString("x32", CultureInfo.InvariantCulture)).TryGet(out DuelId? id)
            ? id
            : throw new XunitException(number + " makes no duel's id.");

        /// <summary>The code of the number: the number in the code's alphabet, in eight characters.</summary>
        private static FriendCode Code(int number)
        {
            var characters = new char[FriendCode.Length];
            for (int index = characters.Length - 1; index >= 0; index--)
            {
                characters[index] = FriendCode.Alphabet[number % FriendCode.Alphabet.Length];
                number /= FriendCode.Alphabet.Length;
            }

            return FriendCode.Parse(new string(characters)).TryGet(out FriendCode? code) ? code : throw new XunitException("No code.");
        }

        private static string TextOf(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);

        private static TAnswer Read<TSent, TAnswer>(Task<TSent> call, Func<string, FileLoadResult<TAnswer>> read)
            where TSent : class
            where TAnswer : class => PhoneLine.Read(read(PhoneLine.Reply(call.GetAwaiter().GetResult())));

        private DuelId Plays(string player, DuelAttempt attempt, bool solves)
        {
            DuelLot lot = DuelLot.Of(attempt).TryGet(out DuelLot? loaded) ? loaded : throw new XunitException("The duel's board does not load.");
            var session = new GameSession(lot.Entry, PlayMode.Competitive, new ManualClock(0), _ => { });
            if (solves)
            {
                LotPlays.WinAtPar(session);
            }
            else
            {
                LotPlays.Lose(session);
            }

            DuelRecordAnswer answer = Read(DuelsOf(player).SubmitAsync(TextOf(lot.RecordOf(session.Kept.Actions))), DuelAnswerJson.ReadRecordAnswer);
            return answer is DuelRecordAnswer.Refused refused ? throw new XunitException("The server refused the rival's try: " + refused.Reason) : lot.Duel;
        }

        private void Ask<TSent, TAnswer>(
            string function, Func<ModuleDuels, Task<TSent>> call, Func<string, FileLoadResult<TAnswer>> read, Action<Option<TAnswer>> answered)
            where TSent : class
            where TAnswer : class => Line.Ask(function, () => Read(call(DuelsOf(Player)), read), answered);
    }

    /// <summary>The player's book of duels, kept in memory as its text, so that every read goes through the text as on the phone.</summary>
    internal sealed class MemoryDuelBooks : IDuelBooks
    {
        /// <summary>The text of the book kept; None before the first write.</summary>
        public Option<string> Kept { get; set; }

        public Option<DuelBook> Read()
        {
            if (!Kept.TryGet(out string? text))
            {
                return Option.None<DuelBook>();
            }

            return DuelBookJson.Read(text) is FileLoadResult<DuelBook>.Loaded loaded
                ? Option.Some(loaded.Value)
                : throw new XunitException("The kept book does not read: " + text);
        }

        public void Write(DuelBook book) => Kept = Option.Some(DuelBookJson.Write(book));
    }
}
