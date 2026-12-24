using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Validation;
using Xunit;
using Xunit.Sdk;
using ModuleDuels = CoveredLotCloud.Duels;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The duels' server side as its tests call it: three players, a Cloud Save and a pool of Level 1's board kept in
    /// memory, ids and codes given in order, and each call's answer as the text Cloud Code sends, which the phone's reader
    /// must read. The texts an answer should be are written here too, member by member, so that a test compares the whole
    /// answer.
    /// </summary>
    public abstract class DuelServerTests
    {
        private protected const string One = "player-one-of-the-test";
        private protected const string Two = "player-two-of-the-test";
        private protected const string Three = "player-three-of-the-test";

        private protected const string Unknown = "{\"state\":\"unknown\"}";
        private protected const string Blocked = "{\"state\":\"blocked\"}";

        /// <summary>Noon of the test's day, in UTC.</summary>
        private protected static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private protected static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
        private protected static readonly TimeSpan Hour = TimeSpan.FromHours(1);
        private protected static readonly TimeSpan Day = TimeSpan.FromDays(1);
        private protected static readonly TimeSpan Week = TimeSpan.FromDays(7);

        /// <summary>Form A's Level 1, which the sessions play and whose board the pool serves.</summary>
        private protected static readonly Lazy<ListedLevel> LevelOne = new(() => ShippedCatalogue.Listed()[0]);

        private static readonly Lazy<PoolBoard> LevelOneBoard = new(() => PoolBoard.Of(
            ShippedLevels.Text(LevelOne.Value.Presentation.Level.Value), PoolBoards.ParOf(LevelOne.Value.Presentation)));

        private protected static readonly Lazy<ReadOnlyArray<Exit>> LevelOneParPath = new(() =>
            LotSolver.PeakPar(LevelOne.Value.Entry.Level, LevelOne.Value.Entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path through " + CatalogueDescriptions.Entry(LevelOne.Value.Entry) + "."));

        private readonly ScriptedPartSpread _spread = new(PartNumber.Of(0));
        private readonly LeagueNames _names;
        private int _idsGiven;
        private int _codesGiven;
        private int _numbersDrawn;

        private protected DuelServerTests()
        {
            Pool.Fill(Enumerable.Repeat(BoardOne, 16));
            _names = new LeagueNames(count => _numbersDrawn++ % count);
        }

        /// <summary>The Cloud Save every player's calls share.</summary>
        private protected MemoryDuelCloud Cloud { get; } = new();

        /// <summary>The pool the calls take boards from: 16 times Level 1's, unless the test puts another in its place.</summary>
        private protected MemoryDuelPool Pool { get; set; } = new();

        private protected static PoolBoard BoardOne => LevelOneBoard.Value;

        private protected static int Par => BoardOne.Par.Bays.Value;

        private protected static string WonPlay => PlayText("won", Par);

        /// <summary>The first player opens a duel at the moment and sends a win along the par path, which then waits; the record sent.</summary>
        private protected async Task<string> WaitWithAWinAsync(string player, DateTimeOffset at, DuelId expected)
        {
            Assert.Equal(PlayingText(expected, "first", at + Day), await StartAsync(player, at));
            string record = DuelRecordJson(WonAlongTheParPath(), expected);
            Assert.Equal(WaitedText(expected, WonPlay, at), await SubmitAsync(player, at, record));
            return record;
        }

        /// <summary>Duel 1: the first player wins at noon, the second takes it an hour later and fails an hour after that.</summary>
        private protected async Task PlayToAnEndAsync(string first, string second, DateTimeOffset noon)
        {
            _ = await WaitWithAWinAsync(first, noon, Id(1));
            Assert.Equal(PlayingText(Id(1), "second", noon + Hour + Day), await StartAsync(second, noon + Hour));
            Assert.Contains(
                "\"verdict\":\"ended\"", await SubmitAsync(second, noon + 2 * Hour, DuelRecordJson(FailedAlongALosingOrder(), Id(1))), StringComparison.Ordinal);
        }

        /// <summary>Another call of the player opening an attempt of theirs first: its duel's item, and the record that holds it open.</summary>
        private protected void OpenElsewhere(string player, DuelId duel, DateTimeOffset at)
        {
            Cloud.WriteDuel(duel, DuelState.OpenedRated(new DuelSide(player, BadgeOf(player), DuelRatings.Start), at), BoardOne);
            Cloud.ChangeRecord(player, record => record.Opening(new OpenAttempt(duel, DuelSeat.First)));
        }

        /// <summary>
        /// The player opens the friend duel of the number at the moment and sends a win along the par path, which then waits for
        /// a friend with the code of the same number, unless another is given; the record sent.
        /// </summary>
        private protected async Task<string> WaitForAFriendAsync(string player, DateTimeOffset at, int duel, int? code = null)
        {
            Assert.Equal(PlayingText(Id(duel), "first", at + Day, DuelKind.Friend), await CreateFriendAsync(player, at));
            string record = DuelRecordJson(WonAlongTheParPath(), Id(duel));
            string waiting = FriendWaitingText(Id(duel), WonPlay, at, Option.Some(Code(code ?? duel)));
            Assert.Equal("{\"verdict\":\"waiting\",\"waiting\":" + waiting + "}", await SubmitAsync(player, at, record));
            return record;
        }

        /// <summary>Has another call change the player's duel record right before each write that one change of it tries, so that none is taken.</summary>
        private protected void BeatEveryWriteOf(string player)
        {
            for (int write = 1; write <= ModuleDuels.RecordWriteAttempts; write++)
            {
                Cloud.BeforeNextRecordWrite(() => Cloud.ChangeRecord(player, record => record));
            }
        }

        /// <summary>The cleanup run at the moment.</summary>
        private protected Task CleanAsync(DateTimeOffset now) => new DuelCleanup(Cloud, new FixedTimeProvider(now)).RunAsync();

        /// <summary>DeleteMyData's part for the duels, for the player at the moment.</summary>
        private protected Task DeleteDataAsync(string player, DateTimeOffset now) =>
            new DuelDeletion(Cloud, player, new FixedTimeProvider(now)).RunAsync();

        /// <summary>The player's ChooseSign with the sign's name, or "none".</summary>
        private protected Task ChooseSignAsync(string player, string choice) => new PlayerBadges(Cloud, player, _names).ChooseSignAsync(choice);

        private protected async Task<string> StartAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await DuelsOf(player, now).StartAsync()), DuelAnswerJson.ReadStart);

        private protected async Task<string> CreateFriendAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await DuelsOf(player, now).CreateFriendAsync()), DuelAnswerJson.ReadStart);

        private protected async Task<string> JoinFriendAsync(string player, DateTimeOffset now, string code) =>
            Read(AnswerText(await DuelsOf(player, now).JoinFriendAsync(code)), DuelAnswerJson.ReadJoin);

        private protected async Task<string> SubmitAsync(string player, DateTimeOffset now, string record) =>
            Read(AnswerText(await DuelsOf(player, now).SubmitAsync(record)), DuelAnswerJson.ReadRecordAnswer);

        private protected async Task<string> GetAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await DuelsOf(player, now).GetAsync()), DuelAnswerJson.ReadDuels);

        private protected async Task<string> ReplaysAsync(string player, DateTimeOffset now, string duel) =>
            Read(AnswerText(await DuelsOf(player, now).ReplaysAsync(duel)), DuelAnswerJson.ReadReplays);

        private protected async Task<string> BlockAsync(string player, DateTimeOffset now, string duel) =>
            Read(AnswerText(await DuelsOf(player, now).BlockAsync(duel)), DuelAnswerJson.ReadBlock);

        private protected async Task<string> SayAsync(string player, DateTimeOffset now, string duel, string line) =>
            Read(AnswerText(await DuelsOf(player, now).SayAsync(duel, line)), DuelAnswerJson.ReadSay);

        private protected async Task<string> BoardAsync(string player, DateTimeOffset now) =>
            Read(AnswerText(await new RatingBoard(Cloud, player, new FixedTimeProvider(now)).GetAsync()), RatingBoardJson.ReadBoard);

        private protected async Task AssertRefusedAsync(string player, DateTimeOffset now, string record, DuelRefusal reason) =>
            Assert.Equal("{\"verdict\":\"refused\",\"refusal\":\"" + DuelAnswerJson.NameOf(reason) + "\"}", await SubmitAsync(player, now, record));

        private protected ModuleDuels DuelsOf(string player, DateTimeOffset now)
        {
            var clock = new FixedTimeProvider(now);
            return new ModuleDuels(Cloud, new DuelPool(Pool, _spread, clock), player, clock, _names, () => Id(++_idsGiven), () => Code(++_codesGiven));
        }

        /// <summary>The badge the player's league record holds.</summary>
        private protected PlayerBadge BadgeOf(string player) =>
            Cloud.LeagueRecordOf(player).Badge.TryGet(out PlayerBadge badge) ? badge : throw new XunitException(player + " has no name.");

        private protected OpenAttempt OpenOf(string player) =>
            Cloud.RecordOf(player).Open.TryGet(out OpenAttempt? open) ? open : throw new XunitException(player + " has no open attempt.");

        /// <summary>Who plays the duel second, as its item names them.</summary>
        private protected DuelOpponent SecondOf(DuelId duel) =>
            Cloud.StateOf(duel).Second.TryGet(out DuelSide? second) && second.Who.TryGet(out DuelOpponent? who)
                ? who
                : throw new XunitException(duel + " names no second player.");

        private protected string Sent(DuelId duel, DuelSeat seat) =>
            Cloud.SentRecordOf(duel, seat).TryGet(out string? record) ? record : throw new XunitException(duel + " keeps no record of that seat.");

        /// <summary>The phone's reader of the answer reads it: the answer, as text.</summary>
        private protected static string Read<T>(string answer, Func<string, FileLoadResult<T>> read)
            where T : class =>
            read("{\"output\":" + answer + "}") switch
            {
                FileLoadResult<T>.Loaded => answer,
                FileLoadResult<T>.Invalid invalid => throw new XunitException(
                    answer + " does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
                var other => throw new XunitException(answer + " reads as " + other.GetType().Name + "."),
            };

        /// <summary>A rating that changed once from the start rating at the moment, against a player at the start rating.</summary>
        private protected static DuelRating After(DuelOutcome outcome, DateTimeOffset at) =>
            DuelRatings.After(DuelRatings.Start, Option.None<DateTimeOffset>(), Glicko2Game.Against(DuelRatings.Start, outcome), at);

        /// <summary>A record of a player rated so, settled, whose rating last changed at the moment.</summary>
        private protected static DuelRecord Rated(int value, DateTimeOffset changed) => Rated(value, changed, 60, Badges.Of(1, 1));

        /// <summary>A record of a player rated so with the deviation, whose rating last changed at the moment, in a duel they played under the badge.</summary>
        private protected static DuelRecord Rated(int value, DateTimeOffset changed, double deviation, PlayerBadge badge) => DuelRecord.FromJson(JObject.Parse(
            "{\"v\":1,\"rating\":{\"value\":" + N(value) + ".0,\"deviation\":" + deviation.ToString("0.0", CultureInfo.InvariantCulture)
            + ",\"volatility\":0.06},\"changed\":" + changed.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
            + "," + BadgeText(badge, "name", "sign") + ",\"waiting\":[],\"results\":[],\"blocked\":[]}"));

        /// <summary>The members a badge is written in: the name's two numbers, and the sign's name when one stands beside it.</summary>
        private protected static string BadgeText(PlayerBadge badge, string nameMember, string signMember) =>
            "\"" + nameMember + "\":[" + N(badge.Name.First) + "," + N(badge.Name.Second) + "]"
            + (badge.Sign.TryGet(out PlayerSign sign) ? ",\"" + signMember + "\":\"" + LeagueAnswerJson.NameOf(sign) + "\"" : string.Empty);

        private protected static (int Before, int After) ChangeOf(KeptDuel kept) =>
            kept.Rating.TryGet(out DuelRatingChange change) ? (change.Before, change.After) : throw new XunitException(kept.Duel + " changed no rating.");

        private protected RatingValue RatingOf(string player) => Cloud.RecordOf(player).Rating.Value;

        /// <summary>The player's duel record as it is stored, to compare it whole or to look for a player's id in it.</summary>
        private protected string RecordText(string player) => Cloud.RecordOf(player).ToJson().ToString(Formatting.None);

        private protected static DateTimeOffset ChangedOf(DuelRecord record) =>
            record.Changed.TryGet(out DateTimeOffset changed) ? changed : throw new XunitException("The rating never changed.");

        private protected static T Some<T>(Option<T> value) => value.TryGet(out T? some) ? some : throw new XunitException("Nothing where something was expected.");

        private protected static GameSession WonAlongTheParPath()
        {
            GameSession session = PlayedAlong(LevelOneParPath.Value);
            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(Par, session.Peak.Bays.Value);
            return session;
        }

        private protected static GameSession FailedAlongALosingOrder()
        {
            var session = new GameSession(LevelOne.Value.Entry);
            LosingOrders.Play(session, LosingOrders.For(LevelOne.Value.Entry));
            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        /// <summary>Level 1 lost along a losing order, every move of it taken back, then won along its par path.</summary>
        private protected static GameSession WonAfterARewind()
        {
            GameSession session = FailedAlongALosingOrder();
            Assert.True(session.Rewind(new MoveCount(LosingOrders.For(LevelOne.Value.Entry).Count)));
            foreach (Exit exit in LevelOneParPath.Value)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
            return session;
        }

        private protected static GameSession PlayedAlong(ReadOnlyArray<Exit> path)
        {
            var session = new GameSession(LevelOne.Value.Entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            return session;
        }

        /// <summary>The record of the session as the record of an attempt at the duel, on Level 1's board.</summary>
        private protected static string DuelRecordJson(GameSession session, DuelId duel) => Json(DuelRecordOf(session, duel));

        /// <summary>The session's record moved to the duel's level, named with Level 1's board's fingerprint, in Competitive mode.</summary>
        private protected static ActionRecord<Exit> DuelRecordOf(GameSession session, DuelId duel)
        {
            ActionRecord<Exit> record = session.Record.TryGet(out ActionRecord<Exit>? made)
                ? made
                : throw new XunitException(CatalogueDescriptions.Entry(session.Entry) + " makes no record.");
            return record with { Mode = PlayMode.Competitive, Level = new LevelRef(DuelLevel.PackOf(duel), DuelLevel.LevelOf(duel), BoardOne.Fingerprint) };
        }

        private protected static string Json(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);

        private protected static DuelId Id(int number) =>
            DuelId.Parse(number.ToString("x32", CultureInfo.InvariantCulture)).TryGet(out DuelId? duel) ? duel : throw new XunitException(number + " gives no id.");

        /// <summary>The code of the number: the number written with the alphabet's characters as its digits, the first one as 0.</summary>
        private protected static FriendCode Code(int number)
        {
            var characters = new char[FriendCode.Length];
            int left = number;
            for (int place = characters.Length - 1; place >= 0; place--)
            {
                characters[place] = FriendCode.Alphabet[left % FriendCode.Alphabet.Length];
                left /= FriendCode.Alphabet.Length;
            }

            var text = new string(characters);
            return FriendCode.Parse(text).TryGet(out FriendCode? code) ? code : throw new XunitException(text + " is no code.");
        }

        private protected static string PlayingText(DuelId duel, string seat, DateTimeOffset due, DuelKind kind = DuelKind.Rated) =>
            "{\"state\":\"playing\",\"attempt\":" + AttemptText(duel, seat, due, kind) + "}";

        private protected static string AttemptText(DuelId duel, string seat, DateTimeOffset due, DuelKind kind = DuelKind.Rated) =>
            "{" + DuelText(duel, kind) + ",\"seat\":\"" + seat + "\",\"text\":" + JsonConvert.ToString(BoardOne.Text) + ",\"par\":" + N(Par)
            + ",\"due\":\"" + Time(due) + "\"}";

        private protected static string WaitedText(DuelId duel, string mine, DateTimeOffset since) =>
            "{\"verdict\":\"waiting\",\"waiting\":" + WaitingText(duel, mine, since) + "}";

        private protected static string WaitingText(DuelId duel, string mine, DateTimeOffset since) =>
            "{" + DuelText(duel, DuelKind.Rated) + ",\"mine\":" + mine + ",\"since\":\"" + Time(since) + "\"}";

        /// <summary>A friend duel's waiting result, with the code a friend takes it by; without one once a friend took it.</summary>
        private protected static string FriendWaitingText(DuelId duel, string mine, DateTimeOffset since, Option<FriendCode> code) =>
            "{" + DuelText(duel, DuelKind.Friend) + ",\"mine\":" + mine + ",\"since\":\"" + Time(since) + "\""
            + (code.TryGet(out FriendCode? shown) ? ",\"code\":\"" + shown.Text + "\"" : string.Empty) + "}";

        private protected static string EndedText(string result, Option<string> replay) =>
            "{\"verdict\":\"ended\",\"result\":" + result + (replay.TryGet(out string? record) ? ",\"replay\":" + JsonConvert.ToString(record) : string.Empty) + "}";

        private protected static string EndedText(string result, string replay) => EndedText(result, Option.Some(replay));

        private protected static string ResultText(
            DuelId duel, string outcome, string mine, string theirs, PlayerBadge opponent, (int Before, int After) rating, DateTimeOffset at, bool isNew) =>
            "{" + DuelText(duel, DuelKind.Rated) + ",\"outcome\":\"" + outcome + "\",\"mine\":" + mine + ",\"theirs\":" + theirs
            + "," + BadgeText(opponent, "opponent", "opponent-sign") + ",\"rating\":{\"before\":" + N(rating.Before) + ",\"after\":" + N(rating.After)
            + "},\"at\":\"" + Time(at) + "\"" + (isNew ? ",\"new\":true" : string.Empty) + "}";

        /// <summary>A friend duel's result, which changes no rating.</summary>
        private protected static string FriendResultText(
            DuelId duel, string outcome, string mine, string theirs, PlayerBadge opponent, DateTimeOffset at, bool isNew) =>
            "{" + DuelText(duel, DuelKind.Friend) + ",\"outcome\":\"" + outcome + "\",\"mine\":" + mine + ",\"theirs\":" + theirs
            + "," + BadgeText(opponent, "opponent", "opponent-sign") + ",\"at\":\"" + Time(at) + "\"" + (isNew ? ",\"new\":true" : string.Empty) + "}";

        /// <summary>The result of a duel nobody took in its 7 days.</summary>
        private protected static string VoidText(DuelId duel, string mine, DateTimeOffset at, bool isNew, DuelKind kind = DuelKind.Rated) =>
            NoOutcomeText("void", duel, mine, at, isNew, kind);

        /// <summary>The result of a duel whose opponent deleted their online data before it ended.</summary>
        private protected static string WithdrawnText(DuelId duel, string mine, DateTimeOffset at, bool isNew, DuelKind kind = DuelKind.Rated) =>
            NoOutcomeText("withdrawn", duel, mine, at, isNew, kind);

        /// <summary>GetDuels' answer for a player whose rating never changed.</summary>
        private protected static string UnratedText(string? attempt, string? waiting, string? result) =>
            "{\"rating\":1500,\"provisional\":true" + (attempt is null ? string.Empty : ",\"open\":" + attempt)
            + ",\"waiting\":[" + (waiting ?? string.Empty) + "],\"results\":[" + (result ?? string.Empty) + "]}";

        /// <summary>GetDuels' answer at the moment, for a player rated so whose rating last changed at the moment given.</summary>
        private protected static string DuelsText(DuelRating rating, DateTimeOffset changed, DateTimeOffset now, string? attempt, string? waiting, string result)
        {
            bool provisional = DuelRatings.IsProvisional(DuelRatings.DeviationAt(rating, Option.Some(changed), now));
            return "{\"rating\":" + N(DuelRatings.Shown(rating.Value)) + ",\"provisional\":" + (provisional ? "true" : "false")
                + (attempt is null ? string.Empty : ",\"open\":" + attempt)
                + ",\"waiting\":[" + (waiting ?? string.Empty) + "],\"results\":[" + result + "]}";
        }

        /// <summary>GetDuel's answer for a duel over, with the board, the player's own record and, when it ended, the opponent's.</summary>
        private protected static string ReplaysText(string mine, string? theirs = null) =>
            "{\"state\":\"replays\",\"text\":" + JsonConvert.ToString(BoardOne.Text) + ",\"par\":" + N(Par) + ",\"mine\":" + JsonConvert.ToString(mine)
            + (theirs is null ? string.Empty : ",\"theirs\":" + JsonConvert.ToString(theirs)) + "}";

        private static string NoOutcomeText(string why, DuelId duel, string mine, DateTimeOffset at, bool isNew, DuelKind kind) =>
            "{" + DuelText(duel, kind) + ",\"outcome\":\"" + why + "\",\"mine\":" + mine + ",\"at\":\"" + Time(at) + "\"" + (isNew ? ",\"new\":true" : string.Empty) + "}";

        /// <summary>The members every attempt, waiting result and result starts with: the duel and its kind.</summary>
        private static string DuelText(DuelId duel, DuelKind kind) =>
            "\"duel\":\"" + duel.Hex + "\",\"kind\":\"" + (kind == DuelKind.Friend ? "friend" : "rated") + "\"";

        private protected static string PlayText(string end, int peak) => "{\"end\":\"" + end + "\",\"peak\":" + N(peak) + ",\"par\":" + N(Par) + "}";

        private protected static string UnsentPlay => "{\"end\":\"unsent\"}";

        private protected static string AnswerText(object answer) => JsonConvert.SerializeObject(answer);

        private protected static string Time(DateTimeOffset moment) => DuelTimes.Text(moment);

        /// <summary>The moment's Unix seconds, as the in-memory Cloud Save names them in a search's call.</summary>
        private protected static string Seconds(DateTimeOffset moment) => moment.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        private protected static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
