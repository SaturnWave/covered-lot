using System;
using System.Globalization;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The duels' functions as the live check and the duels' runs call them for a test player (docs/duel-server.md section
    /// 12), their answers as the phone's readers read them, and what the checks ask of an attempt. An answer is None when the
    /// call failed or its reply does not read. Each duel and each friend's code that an answer names is noted, so that the
    /// script can look for what is left of them (<see cref="MadeItems"/>).
    /// </summary>
    public sealed class DuelCalls
    {
        /// <summary>How far the module's clock may be from this machine's when an answer's moment is checked.</summary>
        private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(2);

        private readonly UgsRest _ugs;
        private readonly MadeItems _items;

        public DuelCalls(UgsRest ugs, MadeItems items)
        {
            _ugs = ugs;
            _items = items;
        }

        public Task<Reply> StartAsync(TestPlayer player) => OpenedAsync(player, ModuleCall.StartDuelFunction);

        public Task<Reply> CreateFriendAsync(TestPlayer player) => OpenedAsync(player, ModuleCall.CreateFriendDuelFunction);

        public Task<Reply> JoinFriendAsync(TestPlayer player, FriendCode code) =>
            _ugs.CallAsync(player, ModuleCall.JoinFriendDuelFunction, new JObject { [ModuleCall.CodeParameter] = code.Text });

        public async Task<Reply> SubmitAsync(TestPlayer player, string record)
        {
            Reply reply = await _ugs.CallAsync(player, ModuleCall.SubmitDuelFunction, new JObject { [ModuleCall.RecordParameter] = record });
            if (RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) && answer is DuelRecordAnswer.Waiting waiting && waiting.Result.Code.TryGet(out FriendCode? code))
            {
                _items.Add(code);
            }

            return reply;
        }

        public Task<Reply> GetDuelsAsync(TestPlayer player) => _ugs.CallAsync(player, ModuleCall.GetDuelsFunction, new JObject());

        public Task<Reply> GetDuelAsync(TestPlayer player, DuelId duel) =>
            _ugs.CallAsync(player, ModuleCall.GetDuelFunction, new JObject { [ModuleCall.DuelParameter] = duel.Hex });

        public Task<Reply> BlockAsync(TestPlayer player, DuelId duel) =>
            _ugs.CallAsync(player, ModuleCall.BlockOpponentFunction, new JObject { [ModuleCall.DuelParameter] = duel.Hex });

        /// <summary>SayLine with this name of a line, which need not be the name of one.</summary>
        public Task<Reply> SayLineAsync(TestPlayer player, DuelId duel, string line) =>
            _ugs.CallAsync(player, ModuleCall.SayLineFunction, new JObject { [ModuleCall.DuelParameter] = duel.Hex, [ModuleCall.LineParameter] = line });

        public Task<Reply> GetRatingBoardAsync(TestPlayer player) => _ugs.CallAsync(player, ModuleCall.GetRatingBoardFunction, new JObject());

        /// <summary>ChooseSign: the sign to stand beside the player's name, or None to take theirs away.</summary>
        public Task<Reply> ChooseSignAsync(TestPlayer player, Option<PlayerSign> sign) =>
            _ugs.CallAsync(player, ModuleCall.ChooseSignFunction, new JObject { [ModuleCall.SignParameter] = LeagueAnswerJson.ChoiceOf(sign) });

        /// <summary>The badge the player's first call gave it, as its league record keeps it. Breaks the steps off when it has none.</summary>
        public async Task<PlayerBadge> BadgeOfAsync(TestPlayer player)
        {
            RecordRead record = RecordRead.In(await _ugs.ItemsAsync(player, "protected/"));
            return record.Record.TryGet(out LeagueRecord? read) && read.Badge.TryGet(out PlayerBadge badge)
                ? badge
                : throw new CheckBrokeOffException(
                    "the record " + LeagueRecord.Key + " of " + player + " keeps no name, so its opponent's answers cannot be checked: " + record.Seen);
        }

        public static Option<DuelStartAnswer> StartIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadStart);

        /// <summary>The attempt StartDuel or CreateFriendDuel answered; None for any other answer.</summary>
        public static Option<DuelAttempt> StartedIn(Reply reply) =>
            StartIn(reply).TryGet(out DuelStartAnswer? answer) && answer is DuelStartAnswer.Playing playing
                ? Option.Some(playing.Attempt)
                : Option.None<DuelAttempt>();

        public static Option<DuelJoinAnswer> JoinIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadJoin);

        public static Option<DuelRecordAnswer> RecordAnswerIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadRecordAnswer);

        public static Option<DuelsAnswer> DuelsIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadDuels);

        public static Option<DuelReplaysAnswer> ReplaysIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadReplays);

        public static Option<DuelBlockAnswer> BlockIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadBlock);

        public static Option<DuelSayAnswer> SayIn(Reply reply) => AnswerIn(reply, DuelAnswerJson.ReadSay);

        public static Option<RatingBoardAnswer> RatingBoardIn(Reply reply) => AnswerIn(reply, RatingBoardJson.ReadBoard);

        /// <summary>The rating a player shows before their first rated duel.</summary>
        public static int StartShown => DuelRatings.Shown(DuelRatings.Start.Value);

        /// <summary>Whether GetDuels answered as to a player with no duel yet: the starting rating, shown as provisional, and nothing else.</summary>
        public static bool ShowsNoDuel(Reply reply) =>
            DuelsIn(reply).TryGet(out DuelsAnswer? answer)
            && answer.Rating == StartShown && answer.IsProvisional && !answer.Open.HasValue && answer.Waiting.Count == 0 && answer.Results.Count == 0;

        /// <summary>Whether GetRatingBoard answered as to a player whose rating has not settled: that rating, shown as provisional, and no place.</summary>
        public static bool ShowsUnsettled(Reply reply, int rating) =>
            RatingBoardIn(reply).TryGet(out RatingBoardAnswer? board)
            && board.Standing is RatingBoardStanding.Unsettled && board.Rating == rating && board.IsProvisional;

        /// <summary>Whether the attempt is due a day after it opened: after the call was made and before its answer came, give or take the clocks' skew.</summary>
        public static bool IsDueADayAfter(DuelAttempt attempt, DateTimeOffset asked, DateTimeOffset answered) =>
            DateTimeOffset.TryParseExact(
                attempt.Due, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset due)
            && due >= asked + DuelDeadlines.AttemptTime - ClockSkew
            && due <= answered + DuelDeadlines.AttemptTime + ClockSkew;

        public static bool SameAttempt(DuelAttempt attempt, DuelAttempt opened) =>
            attempt.Kind == opened.Kind && attempt.Seat == opened.Seat && attempt.Due == opened.Due && SameBoard(attempt.Board, opened.Board);

        public static bool SameBoard(DuelBoard left, DuelBoard right) =>
            left.Duel.Equals(right.Duel) && left.Text == right.Text && left.Par.Bays.Value == right.Par.Bays.Value && left.Level.Equals(right.Level);

        /// <summary>Whether the replays are of attempts at the board.</summary>
        public static bool IsOf(DuelReplaysAnswer.Replays replays, DuelBoard board) => replays.Text == board.Text && replays.Par.Bays.Value == board.Par.Bays.Value;

        /// <summary>Whether the play is a sent attempt counted at the result.</summary>
        public static bool IsCountedAs(DuelPlay play, DailyResult result) => play is DuelPlay.Counted counted && DailyResults.Same(counted.Result, result);

        /// <summary>The attempt in words, for a failure's line: its duel, its kind, its seat and when it is due, never its board.</summary>
        public static string Describe(DuelAttempt attempt) =>
            DuelAnswerJson.NameOf(attempt.Kind) + " duel " + attempt.Board.Duel.Hex + ", seat " + DuelAnswerJson.NameOf(attempt.Seat) + ", due " + attempt.Due;

        /// <summary>The function that opens an attempt called for the player, the attempt's duel noted.</summary>
        private async Task<Reply> OpenedAsync(TestPlayer player, string function)
        {
            Reply reply = await _ugs.CallAsync(player, function, new JObject());
            if (StartedIn(reply).TryGet(out DuelAttempt? attempt))
            {
                _items.Add(attempt.Board.Duel);
            }

            return reply;
        }

        private static Option<T> AnswerIn<T>(Reply reply, Func<string, FileLoadResult<T>> read)
            where T : class =>
            reply.Status == HttpStatusCode.OK && read(reply.Text) is FileLoadResult<T>.Loaded { Value: T answer } ? Option.Some(answer) : Option.None<T>();
    }
}
