using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The duels on the wire (docs/duel-server.md), spelt here once for both ends: the module writes its answers with these
    /// names, and the phone reads Cloud Code's replies with this class's readers. StartDuel and CreateFriendDuel answer
    /// <c>{"state":"playing","attempt":{"duel":"…","kind":"rated","seat":"first","text":"…","par":4,"due":"2026-12-21T09:30:00Z"}}</c>,
    /// <c>{"state":"full"}</c> or <c>{"state":"no-board"}</c>; JoinFriendDuel answers the same playing attempt, or
    /// <c>{"state":"refused","refusal":"taken"}</c>. SubmitDuel answers
    /// <c>{"verdict":"waiting","waiting":{"duel":"…","kind":"friend","mine":{…},"since":"…","code":"7KQ4MXT9"}}</c>, whose code is
    /// there only in a friend duel no friend has taken, <c>{"verdict":"ended","result":{…},"replay":"…"}</c>, whose replay is
    /// the first player's record and is absent when they sent none, or <c>{"verdict":"refused","refusal":"too-late"}</c>.
    /// GetDuels answers <c>{"rating":1500,"provisional":true,"open":{…},"waiting":[…],"results":[…]}</c>, "open" being there only
    /// while the player has an open attempt. A result is
    /// <c>{"duel":"…","kind":"rated","outcome":"won","mine":{…},"theirs":{…},"opponent":[12,345],"rating":{"before":1500,"after":1662},"at":"…","new":true}</c>,
    /// or <c>{"duel":"…","kind":"rated","outcome":"void","mine":{…},"at":"…"}</c> for a duel nobody took in its time, and the same
    /// with the outcome "withdrawn" for one the opponent left by deleting their data: "opponent" is absent when the opponent deleted
    /// their data, "rating" in a friend duel, which changes none, and "new" unless the answer shows the result for the first time. Beside
    /// an opponent, <c>"said":"good-duel"</c> is the player's line to them and <c>"heard":"thanks"</c> theirs to the player, each there once
    /// it is said (Q232), and <c>"blocked":true</c> tells that the player has blocked them, whose line is then left out. A play is
    /// <c>{"end":"won","peak":5,"par":4}</c>, or <c>{"end":"unsent"}</c> for an attempt not sent in its time. GetDuel answers
    /// <c>{"state":"replays","text":"…","par":4,"mine":"…","theirs":"…"}</c>, the duel's board and what its two sides did on
    /// it, a side's replay absent when it sent no attempt, or <c>{"state":"unknown"}</c>; BlockOpponent answers
    /// <c>{"state":"blocked"}</c> or <c>{"state":"unknown"}</c>, and SayLine <c>{"state":"said","line":"good-duel"}</c>, the line
    /// that stands, or <c>{"state":"unknown"}</c>. Times are UTC, written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.
    /// GetRatingBoard's answer is <see cref="RatingBoardJson"/>'s.
    /// </summary>
    public static class DuelAnswerJson
    {
        /// <summary>StartDuel's, CreateFriendDuel's, JoinFriendDuel's, GetDuel's, BlockOpponent's and SayLine's answer: what came of the call.</summary>
        public const string StateMember = "state";

        public const string PlayingState = "playing";

        public const string FullState = "full";

        public const string NoBoardState = "no-board";

        /// <summary>JoinFriendDuel gave no attempt: the answer names the refusal (<see cref="NameOf(DuelJoinRefusal)"/>).</summary>
        public const string RefusedState = "refused";

        public const string ReplaysState = "replays";

        public const string BlockedState = "blocked";

        public const string SaidState = "said";

        public const string UnknownState = "unknown";

        /// <summary>SayLine's said answer names here the line that stands (<see cref="NameOf(DuelLine)"/>).</summary>
        public const string LineMember = "line";

        /// <summary>An open attempt: the duel's board, the player's seat and the attempt's time.</summary>
        public const string AttemptMember = "attempt";

        /// <summary>A duel's id, its 32 digits (<see cref="DuelId"/>).</summary>
        public const string DuelMember = "duel";

        /// <summary>The duel's kind (<see cref="NameOf(DuelKind)"/>): an attempt, a waiting result and a result each name it.</summary>
        public const string KindMember = "kind";

        /// <summary>The player's seat in the duel (<see cref="NameOf(DuelSeat)"/>).</summary>
        public const string SeatMember = "seat";

        /// <summary>The board's level text.</summary>
        public const string TextMember = "text";

        /// <summary>The board's par, in bays.</summary>
        public const string ParMember = "par";

        /// <summary>When an open attempt's time runs out.</summary>
        public const string DueMember = "due";

        /// <summary>SubmitDuel's answer: the result waits, the duel ended, or the record was refused.</summary>
        public const string VerdictMember = "verdict";

        public const string WaitingVerdict = "waiting";

        public const string EndedVerdict = "ended";

        public const string RefusedVerdict = "refused";

        /// <summary>A refused answer's other member: the name of the first check the record, or the friend's code, failed.</summary>
        public const string RefusalMember = "refusal";

        /// <summary>A result that waits for an opponent: in SubmitDuel's answer one, in GetDuels' an array, the oldest first.</summary>
        public const string WaitingMember = "waiting";

        /// <summary>The result of the duel SubmitDuel ended.</summary>
        public const string ResultMember = "result";

        /// <summary>The first player's record, which SubmitDuel's ended answer carries when they sent one.</summary>
        public const string ReplayMember = "replay";

        /// <summary>In GetDuels' answer, the shown rating; in a result, the rating before and after the duel.</summary>
        public const string RatingMember = "rating";

        /// <summary>Whether the rating is still provisional (Q194).</summary>
        public const string ProvisionalMember = "provisional";

        /// <summary>The player's open attempt, there only while they have one.</summary>
        public const string OpenMember = "open";

        /// <summary>The player's last results, the newest first.</summary>
        public const string ResultsMember = "results";

        /// <summary>
        /// A result's outcome for the player (<see cref="NameOf(DuelOutcome)"/>), or why the duel is void:
        /// <see cref="VoidOutcome"/> or <see cref="WithdrawnOutcome"/>.
        /// </summary>
        public const string OutcomeMember = "outcome";

        /// <summary>The duel went void because no second player took it in its time (<see cref="DuelResult.Voided"/>).</summary>
        public const string VoidOutcome = "void";

        /// <summary>The duel went void because the opponent deleted their online data (<see cref="DuelResult.Withdrawn"/>).</summary>
        public const string WithdrawnOutcome = "withdrawn";

        /// <summary>The player's own play, or in GetDuel's answer their own replay.</summary>
        public const string MineMember = "mine";

        /// <summary>The opponent's play, or in GetDuel's answer the opponent's replay.</summary>
        public const string TheirsMember = "theirs";

        /// <summary>The opponent's generated name, two numbers (<see cref="LeagueName"/>).</summary>
        public const string OpponentMember = "opponent";

        /// <summary>The sign beside the opponent's name (<see cref="LeagueAnswerJson.NameOf(PlayerSign)"/>), there only when they stand one.</summary>
        public const string OpponentSignMember = "opponent-sign";

        /// <summary>The player's line to the opponent (<see cref="NameOf(DuelLine)"/>), there once they have said one.</summary>
        public const string SaidMember = "said";

        /// <summary>The opponent's line to the player, there once they have said one, unless the player has blocked them.</summary>
        public const string HeardMember = "heard";

        /// <summary>A result holds this member, true, when the player has blocked its opponent.</summary>
        public const string BlockedMember = "blocked";

        public const string BeforeMember = "before";

        public const string AfterMember = "after";

        /// <summary>When a duel ended or went void.</summary>
        public const string AtMember = "at";

        /// <summary>A result holds this member, true, when the answer shows it for the first time; no other result holds it.</summary>
        public const string NewMember = "new";

        /// <summary>When a result began to wait for an opponent.</summary>
        public const string SinceMember = "since";

        /// <summary>A friend duel's code (<see cref="FriendCode"/>), in its waiting result until a friend takes the duel.</summary>
        public const string CodeMember = "code";

        /// <summary>How a play ended: a counted attempt's end (<see cref="DailyAnswerJson.NameOf(DailyEnd)"/>), or <see cref="UnsentEnd"/>.</summary>
        public const string EndMember = "end";

        /// <summary>A counted play's peak, in bays.</summary>
        public const string PeakMember = "peak";

        public const string UnsentEnd = "unsent";

        private const string NamesNoLine = "names no ready-made line";

        /// <summary>How many characters a time has, <c>yyyy-MM-ddTHH:mm:ssZ</c>.</summary>
        private const int TimeLength = 20;

        private const int DayKeyLength = 10;

        private const long SecondsPerDay = 24 * 60 * 60;

        /// <summary>Every refusal, in the order of the module's checks, through which a name is read back.</summary>
        private static readonly ReadOnlyArray<DuelRefusal> Refusals = ReadOnlyArray.CopyOf(new[]
        {
            DuelRefusal.Malformed, DuelRefusal.UnsupportedVersion, DuelRefusal.NotDuel, DuelRefusal.UnknownDuel, DuelRefusal.UnknownBoard,
            DuelRefusal.AlreadySent, DuelRefusal.TooLate, DuelRefusal.InvalidReplay, DuelRefusal.NotFinished,
        });

        /// <summary>Every refusal of a friend's code, in the order of the module's checks.</summary>
        private static readonly ReadOnlyArray<DuelJoinRefusal> JoinRefusals = ReadOnlyArray.CopyOf(new[]
        {
            DuelJoinRefusal.UnknownCode, DuelJoinRefusal.OwnCode, DuelJoinRefusal.Taken, DuelJoinRefusal.Expired, DuelJoinRefusal.AttemptOpen,
        });

        private static readonly ReadOnlyArray<DuelKind> Kinds = ReadOnlyArray.CopyOf(new[] { DuelKind.Rated, DuelKind.Friend });

        private static readonly ReadOnlyArray<DuelSeat> Seats = ReadOnlyArray.CopyOf(new[] { DuelSeat.First, DuelSeat.Second });

        private static readonly ReadOnlyArray<DuelOutcome> Outcomes = ReadOnlyArray.CopyOf(new[] { DuelOutcome.Won, DuelOutcome.Drawn, DuelOutcome.Lost });

        /// <summary>Every ready-made line, in the order the game offers them in (Q232).</summary>
        public static ReadOnlyArray<DuelLine> Lines { get; } = ReadOnlyArray.CopyOf(new[]
        {
            DuelLine.WellPlayed, DuelLine.GoodDuel, DuelLine.ToughLot, DuelLine.ThatWasTight, DuelLine.Thanks, DuelLine.AgainSoon,
        });

        /// <summary>The refusal as the answer spells it.</summary>
        public static string NameOf(DuelRefusal reason) => reason switch
        {
            DuelRefusal.Malformed => "malformed",
            DuelRefusal.UnsupportedVersion => "unsupported-version",
            DuelRefusal.NotDuel => "not-duel",
            DuelRefusal.UnknownDuel => "unknown-duel",
            DuelRefusal.UnknownBoard => "unknown-board",
            DuelRefusal.AlreadySent => "already-sent",
            DuelRefusal.TooLate => "too-late",
            DuelRefusal.InvalidReplay => "invalid-replay",
            DuelRefusal.NotFinished => "not-finished",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a refusal of a duel's record."),
        };

        /// <summary>The refusal the answer spells so; None for any other text.</summary>
        public static Option<DuelRefusal> RefusalNamed(string name) => WireNames.Named(Refusals, NameOf, name);

        /// <summary>The refusal of a friend's code as the answer spells it.</summary>
        public static string NameOf(DuelJoinRefusal reason) => reason switch
        {
            DuelJoinRefusal.UnknownCode => "unknown-code",
            DuelJoinRefusal.OwnCode => "own-code",
            DuelJoinRefusal.Taken => "taken",
            DuelJoinRefusal.Expired => "expired",
            DuelJoinRefusal.AttemptOpen => "attempt-open",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a refusal of a friend's code."),
        };

        /// <summary>The refusal of a friend's code the answer spells so; None for any other text.</summary>
        public static Option<DuelJoinRefusal> JoinRefusalNamed(string name) => WireNames.Named(JoinRefusals, NameOf, name);

        /// <summary>The duel's kind as the answers and the module's stored values spell it.</summary>
        public static string NameOf(DuelKind kind) => kind switch
        {
            DuelKind.Rated => "rated",
            DuelKind.Friend => "friend",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of duel."),
        };

        /// <summary>The duel's kind spelt so; None for any other text.</summary>
        public static Option<DuelKind> KindNamed(string name) => WireNames.Named(Kinds, NameOf, name);

        /// <summary>The seat as the answer spells it.</summary>
        public static string NameOf(DuelSeat seat) => seat switch
        {
            DuelSeat.First => "first",
            DuelSeat.Second => "second",
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };

        /// <summary>The seat the answer spells so; None for any other text.</summary>
        public static Option<DuelSeat> SeatNamed(string name) => WireNames.Named(Seats, NameOf, name);

        /// <summary>The outcome as the answer spells it.</summary>
        public static string NameOf(DuelOutcome outcome) => outcome switch
        {
            DuelOutcome.Won => "won",
            DuelOutcome.Drawn => "drawn",
            DuelOutcome.Lost => "lost",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Not an outcome of a duel."),
        };

        /// <summary>The outcome the answer spells so; None for any other text, a void duel's two among them.</summary>
        public static Option<DuelOutcome> OutcomeNamed(string name) => WireNames.Named(Outcomes, NameOf, name);

        /// <summary>The ready-made line as the answers, the call and the module's stored values spell it.</summary>
        public static string NameOf(DuelLine line) => line switch
        {
            DuelLine.WellPlayed => "well-played",
            DuelLine.GoodDuel => "good-duel",
            DuelLine.ToughLot => "tough-lot",
            DuelLine.ThatWasTight => "that-was-tight",
            DuelLine.Thanks => "thanks",
            DuelLine.AgainSoon => "again-soon",
            _ => throw new ArgumentOutOfRangeException(nameof(line), line, "Not a ready-made line."),
        };

        /// <summary>The ready-made line spelt so; None for any other text.</summary>
        public static Option<DuelLine> LineNamed(string name) => WireNames.Named(Lines, NameOf, name);

        /// <summary>
        /// Whether the text is a time as the answers write one: a day's key (<see cref="DailyLevel.IsDayKey"/>), "T", hours,
        /// minutes and seconds in two ASCII digits each, between colons, and "Z".
        /// </summary>
        public static bool IsTime(string text) =>
            text.Length == TimeLength && text[DayKeyLength] == 'T' && text[19] == 'Z'
            && DailyLevel.IsDayKey(text.Substring(0, DayKeyLength)) && SecondsOfDay(text) != null;

        /// <summary>The moment that a time of the answers names; None for any other text, and for a day before 1970.</summary>
        public static Option<UtcInstant> InstantOf(string time) =>
            IsTime(time) && DailyLevel.DayOf(time.Substring(0, DayKeyLength)).TryGet(out UtcDay day) && SecondsOfDay(time) is int seconds
                ? Option.Some(new UtcInstant((day.Number * SecondsPerDay) + seconds))
                : Option.None<UtcInstant>();

        /// <summary>
        /// StartDuel's or CreateFriendDuel's answer in Cloud Code's reply, or every problem found, each with its path. Read
        /// strictly, as every answer here is.
        /// </summary>
        public static FileLoadResult<DuelStartAnswer> ReadStart(string reply) => ModuleReply.Read(reply, StartOf);

        /// <summary>JoinFriendDuel's answer in Cloud Code's reply, or every problem found.</summary>
        public static FileLoadResult<DuelJoinAnswer> ReadJoin(string reply) => ModuleReply.Read(reply, JoinOf);

        /// <summary>
        /// SubmitDuel's answer in Cloud Code's reply, or every problem found. A result that ended a duel is played, not void,
        /// and comes with the first player's replay exactly when they sent an attempt.
        /// </summary>
        public static FileLoadResult<DuelRecordAnswer> ReadRecordAnswer(string reply) => ModuleReply.Read(reply, RecordAnswerOf);

        /// <summary>
        /// GetDuels' answer in Cloud Code's reply, or every problem found. It holds at most <see cref="DuelRules.MostWaiting"/>
        /// waiting results and <see cref="DuelRules.ResultsKept"/> results, and a played result's outcome is the one its plays
        /// give.
        /// </summary>
        public static FileLoadResult<DuelsAnswer> ReadDuels(string reply) => ModuleReply.Read(reply, DuelsOf);

        /// <summary>GetDuel's answer in Cloud Code's reply, or every problem found. Each replay there is a record the engine reads.</summary>
        public static FileLoadResult<DuelReplaysAnswer> ReadReplays(string reply) => ModuleReply.Read(reply, ReplaysOf);

        /// <summary>BlockOpponent's answer in Cloud Code's reply, or every problem found.</summary>
        public static FileLoadResult<DuelBlockAnswer> ReadBlock(string reply) => ModuleReply.Read(reply, BlockOf);

        /// <summary>SayLine's answer in Cloud Code's reply, or every problem found.</summary>
        public static FileLoadResult<DuelSayAnswer> ReadSay(string reply) => ModuleReply.Read(reply, SayOf);

        private static DuelStartAnswer? StartOf(JsonFields answer)
        {
            DuelStartAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case PlayingState:
                    DuelAttempt? attempt = answer.RequiredObject(AttemptMember) is JsonFields fields ? AttemptOf(fields) : null;
                    read = attempt == null ? null : new DuelStartAnswer.Playing(attempt);
                    break;
                case FullState:
                    read = new DuelStartAnswer.Full();
                    break;
                case NoBoardState:
                    read = new DuelStartAnswer.NoBoard();
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is none of " + PlayingState + ", " + FullState + " and " + NoBoardState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DuelJoinAnswer? JoinOf(JsonFields answer)
        {
            DuelJoinAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case PlayingState:
                    DuelAttempt? attempt = answer.RequiredObject(AttemptMember) is JsonFields fields ? AttemptOf(fields) : null;
                    read = attempt == null ? null : new DuelJoinAnswer.Playing(attempt);
                    break;
                case RefusedState:
                    Option<DuelJoinRefusal> reason = AnswerFields.NamedIn(answer, RefusalMember, JoinRefusalNamed, "names no refusal of a friend's code");
                    read = reason.TryGet(out DuelJoinRefusal refusal) ? new DuelJoinAnswer.Refused(refusal) : null;
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is neither " + PlayingState + " nor " + RefusedState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DuelRecordAnswer? RecordAnswerOf(JsonFields answer)
        {
            DuelRecordAnswer? read;
            switch (answer.RequiredString(VerdictMember))
            {
                case WaitingVerdict:
                    DuelWaiting? waiting = answer.RequiredObject(WaitingMember) is JsonFields fields ? WaitingOf(fields) : null;
                    read = waiting == null ? null : new DuelRecordAnswer.Waiting(waiting);
                    break;
                case EndedVerdict:
                    read = EndedOf(answer);
                    break;
                case RefusedVerdict:
                    Option<DuelRefusal> reason = AnswerFields.NamedIn(answer, RefusalMember, RefusalNamed, "names no refusal");
                    read = reason.TryGet(out DuelRefusal refusal) ? new DuelRecordAnswer.Refused(refusal) : null;
                    break;
                case null:
                    return null;
                default:
                    answer.Report(VerdictMember, "is none of " + WaitingVerdict + ", " + EndedVerdict + " and " + RefusedVerdict);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DuelRecordAnswer? EndedOf(JsonFields answer)
        {
            DuelResult? result = answer.RequiredObject(ResultMember) is JsonFields fields ? ResultOf(fields) : null;
            bool hasReplay = answer.Optional(ReplayMember) != null;
            string? replay = hasReplay ? RecordIn(answer, ReplayMember) : null;
            if (result == null || (hasReplay && replay == null))
            {
                return null;
            }

            if (!(result is DuelResult.Played played))
            {
                answer.Report(ResultMember, "is void, which no duel that ended is");
                return null;
            }

            if (hasReplay != played.Theirs is DuelPlay.Counted)
            {
                answer.Report(ReplayMember, hasReplay ? "is there for an attempt not sent" : "is missing for a sent attempt");
                return null;
            }

            return new DuelRecordAnswer.Ended(played, replay == null ? Option.None<string>() : Option.Some(replay));
        }

        private static DuelsAnswer? DuelsOf(JsonFields answer, List<FileProblem> problems)
        {
            long? rating = answer.RequiredInteger(RatingMember, 0, int.MaxValue);
            bool? isProvisional = AnswerFields.BooleanIn(answer, ProvisionalMember);
            bool hasOpen = answer.Optional(OpenMember) != null;
            DuelAttempt? open = hasOpen && answer.RequiredObject(OpenMember) is JsonFields fields ? AttemptOf(fields) : null;
            List<DuelWaiting>? waiting = AnswerFields.ObjectsOf(answer, WaitingMember, problems, WaitingOf);
            List<DuelResult>? results = AnswerFields.ObjectsOf(answer, ResultsMember, problems, ResultOf);
            answer.RejectUnknownFields();
            if (rating == null || isProvisional == null || (hasOpen && open == null) || waiting == null || results == null)
            {
                return null;
            }

            if (waiting.Count > DuelRules.MostWaiting)
            {
                answer.Report(WaitingMember, "holds more results than may wait at once");
                return null;
            }

            if (results.Count > DuelRules.ResultsKept)
            {
                answer.Report(ResultsMember, "holds more results than a player's record keeps");
                return null;
            }

            return new DuelsAnswer(
                (int)rating.Value,
                isProvisional.Value,
                open == null ? Option.None<DuelAttempt>() : Option.Some(open),
                ReadOnlyArray.CopyOf(waiting),
                ReadOnlyArray.CopyOf(results));
        }

        private static DuelReplaysAnswer? ReplaysOf(JsonFields answer)
        {
            DuelReplaysAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case ReplaysState:
                    string? text = TextIn(answer);
                    PeakPar? par = ParIn(answer);
                    bool mineRead = OptionalRecordIn(answer, MineMember, out Option<string> mine);
                    bool theirsRead = OptionalRecordIn(answer, TheirsMember, out Option<string> theirs);
                    read = text != null && par != null && mineRead && theirsRead ? new DuelReplaysAnswer.Replays(text, par.Value, mine, theirs) : null;
                    break;
                case UnknownState:
                    read = new DuelReplaysAnswer.Unknown();
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is neither " + ReplaysState + " nor " + UnknownState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DuelBlockAnswer? BlockOf(JsonFields answer)
        {
            DuelBlockAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case BlockedState:
                    read = new DuelBlockAnswer.Blocked();
                    break;
                case UnknownState:
                    read = new DuelBlockAnswer.Unknown();
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is neither " + BlockedState + " nor " + UnknownState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static DuelSayAnswer? SayOf(JsonFields answer)
        {
            DuelSayAnswer? read;
            switch (answer.RequiredString(StateMember))
            {
                case SaidState:
                    Option<DuelLine> line = AnswerFields.NamedIn(answer, LineMember, LineNamed, NamesNoLine);
                    read = line.TryGet(out DuelLine said) ? new DuelSayAnswer.Said(said) : null;
                    break;
                case UnknownState:
                    read = new DuelSayAnswer.Unknown();
                    break;
                case null:
                    return null;
                default:
                    answer.Report(StateMember, "is neither " + SaidState + " nor " + UnknownState);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        /// <summary>The open attempt the object holds; null after reporting each problem.</summary>
        internal static DuelAttempt? AttemptOf(JsonFields attempt)
        {
            Option<DuelId> duel = DuelIn(attempt);
            Option<DuelKind> kindRead = KindIn(attempt);
            Option<DuelSeat> seat = AnswerFields.NamedIn(attempt, SeatMember, SeatNamed, "names no seat of a duel");
            string? text = TextIn(attempt);
            PeakPar? par = ParIn(attempt);
            string? due = TimeIn(attempt, DueMember);
            attempt.RejectUnknownFields();
            return duel.TryGet(out DuelId? id) && kindRead.TryGet(out DuelKind kind) && seat.TryGet(out DuelSeat played)
                && text != null && par != null && due != null
                ? new DuelAttempt(new DuelBoard(id, text, par.Value), kind, played, due)
                : null;
        }

        /// <summary>The waiting result the object holds; null after reporting each problem. Only a friend duel's holds a code.</summary>
        internal static DuelWaiting? WaitingOf(JsonFields waiting)
        {
            Option<DuelId> duel = DuelIn(waiting);
            Option<DuelKind> kindRead = KindIn(waiting);
            DuelPlay? mine = PlayIn(waiting, MineMember);
            string? since = TimeIn(waiting, SinceMember);
            bool codeRead = OptionalCodeIn(waiting, out Option<FriendCode> code);
            waiting.RejectUnknownFields();
            if (!duel.TryGet(out DuelId? id) || !kindRead.TryGet(out DuelKind kind) || mine == null || since == null || !codeRead)
            {
                return null;
            }

            if (kind == DuelKind.Rated && code.HasValue)
            {
                waiting.Report(CodeMember, "is there in a rated duel, which has none");
                return null;
            }

            return new DuelWaiting(id, kind, mine, since, code);
        }

        /// <summary>
        /// The result the object holds; null after reporting each problem. A void or withdrawn result holds only the duel, its
        /// kind, the player's play, the time and the new mark; a played one also the opponent's play, the outcome the two plays
        /// give, in a rated duel alone the change to the rating, and beside an opponent what the two have said.
        /// </summary>
        internal static DuelResult? ResultOf(JsonFields result)
        {
            Option<DuelId> duel = DuelIn(result);
            Option<DuelKind> kindRead = KindIn(result);
            string? outcomeName = result.RequiredString(OutcomeMember);
            DuelPlay? mine = PlayIn(result, MineMember);
            string? at = TimeIn(result, AtMember);
            bool? isNew = AnswerFields.MarkIn(result, NewMember, "is not true, which only a result shown for the first time holds");
            if (outcomeName == VoidOutcome || outcomeName == WithdrawnOutcome)
            {
                result.RejectUnknownFields();
                if (!duel.TryGet(out DuelId? over) || !kindRead.TryGet(out DuelKind overKind) || mine == null || at == null || isNew == null)
                {
                    return null;
                }

                return outcomeName == VoidOutcome
                    ? new DuelResult.Voided(over, overKind, mine, at, isNew.Value)
                    : new DuelResult.Withdrawn(over, overKind, mine, at, isNew.Value);
            }

            Option<DuelOutcome> outcome = outcomeName == null ? Option.None<DuelOutcome>() : OutcomeNamed(outcomeName);
            if (outcomeName != null && !outcome.HasValue)
            {
                result.Report(OutcomeMember, "names no outcome of a duel");
            }

            DuelPlay? theirs = PlayIn(result, TheirsMember);
            bool opponentRead = OptionalOpponentIn(result, out Option<PlayerBadge> opponent);
            bool ratingRead = OptionalChangeIn(result, RatingMember, out Option<DuelRatingChange> rating);
            bool talkRead = OptionalTalkIn(result, out DuelTalk talk);
            result.RejectUnknownFields();
            if (!duel.TryGet(out DuelId? id) || !kindRead.TryGet(out DuelKind kind) || !outcome.TryGet(out DuelOutcome named) || mine == null
                || theirs == null || at == null || isNew == null || !opponentRead || !ratingRead || !talkRead)
            {
                return null;
            }

            bool isRated = kind == DuelKind.Rated;
            if (rating.HasValue != isRated)
            {
                result.Report(RatingMember, isRated ? "is missing in a rated duel" : "is there in a friend duel, which changes no rating");
                return null;
            }

            var played = new DuelResult.Played(id, kind, mine, at, isNew.Value, theirs, opponent, rating, talk);
            if (played.Outcome != named)
            {
                result.Report(OutcomeMember, "is not the outcome that the two plays give");
                return null;
            }

            return CanHaveTalked(result, played) ? played : null;
        }

        /// <summary>Whether the members of what the two have said read: a line of the player's, one of the opponent's and the mark of a blocked one, each absent or right.</summary>
        private static bool OptionalTalkIn(JsonFields result, out DuelTalk talk)
        {
            bool saidRead = AnswerFields.OptionalNamedIn(result, SaidMember, LineNamed, NamesNoLine, out Option<DuelLine> said);
            bool heardRead = AnswerFields.OptionalNamedIn(result, HeardMember, LineNamed, NamesNoLine, out Option<DuelLine> heard);
            bool? isBlocked = AnswerFields.MarkIn(result, BlockedMember, "is not true, which only a result with a blocked opponent holds");
            talk = new DuelTalk(said, heard, isBlocked == true);
            return saidRead && heardRead && isBlocked != null;
        }

        /// <summary>Whether the two can have said what the result holds, after reporting what they cannot: anything with no opponent, a line before both had played, and a blocked opponent's line.</summary>
        private static bool CanHaveTalked(JsonFields result, DuelResult.Played played)
        {
            DuelTalk talk = played.Talk;
            string? alone = talk.Said.HasValue ? SaidMember : talk.Heard.HasValue ? HeardMember : talk.IsBlocked ? BlockedMember : null;
            if (alone != null && !played.Opponent.HasValue)
            {
                result.Report(alone, "is there without an opponent");
                return false;
            }

            string? line = talk.Said.HasValue ? SaidMember : talk.Heard.HasValue ? HeardMember : null;
            if (line != null && !DuelRules.BothPlayed(played.Mine, played.Theirs))
            {
                result.Report(line, "is there in a duel that not both have played");
                return false;
            }

            if (talk.IsBlocked && talk.Heard.HasValue)
            {
                result.Report(HeardMember, "is there from a blocked opponent");
                return false;
            }

            return true;
        }

        /// <summary>
        /// The play the member holds; null after reporting each problem. An unsent play holds only its end; a counted one also
        /// its peak and the board's par, and a win's peak is never below the par.
        /// </summary>
        private static DuelPlay? PlayIn(JsonFields fields, string member)
        {
            if (!(fields.RequiredObject(member) is JsonFields play) || !(play.RequiredString(EndMember) is string endName))
            {
                return null;
            }

            if (endName == UnsentEnd)
            {
                play.RejectUnknownFields();
                return new DuelPlay.Unsent();
            }

            Option<DailyEnd> end = DailyAnswerJson.EndNamed(endName);
            if (!end.HasValue)
            {
                play.Report(EndMember, "names no end of a play");
            }

            long? peak = play.RequiredInteger(PeakMember, 0, int.MaxValue);
            PeakPar? par = ParIn(play);
            play.RejectUnknownFields();
            if (!end.TryGet(out DailyEnd ended) || peak == null || par == null)
            {
                return null;
            }

            if (ended == DailyEnd.Won && peak.Value < par.Value.Bays.Value)
            {
                play.Report(PeakMember, "is below the par, which no win's peak is");
                return null;
            }

            return new DuelPlay.Counted(new DailyResult(ended, new Peak(new CapacityCount((int)peak.Value)), par.Value));
        }

        private static Option<DuelId> DuelIn(JsonFields fields)
        {
            string? text = fields.RequiredString(DuelMember);
            if (text == null)
            {
                return Option.None<DuelId>();
            }

            Option<DuelId> duel = DuelId.Parse(text);
            if (!duel.HasValue)
            {
                fields.Report(DuelMember, "is not a duel's id, 32 digits of 0-9 and a-f");
            }

            return duel;
        }

        private static Option<DuelKind> KindIn(JsonFields fields) => AnswerFields.NamedIn(fields, KindMember, KindNamed, "names no kind of duel");

        /// <summary>Whether the optional code member reads: absent, as None, or a friend duel's code.</summary>
        private static bool OptionalCodeIn(JsonFields fields, out Option<FriendCode> code)
        {
            code = Option.None<FriendCode>();
            if (fields.Optional(CodeMember) == null)
            {
                return true;
            }

            if (fields.RequiredString(CodeMember) is string text)
            {
                code = FriendCode.Parse(text);
                if (!code.HasValue)
                {
                    fields.Report(CodeMember, "is not a friend duel's code");
                }
            }

            return code.HasValue;
        }

        private static string? TextIn(JsonFields fields)
        {
            string? text = fields.RequiredString(TextMember);
            if (text != null && !(LotText.Read(text) is LotTextResult.Read))
            {
                fields.Report(TextMember, "is not a level's text");
                return null;
            }

            return text;
        }

        private static PeakPar? ParIn(JsonFields fields)
        {
            long? bays = fields.RequiredInteger(ParMember, 0, int.MaxValue);
            return bays == null ? (PeakPar?)null : new PeakPar(new CapacityCount((int)bays.Value));
        }

        private static string? TimeIn(JsonFields fields, string member)
        {
            string? time = fields.RequiredString(member);
            if (time != null && !IsTime(time))
            {
                fields.Report(member, "is not a time, yyyy-MM-ddTHH:mm:ssZ");
                return null;
            }

            return time;
        }

        /// <summary>The record the member holds, which the engine reads; null after reporting why not.</summary>
        private static string? RecordIn(JsonFields fields, string member)
        {
            string? record = fields.RequiredString(member);
            if (record != null && !(RecordJson.Read(record, ExitJson.Instance) is RecordReadResult<Exit>.Read))
            {
                fields.Report(member, "is not a record the engine reads");
                return null;
            }

            return record;
        }

        /// <summary>Whether the optional record member reads: absent, as None, or a record the engine reads.</summary>
        private static bool OptionalRecordIn(JsonFields fields, string member, out Option<string> record)
        {
            record = Option.None<string>();
            if (fields.Optional(member) == null)
            {
                return true;
            }

            string? read = RecordIn(fields, member);
            record = read == null ? Option.None<string>() : Option.Some(read);
            return read != null;
        }

        /// <summary>Whether the opponent reads: absent, as None, with no sign of theirs either, or their badge (<see cref="AnswerFields.BadgeIn"/>).</summary>
        private static bool OptionalOpponentIn(JsonFields result, out Option<PlayerBadge> opponent)
        {
            opponent = Option.None<PlayerBadge>();
            if (result.Optional(OpponentMember) != null)
            {
                opponent = AnswerFields.BadgeIn(result, OpponentMember, OpponentSignMember);
                return opponent.HasValue;
            }

            if (result.Optional(OpponentSignMember) == null)
            {
                return true;
            }

            result.Report(OpponentSignMember, "is there without an opponent");
            return false;
        }

        /// <summary>Whether the optional rating member reads: absent, as None, or an object of the shown rating before and after.</summary>
        private static bool OptionalChangeIn(JsonFields fields, string member, out Option<DuelRatingChange> change)
        {
            change = Option.None<DuelRatingChange>();
            if (fields.Optional(member) == null)
            {
                return true;
            }

            if (!(fields.RequiredObject(member) is JsonFields rating))
            {
                return false;
            }

            long? before = rating.RequiredInteger(BeforeMember, 0, int.MaxValue);
            long? after = rating.RequiredInteger(AfterMember, 0, int.MaxValue);
            rating.RejectUnknownFields();
            if (before == null || after == null)
            {
                return false;
            }

            change = Option.Some(new DuelRatingChange((int)before.Value, (int)after.Value));
            return true;
        }

        /// <summary>The seconds since midnight that a time's hours, minutes and seconds name; null when they are not two digits each, between colons, or name no time of day.</summary>
        private static int? SecondsOfDay(string time) =>
            time[13] == ':' && time[16] == ':'
            && TwoDigits(time, 11) is int hours && hours < 24
            && TwoDigits(time, 14) is int minutes && minutes < 60
            && TwoDigits(time, 17) is int seconds && seconds < 60
                ? (((hours * 60) + minutes) * 60) + seconds
                : (int?)null;

        /// <summary>The number the two ASCII digits at the index write; null when one is not a digit.</summary>
        private static int? TwoDigits(string text, int index)
        {
            char tens = text[index];
            char units = text[index + 1];
            return tens >= '0' && tens <= '9' && units >= '0' && units <= '9' ? ((tens - '0') * 10) + (units - '0') : (int?)null;
        }
    }
}
