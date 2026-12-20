using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A duel as its item's state key holds it (docs/duel-server.md section 1): its progress, a friend duel's code, its first
    /// player, and its second player once one took it. Stored as
    /// <c>{"v":1,"kind":"rated","opened":1797768000,"stage":"waiting","since":1797771600,"first":{"player":"…","name":[12,345],"rating":{…},"play":{…}}}</c>,
    /// with "code" in a friend duel, always and only there (<see cref="FriendCode"/>), and the moments the stage knows: "since"
    /// while the first result waits for its opponent's, "second-opened" while
    /// the second attempt is open, and "at" once the duel ended or went void; and each side's play once the stage knows
    /// it. Moments are Unix seconds (<see cref="DuelJson.MomentJson"/>). Only the module writes it, so a stored value reads
    /// only when writing it back gives the same value.
    /// </summary>
    public sealed class DuelState
    {
        private const string What = "The duel's state";
        private const string KindField = "kind";
        private const string CodeField = "code";
        private const string OpenedField = "opened";
        private const string StageField = "stage";
        private const string SinceField = "since";
        private const string SecondOpenedField = "second-opened";
        private const string AtField = "at";
        private const string FirstField = "first";
        private const string SecondField = "second";
        private const string PlayerField = "player";
        private const string RatingField = "rating";
        private const string PlayField = "play";
        private const string FirstPlayingStage = "first-playing";
        private const string WaitingStage = "waiting";
        private const string SecondPlayingStage = "second-playing";
        private const string EndedStage = "ended";
        private const string UnansweredStage = "unanswered";
        private const string WithdrawnStage = "withdrawn";

        public DuelState(DuelProgress progress, Option<FriendCode> code, DuelSide first, Option<DuelSide> second)
        {
            if (code.HasValue != (progress.Kind == DuelKind.Friend))
            {
                throw new ArgumentException("A friend duel has its code, and a rated duel none.", nameof(code));
            }

            bool takesSecond = progress.Stage is DuelStage.SecondPlaying or DuelStage.Ended;
            bool hasNoSecond = progress.Stage is DuelStage.FirstPlaying or DuelStage.Waiting or DuelStage.Unanswered;
            if ((takesSecond && !second.HasValue) || (hasNoSecond && second.HasValue))
            {
                throw new ArgumentException("A duel has a second player once one took it, and none before.", nameof(second));
            }

            Progress = progress;
            Code = code;
            First = first;
            Second = second;
        }

        public DuelProgress Progress { get; }

        /// <summary>The code by which a friend takes a friend duel (Q196), which no answer shows before the first result is in; None in a rated duel.</summary>
        public Option<FriendCode> Code { get; }

        public DuelSide First { get; }

        /// <summary>The second player; None until one takes the duel.</summary>
        public Option<DuelSide> Second { get; }

        /// <summary>
        /// The value of the item's waiting key, which the index searches (docs/duel-server.md section 2): while the stored
        /// stage of a rated duel waits for a second player, the Unix seconds of the moment the first result began to wait;
        /// 0 otherwise, which no search reaches. A friend duel waits for its friend alone (Q196), so it is never searched.
        /// </summary>
        public long WaitingKey =>
            Progress is DuelProgress.Waiting waiting && Progress.Kind == DuelKind.Rated ? waiting.Since.ToUnixTimeSeconds() : 0;

        /// <summary>A rated duel opened at the moment by its first player, whose attempt opens with it.</summary>
        public static DuelState OpenedRated(DuelSide first, DateTimeOffset now) =>
            new(DuelProgress.Open(DuelKind.Rated, now), Option.None<FriendCode>(), first, Option.None<DuelSide>());

        /// <summary>A friend duel opened at the moment by its first player, whose attempt opens with it, and whose friend takes it by the code.</summary>
        public static DuelState OpenedForFriend(FriendCode code, DuelSide first, DateTimeOffset now) =>
            new(DuelProgress.Open(DuelKind.Friend, now), Option.Some(code), first, Option.None<DuelSide>());

        /// <summary>This duel at the moment, every deadline passed by then applied (<see cref="DuelProgress.ReadAt"/>).</summary>
        public DuelState ReadAt(DateTimeOffset now) => new(Progress.ReadAt(now), Code, First, Second);

        /// <summary>The duel once the second player given takes it at the moment; None when no first result waits then.</summary>
        public Option<DuelState> TakenBy(DuelSide second, DateTimeOffset now) =>
            Progress.Take(now).TryGet(out DuelProgress? taken)
                ? Option.Some(new DuelState(taken, Code, First, Option.Some(second)))
                : Option.None<DuelState>();

        /// <summary>The duel once the player in the seat sends their result at the moment; None when it waits for no attempt from that seat then.</summary>
        public Option<DuelState> SentBy(DuelSeat seat, DailyResult result, DateTimeOffset now) =>
            Progress.Send(seat, result, now).TryGet(out DuelProgress? sent)
                ? Option.Some(new DuelState(sent, Code, First, Second))
                : Option.None<DuelState>();

        /// <summary>
        /// The duel withdrawn at the moment (<see cref="DuelProgress.Withdraw"/>): one of its players deleted their online data,
        /// or the call that opened it found another call of its player had opened an attempt first.
        /// </summary>
        public DuelState WithdrawnAt(DateTimeOffset now) => new(Progress.Withdraw(now), Code, First, Second);

        /// <summary>The seat the player has in the duel; None when they are not one of its players.</summary>
        public Option<DuelSeat> SeatOf(string player)
        {
            if (string.Equals(First.Player, player, StringComparison.Ordinal))
            {
                return Option.Some(DuelSeat.First);
            }

            return Second.TryGet(out DuelSide? second) && string.Equals(second.Player, player, StringComparison.Ordinal)
                ? Option.Some(DuelSeat.Second)
                : Option.None<DuelSeat>();
        }

        /// <summary>The player in the seat; None for the second seat before a second player took the duel.</summary>
        public Option<DuelSide> SideIn(DuelSeat seat) => seat switch
        {
            DuelSeat.First => Option.Some(First),
            DuelSeat.Second => Second,
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };

        /// <summary>
        /// The play of the seat as the stage knows it: its counted result, or an attempt not sent in time; None while that
        /// seat's attempt is open or has not opened, and in a withdrawn duel, which keeps no play.
        /// </summary>
        public Option<DuelPlay> PlayOf(DuelSeat seat) => (Progress, seat) switch
        {
            (DuelProgress.Waiting waiting, DuelSeat.First) => Option.Some(waiting.First),
            (DuelProgress.SecondPlaying second, DuelSeat.First) => Option.Some(second.First),
            (DuelProgress.Ended ended, DuelSeat.First) => Option.Some(ended.First),
            (DuelProgress.Ended ended, DuelSeat.Second) => Option.Some(ended.Second),
            (DuelProgress.Unanswered unanswered, DuelSeat.First) => Option.Some(unanswered.First),
            _ => Option.None<DuelPlay>(),
        };

        public JObject ToJson()
        {
            var state = new JObject
            {
                [StoredJson.VersionField] = StoredJson.Version,
                [KindField] = DuelAnswerJson.NameOf(Progress.Kind),
                [OpenedField] = DuelJson.MomentJson(Progress.Opened),
                [StageField] = StageName(Progress.Stage),
            };
            if (Code.TryGet(out FriendCode? code))
            {
                state[CodeField] = code.Text;
            }

            switch (Progress)
            {
                case DuelProgress.Waiting waiting:
                    state[SinceField] = DuelJson.MomentJson(waiting.Since);
                    break;
                case DuelProgress.SecondPlaying second:
                    state[SinceField] = DuelJson.MomentJson(second.Since);
                    state[SecondOpenedField] = DuelJson.MomentJson(second.SecondOpened);
                    break;
            }

            if (Progress.ClosedAt.TryGet(out DateTimeOffset at))
            {
                state[AtField] = DuelJson.MomentJson(at);
            }

            state[FirstField] = SideJson(First, PlayOf(DuelSeat.First));
            if (Second.TryGet(out DuelSide? secondSide))
            {
                state[SecondField] = SideJson(secondSide, PlayOf(DuelSeat.Second));
            }

            return state;
        }

        /// <summary>Reads a stored state. Throws <see cref="FormatException"/> for any value that <see cref="ToJson"/> would not write.</summary>
        public static DuelState FromJson(JToken stored)
        {
            if (!(stored is JObject state) || StoredJson.CountIn(state, StoredJson.VersionField, StoredJson.Version, What) != StoredJson.Version)
            {
                throw new FormatException(What + " is not an object of v 1.");
            }

            DuelKind kind = StoredJson.NamedIn(state, KindField, DuelAnswerJson.KindNamed, What);
            Option<FriendCode> code = kind == DuelKind.Friend ? Option.Some(CodeIn(state)) : Option.None<FriendCode>();
            DateTimeOffset opened = DuelJson.MomentIn(state, OpenedField, What);
            JObject first = SideObject(state, FirstField);
            Option<JObject> second = state[SecondField] is null ? Option.None<JObject>() : Option.Some(SideObject(state, SecondField));
            DuelProgress progress = StoredJson.TextIn(state, StageField, What) switch
            {
                FirstPlayingStage => new DuelProgress.FirstPlaying(kind, opened),
                WaitingStage => new DuelProgress.Waiting(kind, opened, FirstPlay(first), DuelJson.MomentIn(state, SinceField, What)),
                SecondPlayingStage => new DuelProgress.SecondPlaying(
                    kind, opened, FirstPlay(first), DuelJson.MomentIn(state, SinceField, What), DuelJson.MomentIn(state, SecondOpenedField, What)),
                EndedStage => new DuelProgress.Ended(
                    kind, opened, FirstPlay(first), DuelJson.PlayIn(SecondOf(second), PlayField, What), DuelJson.MomentIn(state, AtField, What)),
                UnansweredStage => new DuelProgress.Unanswered(kind, opened, FirstPlay(first), DuelJson.MomentIn(state, AtField, What)),
                WithdrawnStage => new DuelProgress.Withdrawn(kind, opened, DuelJson.MomentIn(state, AtField, What)),
                _ => throw new FormatException(What + " has a stage that names none."),
            };

            DuelState read = TryRead(
                progress, code, SideOf(first), second.TryGet(out JObject? secondObject) ? Option.Some(SideOf(secondObject)) : Option.None<DuelSide>());
            if (!DuelJson.SameAsWritten(read.ToJson(), state))
            {
                throw new FormatException(What + " holds other fields than its stage and its players' plays give.");
            }

            return read;
        }

        private static DuelState TryRead(DuelProgress progress, Option<FriendCode> code, DuelSide first, Option<DuelSide> second) =>
            (progress.Stage is DuelStage.SecondPlaying or DuelStage.Ended) == second.HasValue
            || progress.Stage == DuelStage.Withdrawn
                ? new DuelState(progress, code, first, second)
                : throw new FormatException(What + " has a second player at a stage that has none, or none at a stage that has one.");

        private static JObject SideJson(DuelSide side, Option<DuelPlay> play)
        {
            var json = new JObject
            {
                [PlayerField] = side.Player,
                [LeagueAnswerJson.NameMember] = StoredJson.ArrayOf(side.Name),
                [RatingField] = DuelJson.RatingJson(side.Rating),
            };
            if (play.TryGet(out DuelPlay? played))
            {
                json[PlayField] = DuelJson.PlayJson(played);
            }

            return json;
        }

        private static JObject SideObject(JObject state, string field) =>
            state[field] is JObject side ? side : throw new FormatException(What + " has no " + field + " player.");

        private static JObject SecondOf(Option<JObject> second) =>
            second.TryGet(out JObject? side) ? side : throw new FormatException(What + " has ended with no second player.");

        private static DuelPlay FirstPlay(JObject first) => DuelJson.PlayIn(first, PlayField, What);

        private static DuelSide SideOf(JObject side) => new(
            StoredJson.TextIn(side, PlayerField, What),
            StoredJson.NameIn(side, What),
            DuelJson.RatingIn(side, RatingField, What));

        private static FriendCode CodeIn(JObject state) =>
            FriendCode.Parse(StoredJson.TextIn(state, CodeField, What)).TryGet(out FriendCode? code)
                ? code
                : throw new FormatException(What + " has a code that is no friend duel's.");

        private static string StageName(DuelStage stage) => stage switch
        {
            DuelStage.FirstPlaying => FirstPlayingStage,
            DuelStage.Waiting => WaitingStage,
            DuelStage.SecondPlaying => SecondPlayingStage,
            DuelStage.Ended => EndedStage,
            DuelStage.Unanswered => UnansweredStage,
            DuelStage.Withdrawn => WithdrawnStage,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Not a stage of a duel."),
        };
    }
}
