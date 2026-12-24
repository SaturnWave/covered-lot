using System;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A player's half of a duel's ticket: who they are, the sign beside it, and what their try came to.</summary>
    public sealed class DuelHalfPicture
    {
        private DuelHalfPicture(string name, Option<Icon> sign, TryPicture outcome)
        {
            Name = name;
            Sign = sign;
            Try = outcome;
        }

        /// <summary>"YOU", or the opponent's name in capitals: "COPPER FINCH".</summary>
        public string Name { get; }

        /// <summary>None for a player who stands no sign beside their name.</summary>
        public Option<Icon> Sign { get; }

        public TryPicture Try { get; }

        /// <summary>The player's own, with the sign the phone knows them by.</summary>
        internal static DuelHalfPicture OfThePlayer(Option<PlayerSign> sign, TryPicture outcome) =>
            new(Copy.DailyYou, sign.TryGet(out PlayerSign own) ? Option.Some(Icons.Of(own)) : Option.None<Icon>(), outcome);

        internal static DuelHalfPicture OfTheOpponent(DuelResult.Played played)
        {
            OpponentPicture opponent = OpponentPicture.Of(played);
            return new DuelHalfPicture(Copy.Caps(opponent.Whole), opponent.Sign, TryPicture.Of(played.Theirs));
        }
    }

    /// <summary>What stands beside the player's half of a duel's ticket. Closed set.</summary>
    public abstract class OtherHalfPicture
    {
        private OtherHalfPicture()
        {
        }

        /// <summary>The opponent's half.</summary>
        public sealed class Theirs : OtherHalfPicture
        {
            internal Theirs(DuelHalfPicture half) => Half = half;

            public DuelHalfPicture Half { get; }
        }

        /// <summary>A free place while the server is asked: "ONE MOMENT", once it takes a while.</summary>
        public sealed class Asked : OtherHalfPicture
        {
            internal Asked()
            {
            }

            public string Word { get; } = Copy.DailyAsking;
        }

        /// <summary>A free place: who is to come, or what keeps them, and what the player should know meanwhile, each sentence line by line.</summary>
        public sealed class Free : OtherHalfPicture
        {
            internal Free(string heading, ReadOnlyArray<string> sentence, ReadOnlyArray<string> after)
            {
                Heading = heading;
                Sentence = sentence;
                After = after;
            }

            /// <summary>"A RIVAL"</summary>
            public string Heading { get; }

            /// <summary>"It waits for" "a rival," "for 7 days."</summary>
            public ReadOnlyArray<string> Sentence { get; }

            /// <summary>"You see the result" "in DUELS."</summary>
            public ReadOnlyArray<string> After { get; }
        }

        /// <summary>No half, and none to come: the ticket is torn beside the player's.</summary>
        public sealed class TornOff : OtherHalfPicture
        {
            internal TornOff(ReadOnlyArray<string> why) => Why = why;

            /// <summary>"Nobody took it" "in 7 days."</summary>
            public ReadOnlyArray<string> Why { get; }

            /// <summary>"Your rating" "does not change."</summary>
            public ReadOnlyArray<string> RatingStays { get; } = Copy.RatingStaysLines;
        }
    }

    /// <summary>What is printed on the foot of a duel's ticket, under its two halves. Closed set.</summary>
    public abstract class DuelFootPicture
    {
        private DuelFootPicture()
        {
        }

        /// <summary>What the duel made of the player's rating.</summary>
        public sealed class RatingChanged : DuelFootPicture
        {
            internal RatingChanged(DuelRatingChange change)
            {
                Before = Copy.RatingNumber(change.Before);
                After = Copy.RatingNumber(change.After);
                Change = Copy.RatingChange(change);
            }

            /// <summary>"RATING"</summary>
            public string Heading { get; } = Copy.DuelRating;

            /// <summary>"1,574"</summary>
            public string Before { get; }

            /// <summary>"1,586"</summary>
            public string After { get; }

            /// <summary>"+12"</summary>
            public string Change { get; }
        }

        /// <summary>After a friend duel, where the rating's change would stand: that there is none.</summary>
        public sealed class RatingKept : DuelFootPicture
        {
            internal RatingKept()
            {
            }

            public string Sentence { get; } = Copy.FriendDuelsKeepRating;
        }

        /// <summary>How far the player's own try is: one line in two parts that each stay whole, "YOUR TRY" "IS IN".</summary>
        public sealed class Headline : DuelFootPicture
        {
            internal Headline(string start, string end)
            {
                Start = start;
                End = end;
            }

            public string Start { get; }

            public string End { get; }

            /// <summary>
            /// Its lines on a ticket of this form: one on a square window, each part on its own on the narrower ones, and on a wide
            /// one, where the foot stands upright beside the halves, the first part's words under each other too.
            /// </summary>
            public ReadOnlyArray<string> LinesOn(TicketForm form) => form switch
            {
                TicketForm.Square => ReadOnlyArray.Of(Start + " " + End),
                TicketForm.Wide => ReadOnlyArray.CopyOf(Start.Split(' ').Append(End)),
                _ => ReadOnlyArray.Of(Start, End),
            };
        }

        /// <summary>Nothing but the stamp that lies there.</summary>
        public sealed class Bare : DuelFootPicture
        {
            internal Bare()
            {
            }
        }
    }

    /// <summary>The stamp across a duel's ticket.</summary>
    public sealed class DuelStampPicture
    {
        private DuelStampPicture(string word, bool isLoud, bool isLong = false)
        {
            Word = word;
            Parts = PartsOf(word);
            IsLoud = isLoud;
            IsLong = isLong;
        }

        /// <summary>"YOU WON"</summary>
        public string Word { get; }

        /// <summary>Its words, for a window that stamps them one under the other.</summary>
        public ReadOnlyArray<string> Parts { get; }

        /// <summary>Whether it is the red stamp of a win; any other is quiet.</summary>
        public bool IsLoud { get; }

        /// <summary>Whether its word is so long that it is printed smaller, to take the room the others take.</summary>
        public bool IsLong { get; }

        internal static DuelStampPicture Of(DuelResult result) => result switch
        {
            DuelResult.Played { Outcome: DuelOutcome.Won } => new DuelStampPicture(Copy.YouWon, isLoud: true),
            DuelResult.Played { Outcome: DuelOutcome.Drawn } => new DuelStampPicture(Copy.ADraw, isLoud: false),
            DuelResult.Played { Outcome: DuelOutcome.Lost } => new DuelStampPicture(Copy.YouLost, isLoud: false),
            DuelResult.Voided => new DuelStampPicture(Copy.NoRival, isLoud: false),
            DuelResult.Withdrawn => new DuelStampPicture(Copy.DuelCalledOff, isLoud: false, isLong: true),
            _ => throw new ArgumentOutOfRangeException(nameof(result), "There is no stamp for this kind of result."),
        };

        private static ReadOnlyArray<string> PartsOf(string word) => ReadOnlyArray.CopyOf(word.Split(' '));
    }

    /// <summary>What the main plate of a duel's page does. Closed set.</summary>
    public enum DuelEndedAct
    {
        /// <summary>Plays another rated duel.</summary>
        StartADuel,

        /// <summary>Sends the record once more that had no answer.</summary>
        SendAgain,
    }

    /// <summary>The main plate of a duel's page.</summary>
    public sealed class DuelEndedPlatePicture
    {
        internal DuelEndedPlatePicture(DuelEndedAct act, string text)
        {
            Act = act;
            Text = text;
        }

        public DuelEndedAct Act { get; }

        /// <summary>"NEXT DUEL"</summary>
        public string Text { get; }
    }

    /// <summary>A plate that watches a try of a duel that is over.</summary>
    public sealed class WatchPlatePicture
    {
        private static readonly ReadOnlyArray<WatchPlatePicture> Both = ReadOnlyArray.Of(
            new WatchPlatePicture(DuelSide.Mine, Copy.WatchYours),
            new WatchPlatePicture(DuelSide.Theirs, Copy.WatchTheirs));

        private WatchPlatePicture(DuelSide side, string text)
        {
            Side = side;
            Text = text;
        }

        public DuelSide Side { get; }

        /// <summary>"WATCH YOURS"</summary>
        public string Text { get; }

        /// <summary>A plate for each try of the duel that can be watched now.</summary>
        internal static ReadOnlyArray<WatchPlatePicture> AllOf(DuelStanding standing) => standing is DuelStanding.Over over
            ? ReadOnlyArray.CopyOf(Both.Where(plate => over.CanWatch(plate.Side)))
            : ReadOnlyArray.Empty<WatchPlatePicture>();
    }

    /// <summary>The way, in the page's corner, never to meet the opponent again.</summary>
    public sealed class DuelBlockPicture
    {
        private DuelBlockPicture(bool isDone)
        {
            IsDone = isDone;
            Word = isDone ? Copy.BlockedWord : Copy.BlockWord;
        }

        /// <summary>"BLOCK", or "BLOCKED" once the server keeps it.</summary>
        public string Word { get; }

        /// <summary>Whether it is done, and takes no more press.</summary>
        public bool IsDone { get; }

        /// <summary>There is an opponent to block after a duel that both have played, unless they have left the game.</summary>
        internal static Option<DuelBlockPicture> Of(DuelStanding standing) =>
            standing is DuelStanding.Over { Result: DuelResult.Played { Opponent: { HasValue: true } } played }
                ? Option.Some(new DuelBlockPicture(played.Talk.IsBlocked))
                : Option.None<DuelBlockPicture>();
    }

    /// <summary>
    /// What a duel's own page shows once the player's try in it has ended (Q168), as the design the user picked draws it
    /// (Q199, docs/design-q198/pick/result.html): one ticket with the player's half and what stands beside it, its foot, the
    /// stamp across them, what the two have said to each other since, and the plates. Where the design has no state, for a try
    /// without a connection or a friend who is playing, the page is that of the result that waits, with its own words. It holds
    /// every string the page shows.
    /// </summary>
    public sealed class DuelEndedPicture
    {
        private DuelEndedPicture(
            AppScreen.DuelEnded screen, TryPicture mine, Option<string> par, OtherHalfPicture other, DuelFootPicture foot, Option<DuelStampPicture> stamp,
            Option<DuelEndedPlatePicture> main, bool leadsToTheDuels)
        {
            Mine = DuelHalfPicture.OfThePlayer(screen.Sign, mine);
            Par = par;
            Other = other;
            Foot = foot;
            Stamp = stamp;
            Outcome = screen.Standing is DuelStanding.Over { Result: DuelResult.Played played } ? Option.Some(played.Outcome) : Option.None<DuelOutcome>();
            Main = main;
            Duels = leadsToTheDuels ? Option.Some(Copy.DuelsPlate) : Option.None<string>();
            IsAsking = screen.Notice == DuelNotice.Asking;
            Replays = WatchPlatePicture.AllOf(screen.Standing);
            ReplaysStay = Replays.IsEmpty ? Option.None<string>() : Option.Some(Copy.ReplaysStay);
            Block = DuelBlockPicture.Of(screen.Standing);
            Lines = DuelLinesPicture.Of(screen.Standing);
            LinesSlip = LinesSlipPicture.Of(screen);
            Slip = SlipOver(screen);
        }

        public DuelHalfPicture Mine { get; }

        /// <summary>"PAR 3", of the lot both play; None when neither has sent a try.</summary>
        public Option<string> Par { get; }

        public OtherHalfPicture Other { get; }

        public DuelFootPicture Foot { get; }

        /// <summary>None while the duel is not over.</summary>
        public Option<DuelStampPicture> Stamp { get; }

        /// <summary>How it ended for the player, which leaves one of the two halves dull unless it is a draw; None while it has no result, and for a duel without one.</summary>
        public Option<DuelOutcome> Outcome { get; }

        /// <summary>The page's red plate; None while the server is asked to count the try.</summary>
        public Option<DuelEndedPlatePicture> Main { get; }

        /// <summary>"DUELS", the plate back to the duels' page; None once the duel is over.</summary>
        public Option<string> Duels { get; }

        /// <summary>Whether the server is being asked for the next duel: the main plate stays down and takes no press until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The plates that watch the duel's tries, the player's own first; none while the duel is not over, or its tries are kept no more.</summary>
        public ReadOnlyArray<WatchPlatePicture> Replays { get; }

        /// <summary>"Replays stay 30 days.", under those plates.</summary>
        public Option<string> ReplaysStay { get; }

        /// <summary>None when the duel has no opponent, or one who has left the game.</summary>
        public Option<DuelBlockPicture> Block { get; }

        /// <summary>What the two have said to each other; None where the ticket has no place for it.</summary>
        public Option<DuelLinesPicture> Lines { get; }

        /// <summary>The slip over the page that offers the lines to say; None while the player is not choosing one.</summary>
        public Option<LinesSlipPicture> LinesSlip { get; }

        /// <summary>Any other slip over the page; None when nothing is to be asked or said.</summary>
        public Option<SlipPicture> Slip { get; }

        public static DuelEndedPicture Of(AppScreen.DuelEnded screen) => screen.Standing switch
        {
            DuelStanding.Sending sending => OwnTryAlone(screen, sending.Result, new OtherHalfPicture.Asked(), new DuelFootPicture.Bare(), Option.None<DuelEndedPlatePicture>()),
            DuelStanding.Unsent unsent => OwnTryAlone(
                screen, unsent.Result,
                new OtherHalfPicture.Free(
                    Copy.NoConnection, Copy.SendingNeedsLines, unsent.Due.TryGet(out NearMoment? due) ? Copy.SendByLines(due) : ReadOnlyArray.Of(Copy.DuelTryDayOver)),
                new DuelFootPicture.Headline(Copy.NotSentStart, Copy.NotSentEnd),
                Option.Some(new DuelEndedPlatePicture(DuelEndedAct.SendAgain, Copy.TryAgain))),
            DuelStanding.Waiting waiting => WhileItWaits(screen, waiting.Result),
            DuelStanding.Over over => Ended(screen, over.Result),
            _ => throw new ArgumentOutOfRangeException(nameof(screen), "A duel has no page of its own in this standing."),
        };

        /// <summary>The player's own try, which the server has not counted yet.</summary>
        private static DuelEndedPicture OwnTryAlone(
            AppScreen.DuelEnded screen, DailyResult mine, OtherHalfPicture other, DuelFootPicture foot, Option<DuelEndedPlatePicture> main) =>
            new(screen, TryPicture.Of(mine), Option.Some(Copy.DailyParFlag(mine.Par.Bays.Value)), other, foot, Option.None<DuelStampPicture>(), main, leadsToTheDuels: true);

        private static DuelEndedPicture WhileItWaits(AppScreen.DuelEnded screen, DuelWaiting result) => new(
            screen,
            TryPicture.Of(result.Mine),
            TryPicture.ParOf(result.Mine),
            result.Kind == DuelKind.Friend
                ? new OtherHalfPicture.Free(Copy.YourFriend, Copy.FriendHasTheCodeLines, Copy.ResultInDuelsLines)
                : new OtherHalfPicture.Free(Copy.ARival, Copy.WaitsForARivalLines, Copy.ResultInDuelsLines),
            new DuelFootPicture.Headline(Copy.YourTryIsInStart, Copy.YourTryIsInEnd),
            Option.None<DuelStampPicture>(),
            Option.Some(new DuelEndedPlatePicture(DuelEndedAct.StartADuel, Copy.StartAnother)),
            leadsToTheDuels: true);

        private static DuelEndedPicture Ended(AppScreen.DuelEnded screen, DuelResult result)
        {
            (OtherHalfPicture other, DuelFootPicture foot, Option<string> par) = result switch
            {
                DuelResult.Played played => (new OtherHalfPicture.Theirs(DuelHalfPicture.OfTheOpponent(played)), FootOf(played), TryPicture.ParOf(played.Mine, played.Theirs)),
                DuelResult.Voided => (new OtherHalfPicture.TornOff(Copy.NobodyTookItLines), new DuelFootPicture.Bare(), TryPicture.ParOf(result.Mine)),
                DuelResult.Withdrawn => ((OtherHalfPicture)new OtherHalfPicture.TornOff(Copy.YourRivalLeftLines), (DuelFootPicture)new DuelFootPicture.Bare(), TryPicture.ParOf(result.Mine)),
                _ => throw new ArgumentOutOfRangeException(nameof(result), "There is no page for this kind of result."),
            };

            return new(
                screen, TryPicture.Of(result.Mine), par, other, foot, Option.Some(DuelStampPicture.Of(result)),
                Option.Some(new DuelEndedPlatePicture(DuelEndedAct.StartADuel, Copy.NextDuel)), leadsToTheDuels: false);
        }

        private static DuelFootPicture FootOf(DuelResult.Played played) =>
            played.Rating.TryGet(out DuelRatingChange change) ? new DuelFootPicture.RatingChanged(change) : new DuelFootPicture.RatingKept();

        /// <summary>
        /// The question whether to block the opponent, that a line to them had no answer, or what the page says about the next
        /// duel: never two of them, as each puts the others away.
        /// </summary>
        private static Option<SlipPicture> SlipOver(AppScreen.DuelEnded screen)
        {
            if (screen.Line.TryGet(out LineStep? step))
            {
                return SlipPicture.Of(step);
            }

            Option<SlipPicture> notice = SlipPicture.Of(screen.Notice, DuelKind.Rated);
            return !notice.HasValue && screen.Standing is DuelStanding.Over { Result: DuelResult.Played played }
                ? SlipPicture.Of(screen.Block, OpponentPicture.Of(played).Whole)
                : notice;
        }
    }
}
