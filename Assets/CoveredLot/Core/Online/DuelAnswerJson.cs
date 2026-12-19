using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The duels on the wire (docs/duel-server.md), spelt here once for both ends: the module writes its answers with these
    /// names, and the phone reads Cloud Code's replies with this class's readers. StartDuel answers
    /// <c>{"state":"playing","attempt":{"duel":"…","seat":"first","text":"…","par":4,"due":"2026-12-21T09:30:00Z"}}</c>,
    /// <c>{"state":"full"}</c> or <c>{"state":"no-board"}</c>. SubmitDuel answers
    /// <c>{"verdict":"waiting","waiting":{"duel":"…","mine":{…},"since":"…"}}</c>, <c>{"verdict":"ended","result":{…},"replay":"…"}</c>,
    /// whose replay is the first player's record and is absent when they sent none, or <c>{"verdict":"refused","refusal":"too-late"}</c>.
    /// GetDuels answers <c>{"rating":1500,"provisional":true,"open":{…},"waiting":[…],"results":[…]}</c>, "open" being there only
    /// while the player has an open attempt. A result is
    /// <c>{"duel":"…","outcome":"won","mine":{…},"theirs":{…},"opponent":[12,345],"rating":{"before":1500,"after":1662},"at":"…","new":true}</c>,
    /// or <c>{"duel":"…","outcome":"void","mine":{…},"at":"…"}</c>: "opponent" is absent when the opponent deleted their data,
    /// "rating" when the duel changes no rating, and "new" unless the answer shows the result for the first time. A play is
    /// <c>{"end":"won","peak":5,"par":4}</c>, or <c>{"end":"unsent"}</c> for an attempt not sent in its time. GetDuel answers
    /// <c>{"state":"replays","mine":"…","theirs":"…"}</c>, a side's replay absent when it sent no attempt, or
    /// <c>{"state":"unknown"}</c>; BlockOpponent answers <c>{"state":"blocked"}</c> or <c>{"state":"unknown"}</c>. Times are UTC,
    /// written <c>yyyy-MM-ddTHH:mm:ssZ</c>, by the server's clock.
    /// </summary>
    public static class DuelAnswerJson
    {
        /// <summary>StartDuel's, GetDuel's and BlockOpponent's answer: what came of the call.</summary>
        public const string StateMember = "state";

        public const string PlayingState = "playing";

        public const string FullState = "full";

        public const string NoBoardState = "no-board";

        public const string ReplaysState = "replays";

        public const string BlockedState = "blocked";

        public const string UnknownState = "unknown";

        /// <summary>An open attempt: the duel's board, the player's seat and the attempt's time.</summary>
        public const string AttemptMember = "attempt";

        /// <summary>A duel's id, its 32 digits (<see cref="DuelId"/>).</summary>
        public const string DuelMember = "duel";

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

        /// <summary>A refused answer's other member: the name of the first check the record failed.</summary>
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

        /// <summary>A result's outcome for the player (<see cref="NameOf(DuelOutcome)"/>), or <see cref="VoidOutcome"/>.</summary>
        public const string OutcomeMember = "outcome";

        public const string VoidOutcome = "void";

        /// <summary>The player's own play, or in GetDuel's answer their own replay.</summary>
        public const string MineMember = "mine";

        /// <summary>The opponent's play, or in GetDuel's answer the opponent's replay.</summary>
        public const string TheirsMember = "theirs";

        /// <summary>The opponent's generated name, two numbers (<see cref="LeagueName"/>).</summary>
        public const string OpponentMember = "opponent";

        public const string BeforeMember = "before";

        public const string AfterMember = "after";

        /// <summary>When a duel ended or went void.</summary>
        public const string AtMember = "at";

        /// <summary>A result holds this member, true, when the answer shows it for the first time; no other result holds it.</summary>
        public const string NewMember = "new";

        /// <summary>When a result began to wait for an opponent.</summary>
        public const string SinceMember = "since";

        /// <summary>How a play ended: a counted attempt's end (<see cref="DailyAnswerJson.NameOf(DailyEnd)"/>), or <see cref="UnsentEnd"/>.</summary>
        public const string EndMember = "end";

        /// <summary>A counted play's peak, in bays.</summary>
        public const string PeakMember = "peak";

        public const string UnsentEnd = "unsent";

        /// <summary>How many characters a time has, <c>yyyy-MM-ddTHH:mm:ssZ</c>.</summary>
        private const int TimeLength = 20;

        private const int DayKeyLength = 10;

        /// <summary>Every refusal, in the order of the module's checks, through which a name is read back.</summary>
        private static readonly ReadOnlyArray<DuelRefusal> Refusals = ReadOnlyArray.CopyOf(new[]
        {
            DuelRefusal.Malformed, DuelRefusal.UnsupportedVersion, DuelRefusal.NotDuel, DuelRefusal.UnknownDuel, DuelRefusal.UnknownBoard,
            DuelRefusal.AlreadySent, DuelRefusal.TooLate, DuelRefusal.InvalidReplay, DuelRefusal.NotFinished,
        });

        private static readonly ReadOnlyArray<DuelSeat> Seats = ReadOnlyArray.CopyOf(new[] { DuelSeat.First, DuelSeat.Second });

        private static readonly ReadOnlyArray<DuelOutcome> Outcomes = ReadOnlyArray.CopyOf(new[] { DuelOutcome.Won, DuelOutcome.Drawn, DuelOutcome.Lost });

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

        /// <summary>The outcome the answer spells so; None for any other text, <see cref="VoidOutcome"/> among them.</summary>
        public static Option<DuelOutcome> OutcomeNamed(string name) => WireNames.Named(Outcomes, NameOf, name);

        /// <summary>
        /// Whether the text is a time as the answers write one: a day's key (<see cref="DailyLevel.IsDayKey"/>), "T", hours,
        /// minutes and seconds in two ASCII digits each, between colons, and "Z".
        /// </summary>
        public static bool IsTime(string text) =>
            text.Length == TimeLength && text[DayKeyLength] == 'T' && text[13] == ':' && text[16] == ':' && text[19] == 'Z'
            && DailyLevel.IsDayKey(text.Substring(0, DayKeyLength))
            && TwoDigits(text, 11) is int hours && hours < 24
            && TwoDigits(text, 14) is int minutes && minutes < 60
            && TwoDigits(text, 17) is int seconds && seconds < 60;

        /// <summary>StartDuel's answer in Cloud Code's reply, or every problem found, each with its path. Read strictly, as every answer here is.</summary>
        public static FileLoadResult<DuelStartAnswer> ReadStart(string reply) => ModuleReply.Read(reply, StartOf);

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
            bool? isProvisional = BooleanIn(answer, ProvisionalMember);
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
                    bool mineRead = OptionalRecordIn(answer, MineMember, out Option<string> mine);
                    bool theirsRead = OptionalRecordIn(answer, TheirsMember, out Option<string> theirs);
                    read = mineRead && theirsRead ? new DuelReplaysAnswer.Replays(mine, theirs) : null;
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

        private static DuelAttempt? AttemptOf(JsonFields attempt)
        {
            Option<DuelId> duel = DuelIn(attempt);
            Option<DuelSeat> seat = AnswerFields.NamedIn(attempt, SeatMember, SeatNamed, "names no seat of a duel");
            string? text = TextIn(attempt);
            PeakPar? par = ParIn(attempt);
            string? due = TimeIn(attempt, DueMember);
            attempt.RejectUnknownFields();
            return duel.TryGet(out DuelId? id) && seat.TryGet(out DuelSeat played) && text != null && par != null && due != null
                ? new DuelAttempt(new DuelBoard(id, text, par.Value), played, due)
                : null;
        }

        private static DuelWaiting? WaitingOf(JsonFields waiting)
        {
            Option<DuelId> duel = DuelIn(waiting);
            DuelPlay? mine = PlayIn(waiting, MineMember);
            string? since = TimeIn(waiting, SinceMember);
            waiting.RejectUnknownFields();
            return duel.TryGet(out DuelId? id) && mine != null && since != null ? new DuelWaiting(id, mine, since) : null;
        }

        /// <summary>
        /// The result the object holds; null after reporting each problem. A void result holds only the duel, the player's
        /// play, the time and the new mark; a played one also the opponent's play, and the outcome the two plays give.
        /// </summary>
        private static DuelResult? ResultOf(JsonFields result)
        {
            Option<DuelId> duel = DuelIn(result);
            string? outcomeName = result.RequiredString(OutcomeMember);
            DuelPlay? mine = PlayIn(result, MineMember);
            string? at = TimeIn(result, AtMember);
            bool? isNew = NewIn(result);
            if (outcomeName == VoidOutcome)
            {
                result.RejectUnknownFields();
                return duel.TryGet(out DuelId? voided) && mine != null && at != null && isNew != null
                    ? new DuelResult.Voided(voided, mine, at, isNew.Value)
                    : null;
            }

            Option<DuelOutcome> outcome = outcomeName == null ? Option.None<DuelOutcome>() : OutcomeNamed(outcomeName);
            if (outcomeName != null && !outcome.HasValue)
            {
                result.Report(OutcomeMember, "names no outcome of a duel");
            }

            DuelPlay? theirs = PlayIn(result, TheirsMember);
            bool opponentRead = OptionalNameIn(result, OpponentMember, out Option<LeagueName> opponent);
            bool ratingRead = OptionalChangeIn(result, RatingMember, out Option<DuelRatingChange> rating);
            result.RejectUnknownFields();
            if (!duel.TryGet(out DuelId? id) || !outcome.TryGet(out DuelOutcome named) || mine == null || theirs == null || at == null
                || isNew == null || !opponentRead || !ratingRead)
            {
                return null;
            }

            var played = new DuelResult.Played(id, mine, at, isNew.Value, theirs, opponent, rating);
            if (played.Outcome != named)
            {
                result.Report(OutcomeMember, "is not the outcome that the two plays give");
                return null;
            }

            return played;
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

        /// <summary>Whether the optional name member reads: absent, as None, or a name (<see cref="AnswerFields.NameIn"/>).</summary>
        private static bool OptionalNameIn(JsonFields fields, string member, out Option<LeagueName> name)
        {
            name = Option.None<LeagueName>();
            if (fields.Optional(member) == null)
            {
                return true;
            }

            name = AnswerFields.NameIn(fields, member);
            return name.HasValue;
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

        /// <summary>Whether the result is new: true when it holds "new", which must then be true; null after reporting another value.</summary>
        private static bool? NewIn(JsonFields result)
        {
            JsonValue? isNew = result.Optional(NewMember);
            if (isNew == null)
            {
                return false;
            }

            if (isNew is JsonBoolean { Value: true })
            {
                return true;
            }

            result.Report(NewMember, "is not true, which only a result shown for the first time holds");
            return null;
        }

        private static bool? BooleanIn(JsonFields fields, string member)
        {
            JsonValue? value = fields.Required(member);
            if (value == null)
            {
                return null;
            }

            if (value is JsonBoolean boolean)
            {
                return boolean.Value;
            }

            fields.Report(member, "is not true or false");
            return null;
        }

        /// <summary>The number the two ASCII digits at the index write; null when one is not a digit.</summary>
        private static int? TwoDigits(string text, int index)
        {
            char tens = text[index];
            char units = text[index + 1];
            return tens >= '0' && tens <= '9' && units >= '0' && units <= '9' ? ((tens - '0') * 10) + (units - '0') : (int?)null;
        }
    }
}
