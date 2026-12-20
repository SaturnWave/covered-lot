using System;
using System.Collections.Generic;
using System.Linq;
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
    /// it. A side has no "player" and no "name" once its player deleted their online data, which only a duel that ended or
    /// went void can lose (Q115). Moments are Unix seconds (<see cref="DuelJson.MomentJson"/>). Only the module writes it, so
    /// a stored value reads only when writing it back gives the same value.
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

            if (!HasItsSides(progress, second))
            {
                throw new ArgumentException("A duel has a second player once one took it, and none before.", nameof(second));
            }

            if (!NamesItsPlayers(progress, first, second))
            {
                throw new ArgumentException("A duel names each of its players while it is open.", nameof(first));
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

        /// <summary>
        /// The value of the item's due key, which the hourly cleanup searches (<see cref="DuelCleanup"/>): the Unix seconds of
        /// the moment it has something to do with the duel, the stored stage's deadline while the duel is open, and then the
        /// moment until which the duel is kept.
        /// </summary>
        public long DueKey =>
            Progress.Due.TryGet(out DateTimeOffset due) ? due.ToUnixTimeSeconds()
            : Progress.KeptUntil.TryGet(out DateTimeOffset until) ? until.ToUnixTimeSeconds()
            : throw new InvalidOperationException("The duel has neither a deadline nor a moment until which it is kept.");

        /// <summary>The players the duel names: those who took part, but for one who deleted their online data.</summary>
        public IReadOnlyList<DuelOpponent> Players =>
            new[] { Option.Some(First), Second }
                .SelectMany(side => side.TryGet(out DuelSide? taken) && taken.Who.TryGet(out DuelOpponent? who) ? new[] { who } : Array.Empty<DuelOpponent>())
                .ToList();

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

        /// <summary>
        /// This duel, which ended or went void, without the player, who deleted their online data: their side keeps its rating
        /// and its play and no longer says whose they were.
        /// </summary>
        public DuelState Without(string player) => new(
            Progress,
            Code,
            Unnamed(First, player),
            Second.TryGet(out DuelSide? second) ? Option.Some(Unnamed(second, player)) : Option.None<DuelSide>());

        /// <summary>The seat the player has in the duel; None when it does not name them.</summary>
        public Option<DuelSeat> SeatOf(string player)
        {
            if (First.IsOf(player))
            {
                return Option.Some(DuelSeat.First);
            }

            return Second.TryGet(out DuelSide? second) && second.IsOf(player) ? Option.Some(DuelSeat.Second) : Option.None<DuelSeat>();
        }

        /// <summary>
        /// The player's opponent; None before a second player took the duel, once the opponent deleted their online data, and
        /// when the duel does not name the player.
        /// </summary>
        public Option<DuelOpponent> OpponentOf(string player) =>
            SeatOf(player).TryGet(out DuelSeat seat) && SideIn(OtherSeat(seat)).TryGet(out DuelSide? other) ? other.Who : Option.None<DuelOpponent>();

        /// <summary>The seat across from this one.</summary>
        public static DuelSeat OtherSeat(DuelSeat seat) => seat == DuelSeat.First ? DuelSeat.Second : DuelSeat.First;

        /// <summary>The player in the seat; None for the second seat before a second player took the duel.</summary>
        public Option<DuelSide> SideIn(DuelSeat seat) => seat switch
        {
            DuelSeat.First => Option.Some(First),
            DuelSeat.Second => Second,
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };

        /// <summary>
        /// The play of the seat as the stage knows it: its counted result, or an attempt not sent in time; None while that
        /// seat's attempt is open or has not opened, and when a withdrawn duel went void before it was in.
        /// </summary>
        public Option<DuelPlay> PlayOf(DuelSeat seat) => (Progress, seat) switch
        {
            (DuelProgress.Waiting waiting, DuelSeat.First) => Option.Some(waiting.First),
            (DuelProgress.SecondPlaying second, DuelSeat.First) => Option.Some(second.First),
            (DuelProgress.Ended ended, DuelSeat.First) => Option.Some(ended.First),
            (DuelProgress.Ended ended, DuelSeat.Second) => Option.Some(ended.Second),
            (DuelProgress.Unanswered unanswered, DuelSeat.First) => Option.Some(unanswered.First),
            (DuelProgress.Withdrawn withdrawn, DuelSeat.First) => withdrawn.First,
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
                WithdrawnStage => new DuelProgress.Withdrawn(
                    kind, opened, first[PlayField] is null ? Option.None<DuelPlay>() : Option.Some(FirstPlay(first)), DuelJson.MomentIn(state, AtField, What)),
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
            HasItsSides(progress, second) && NamesItsPlayers(progress, first, second)
                ? new DuelState(progress, code, first, second)
                : throw new FormatException(What + " has other players than its stage has, or an open duel's player without their name.");

        /// <summary>Whether a second player is there exactly when the stage has one, which a withdrawn duel may or may not.</summary>
        private static bool HasItsSides(DuelProgress progress, Option<DuelSide> second) =>
            progress.Stage == DuelStage.Withdrawn || (progress.Stage is DuelStage.SecondPlaying or DuelStage.Ended) == second.HasValue;

        /// <summary>Whether each player there is named, as every player of an open duel is; one who leaves it has it withdrawn first.</summary>
        private static bool NamesItsPlayers(DuelProgress progress, DuelSide first, Option<DuelSide> second) =>
            progress.ClosedAt.HasValue || (first.Who.HasValue && (!second.TryGet(out DuelSide? taker) || taker.Who.HasValue));

        private static DuelSide Unnamed(DuelSide side, string player) => side.IsOf(player) ? side with { Who = Option.None<DuelOpponent>() } : side;

        private static JObject SideJson(DuelSide side, Option<DuelPlay> play)
        {
            var json = new JObject();
            if (side.Who.TryGet(out DuelOpponent? who))
            {
                json[PlayerField] = who.Player;
                json[LeagueAnswerJson.NameMember] = StoredJson.ArrayOf(who.Name);
            }

            json[RatingField] = DuelJson.RatingJson(side.Rating);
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
            side[PlayerField] is null
                ? Option.None<DuelOpponent>()
                : Option.Some(new DuelOpponent(StoredJson.TextIn(side, PlayerField, What), StoredJson.NameIn(side, What))),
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
