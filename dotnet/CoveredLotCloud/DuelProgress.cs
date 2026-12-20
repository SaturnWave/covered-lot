using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A duel's progress (docs/duel-server.md): its kind, its stage with what that stage knows, and the moments its deadlines
    /// count from. Closed: one record for each <see cref="DuelStage"/>, so that each stage holds exactly what it knows.
    /// Immutable: each step answers the progress after it. A progress is read at a moment (<see cref="ReadAt"/>), which
    /// applies every deadline passed by then, so that an overdue duel is never offered or shown as open (Q193); the hourly
    /// cleanup reads the duels nobody else reads. The module keeps it in the duel's item.
    /// </summary>
    public abstract record DuelProgress
    {
        private DuelProgress(DuelKind kind, DateTimeOffset opened)
        {
            Kind = kind;
            Opened = opened;
        }

        public DuelKind Kind { get; }

        /// <summary>The moment the duel opened, and its first player's attempt with it.</summary>
        public DateTimeOffset Opened { get; }

        /// <summary>The stage, as both ends name it.</summary>
        public DuelStage Stage => this switch
        {
            FirstPlaying => DuelStage.FirstPlaying,
            Waiting => DuelStage.Waiting,
            SecondPlaying => DuelStage.SecondPlaying,
            Ended => DuelStage.Ended,
            Unanswered => DuelStage.Unanswered,
            Withdrawn => DuelStage.Withdrawn,
            _ => throw new InvalidOperationException("The progress is of no stage of a duel."),
        };

        /// <summary>The moment the open stage's deadline passes; none once the duel has ended or gone void.</summary>
        public Option<DateTimeOffset> Due => this switch
        {
            FirstPlaying => Option.Some(Opened + DuelDeadlines.AttemptTime),
            Waiting waiting => Option.Some(waiting.Since + DuelDeadlines.WaitTime),
            SecondPlaying second => Option.Some(second.SecondOpened + DuelDeadlines.AttemptTime),
            Ended or Unanswered or Withdrawn => Option.None<DateTimeOffset>(),
            _ => throw new InvalidOperationException("The progress is of no stage of a duel."),
        };

        /// <summary>The moment the duel ended or went void; none while it is open.</summary>
        public Option<DateTimeOffset> ClosedAt => this switch
        {
            Ended ended => Option.Some(ended.At),
            Unanswered unanswered => Option.Some(unanswered.At),
            Withdrawn withdrawn => Option.Some(withdrawn.At),
            FirstPlaying or Waiting or SecondPlaying => Option.None<DateTimeOffset>(),
            _ => throw new InvalidOperationException("The progress is of no stage of a duel."),
        };

        /// <summary>
        /// The moment until which the duel is kept, its replays with it: 30 days after it ended or went void, when the hourly
        /// cleanup deletes it; none while it is open.
        /// </summary>
        public Option<DateTimeOffset> KeptUntil =>
            ClosedAt.TryGet(out DateTimeOffset closed) ? Option.Some(closed + DuelDeadlines.KeptAfterEnd) : Option.None<DateTimeOffset>();

        /// <summary>A duel opened at the moment by its first player, whose attempt opens with it.</summary>
        public static DuelProgress Open(DuelKind kind, DateTimeOffset now) => new FirstPlaying(kind, now);

        /// <summary>
        /// The progress at the moment: this one with every deadline passed by then applied, in order. An attempt not sent by
        /// its deadline counts as a concession from that deadline on (Q193), and a first result that has waited 7 days leaves
        /// the duel unanswered. A deadline has passed at its very moment, so an attempt sent then is late.
        /// </summary>
        public DuelProgress ReadAt(DateTimeOffset now)
        {
            DuelProgress progress = this;
            while (progress.Due.TryGet(out DateTimeOffset due) && now >= due)
            {
                progress = progress.Overdue(due);
            }

            return progress;
        }

        /// <summary>
        /// The progress once the player in <paramref name="seat"/> sends their attempt's counted result at the moment; none
        /// when, read at that moment, the duel waits for no attempt from that seat: the attempt is late or sent already, or the
        /// other seat's attempt is the open one.
        /// </summary>
        public Option<DuelProgress> Send(DuelSeat seat, DailyResult result, DateTimeOffset now) => (ReadAt(now), seat) switch
        {
            (FirstPlaying, DuelSeat.First) =>
                Option.Some<DuelProgress>(new Waiting(Kind, Opened, new DuelPlay.Counted(result), now)),
            (SecondPlaying second, DuelSeat.Second) =>
                Option.Some<DuelProgress>(new Ended(Kind, Opened, second.First, new DuelPlay.Counted(result), now)),
            _ => Option.None<DuelProgress>(),
        };

        /// <summary>
        /// The progress once a second player takes the duel at the moment, their attempt opening with it; none when, read at
        /// that moment, no first result waits.
        /// </summary>
        public Option<DuelProgress> Take(DateTimeOffset now) => ReadAt(now) is Waiting waiting
            ? Option.Some<DuelProgress>(new SecondPlaying(Kind, Opened, waiting.First, waiting.Since, now))
            : Option.None<DuelProgress>();

        /// <summary>
        /// The progress once the duel is withdrawn at the moment: one of its players deleted their online data (Q115), or the
        /// call that opened it lost the race to open its player's attempt. Void, with no result and no rating change, the first
        /// player's play kept when it was in, unless it had ended or gone void by then, which stays as it was.
        /// </summary>
        public DuelProgress Withdraw(DateTimeOffset now) => ReadAt(now) switch
        {
            FirstPlaying => new Withdrawn(Kind, Opened, Option.None<DuelPlay>(), now),
            Waiting waiting => new Withdrawn(Kind, Opened, Option.Some(waiting.First), now),
            SecondPlaying second => new Withdrawn(Kind, Opened, Option.Some(second.First), now),
            var closed => closed,
        };

        /// <summary>The stage after this one's deadline, which passed at the moment given.</summary>
        private DuelProgress Overdue(DateTimeOffset due) => this switch
        {
            FirstPlaying => new Waiting(Kind, Opened, new DuelPlay.Unsent(), due),
            Waiting waiting => new Unanswered(Kind, Opened, waiting.First, due),
            SecondPlaying second => new Ended(Kind, Opened, second.First, new DuelPlay.Unsent(), due),
            _ => throw new InvalidOperationException("A duel that has ended or gone void has no deadline."),
        };

        /// <summary>The first player's attempt is open.</summary>
        public sealed record FirstPlaying : DuelProgress
        {
            internal FirstPlaying(DuelKind kind, DateTimeOffset opened)
                : base(kind, opened)
            {
            }
        }

        /// <summary>
        /// The first result is in, hidden, and waits for a second player since the moment it came to be: its send, or its
        /// attempt's deadline.
        /// </summary>
        public sealed record Waiting : DuelProgress
        {
            internal Waiting(DuelKind kind, DateTimeOffset opened, DuelPlay first, DateTimeOffset since)
                : base(kind, opened)
            {
                First = first;
                Since = since;
            }

            public DuelPlay First { get; }

            public DateTimeOffset Since { get; }
        }

        /// <summary>
        /// The second player's attempt is open, since the moment they took the duel; the first result still waits for its
        /// opponent's, since the moment it came to be.
        /// </summary>
        public sealed record SecondPlaying : DuelProgress
        {
            internal SecondPlaying(DuelKind kind, DateTimeOffset opened, DuelPlay first, DateTimeOffset since, DateTimeOffset secondOpened)
                : base(kind, opened)
            {
                First = first;
                Since = since;
                SecondOpened = secondOpened;
            }

            public DuelPlay First { get; }

            /// <summary>The moment the first result came to be, as it was while it waited: its send, or its attempt's deadline.</summary>
            public DateTimeOffset Since { get; }

            public DateTimeOffset SecondOpened { get; }
        }

        /// <summary>Both results are in and compared.</summary>
        public sealed record Ended : DuelProgress
        {
            internal Ended(DuelKind kind, DateTimeOffset opened, DuelPlay first, DuelPlay second, DateTimeOffset at)
                : base(kind, opened)
            {
                First = first;
                Second = second;
                At = at;
            }

            public DuelPlay First { get; }

            public DuelPlay Second { get; }

            /// <summary>The moment it ended: the second result's send, or its attempt's deadline.</summary>
            public DateTimeOffset At { get; }

            /// <summary>How the duel came out for the player in the seat (Q192), their play compared with the other's.</summary>
            public DuelOutcome OutcomeFor(DuelSeat seat) => seat switch
            {
                DuelSeat.First => DuelRules.Compare(First, Second),
                DuelSeat.Second => DuelRules.Compare(Second, First),
                _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
            };
        }

        /// <summary>Void: no second player took the first result within 7 days (Q193).</summary>
        public sealed record Unanswered : DuelProgress
        {
            internal Unanswered(DuelKind kind, DateTimeOffset opened, DuelPlay first, DateTimeOffset at)
                : base(kind, opened)
            {
                First = first;
                At = at;
            }

            public DuelPlay First { get; }

            /// <summary>The moment it went void: 7 days after its first result came to be.</summary>
            public DateTimeOffset At { get; }
        }

        /// <summary>Void: one of its players deleted their online data before it ended (Q115).</summary>
        public sealed record Withdrawn : DuelProgress
        {
            internal Withdrawn(DuelKind kind, DateTimeOffset opened, Option<DuelPlay> first, DateTimeOffset at)
                : base(kind, opened)
            {
                First = first;
                At = at;
            }

            /// <summary>The first player's play; None when their attempt was still open.</summary>
            public Option<DuelPlay> First { get; }

            /// <summary>The moment it went void: the deletion's.</summary>
            public DateTimeOffset At { get; }
        }
    }
}
