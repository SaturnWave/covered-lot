using System;
using System.Collections.Generic;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>One of the counts under the player's rating: "13" "WON".</summary>
    public sealed class DuelCountPicture
    {
        internal DuelCountPicture(int count, string word)
        {
            Count = Copy.DuelNumber(count);
            Word = word;
        }

        public string Count { get; }

        public string Word { get; }
    }

    /// <summary>
    /// The stub on top of the rating while the player has a try that is not in: one they can go on with, or one that has ended
    /// and waits for a connection.
    /// </summary>
    public sealed class DuelTryStubPicture
    {
        private DuelTryStubPicture(ReadOnlyArray<string> headline, string sentence, Option<DuelId> page)
        {
            Start = headline[0];
            End = headline[1];
            Sentence = sentence;
            Page = page;
        }

        /// <summary>"YOUR TRY", the first of the headline's two parts, which each stay on one line.</summary>
        public string Start { get; }

        /// <summary>"IS OPEN", or "IS NOT SENT".</summary>
        public string End { get; }

        /// <summary>"Send it by tomorrow, 14:20."</summary>
        public string Sentence { get; }

        /// <summary>The duel whose own page a press opens; None for a try to go on with, which the page's plate does.</summary>
        public Option<DuelId> Page { get; }

        internal static Option<DuelTryStubPicture> Of(DuelsPage page) =>
            page.Open.TryGet(out OpenDuel? open) ? Option.Some(new DuelTryStubPicture(Copy.DuelTryOpenLines, Copy.InOneLine(Copy.SendByLines(open.Due)), Option.None<DuelId>()))
            : page.Unsent.TryGet(out UnsentDuel? unsent) ? Option.Some(new DuelTryStubPicture(
                Copy.DuelTryNotSentLines, unsent.Due.TryGet(out NearMoment? due) ? Copy.InOneLine(Copy.SendByLines(due)) : Copy.DuelTryDayOver, Option.Some(unsent.Duel)))
            : Option.None<DuelTryStubPicture>();
    }

    /// <summary>Where the page's three small plates lead. Closed set.</summary>
    public enum DuelWay
    {
        /// <summary>To a new duel with a friend.</summary>
        PlayAFriend,

        /// <summary>To the page where a friend's code is typed.</summary>
        EnterACode,

        RatingBoard,
    }

    /// <summary>One of the page's three small plates: its icon and its words on two lines.</summary>
    public sealed class DuelWayPicture
    {
        internal DuelWayPicture(DuelWay way, Icon icon, ReadOnlyArray<string> words, bool isOpen)
        {
            Way = way;
            Icon = icon;
            Top = words[0];
            Bottom = words[1];
            IsOpen = isOpen;
        }

        public DuelWay Way { get; }

        public Icon Icon { get; }

        /// <summary>"PLAY A"</summary>
        public string Top { get; }

        /// <summary>"FRIEND"</summary>
        public string Bottom { get; }

        /// <summary>Whether the plate takes a press: a player with a try open finishes that one first (Q193).</summary>
        public bool IsOpen { get; }
    }

    /// <summary>One of the three places for results that wait for a rival. Closed set.</summary>
    public abstract class WaitingPlacePicture
    {
        private WaitingPlacePicture()
        {
        }

        /// <summary>The player's half of a duel, its other half torn off.</summary>
        public sealed class Half : WaitingPlacePicture
        {
            internal Half(WaitingDuel waiting)
            {
                Duel = waiting.Duel;
                Try = TryPicture.Of(waiting.Result.Mine);
                Under = waiting.Result.Kind == DuelKind.Friend ? Copy.DuelFriend
                    : waiting.Since.TryGet(out NearMoment? since) ? Copy.DayOf(since)
                    : string.Empty;
            }

            public DuelId Duel { get; }

            public TryPicture Try { get; }

            /// <summary>Since when it waits, "TODAY", or "FRIEND" for one a friend has taken.</summary>
            public string Under { get; }
        }

        /// <summary>A friend duel nobody has taken: the ticket is whole, with the code to send on its other half.</summary>
        public sealed class WithCode : WaitingPlacePicture
        {
            internal WithCode(WaitingDuel waiting, FriendCode code)
            {
                Duel = waiting.Duel;
                Try = TryPicture.Of(waiting.Result.Mine);
                CodeTop = code.Text.Substring(0, CodeSoFar.GroupLength);
                CodeBottom = code.Text.Substring(CodeSoFar.GroupLength);
            }

            public DuelId Duel { get; }

            public TryPicture Try { get; }

            /// <summary>"FRIEND"</summary>
            public string Under { get; } = Copy.DuelFriend;

            /// <summary>"7KQ4"</summary>
            public string CodeTop { get; }

            /// <summary>"MXT9"</summary>
            public string CodeBottom { get; }
        }

        /// <summary>A place for one more.</summary>
        public sealed class Free : WaitingPlacePicture
        {
            internal Free()
            {
            }
        }

        /// <summary>The page's three places: the results, the newest first as in the list under them, and then the free ones.</summary>
        internal static ReadOnlyArray<WaitingPlacePicture> AllOf(DuelsPage page)
        {
            var places = new List<WaitingPlacePicture>(DuelRules.MostWaiting);
            for (int index = page.Waiting.Count - 1; index >= 0; index--)
            {
                WaitingDuel waiting = page.Waiting[index];
                places.Add(waiting.Result.Code.TryGet(out FriendCode? code) ? new WithCode(waiting, code) : new Half(waiting));
            }

            while (places.Count < DuelRules.MostWaiting)
            {
                places.Add(new Free());
            }

            return ReadOnlyArray.CopyOf(places);
        }
    }

    /// <summary>A duel that is over, in the page's list. Closed set.</summary>
    public abstract class DuelRowPicture
    {
        private DuelRowPicture(DuelResult result, bool hasNewLine = false)
        {
            Duel = result.Duel;
            Badge = result.IsNew || hasNewLine ? Option.Some(Copy.NewBadge) : Option.None<string>();
        }

        /// <summary>The duel whose own page a press opens.</summary>
        public DuelId Duel { get; }

        /// <summary>"NEW" on a result the player has not been shown, or whose opponent has said a line they have not been shown (Q232); None after.</summary>
        public Option<string> Badge { get; }

        /// <summary>Both tries are in: the two halves of one ticket, the player's and their opponent's, with "TO" between them.</summary>
        public sealed class Played : DuelRowPicture
        {
            internal Played(DuelResult.Played result, bool hasNewLine)
                : base(result, hasNewLine)
            {
                Outcome = result.Outcome;
                Word = result.Outcome switch
                {
                    DuelOutcome.Won => Copy.DuelWon,
                    DuelOutcome.Drawn => Copy.DuelDrew,
                    DuelOutcome.Lost => Copy.DuelLost,
                    _ => throw new ArgumentOutOfRangeException(nameof(result), result.Outcome, "The list has no word for this outcome."),
                };
                Friend = result.Kind == DuelKind.Friend ? Option.Some(Copy.DuelFriend) : Option.None<string>();
                Change = result.Rating.TryGet(out DuelRatingChange change) ? Option.Some(Copy.RatingChange(change)) : Option.None<string>();
                Mine = TryPicture.Of(result.Mine);
                Theirs = TryPicture.Of(result.Theirs);
                Opponent = OpponentPicture.Of(result);
            }

            /// <summary>Whose half stands out: the winner's is bright and the other dull, and after a draw both are bright.</summary>
            public DuelOutcome Outcome { get; }

            /// <summary>"WON"</summary>
            public string Word { get; }

            /// <summary>"FRIEND" on a friend duel; None on a rated one.</summary>
            public Option<string> Friend { get; }

            /// <summary>What the duel made of the rating, "+12"; None on a friend duel, which changes none.</summary>
            public Option<string> Change { get; }

            public TryPicture Mine { get; }

            /// <summary>"TO"</summary>
            public string To { get; } = Copy.DuelTo;

            public TryPicture Theirs { get; }

            public OpponentPicture Opponent { get; }
        }

        /// <summary>A duel that ended with no result: the player's half alone, and what happened.</summary>
        public sealed class WithoutResult : DuelRowPicture
        {
            internal WithoutResult(DuelResult result, string word, string sentence)
                : base(result)
            {
                Word = word;
                Sentence = sentence;
            }

            /// <summary>"NO RIVAL", or "CALLED OFF"</summary>
            public string Word { get; }

            /// <summary>"Nobody took it in 7 days."</summary>
            public string Sentence { get; }
        }

        internal static DuelRowPicture Of(DuelResult result, bool hasNewLine) => result switch
        {
            DuelResult.Played played => new Played(played, hasNewLine),
            DuelResult.Voided => new WithoutResult(result, Copy.NoRival, Copy.InOneLine(Copy.NobodyTookItLines)),
            DuelResult.Withdrawn => new WithoutResult(result, Copy.DuelCalledOff, Copy.InOneLine(Copy.YourRivalLeftLines)),
            _ => throw new ArgumentOutOfRangeException(nameof(result), "The list has no row for this kind of result."),
        };
    }

    /// <summary>The opponent beside their try: their name and the sign they stand beside it.</summary>
    public sealed class OpponentPicture
    {
        private OpponentPicture(string first, string second, string whole, Option<Icon> sign)
        {
            First = first;
            Second = second;
            Whole = whole;
            Sign = sign;
        }

        /// <summary>"Copper", or "A removed" for one who has left the game.</summary>
        public string First { get; }

        /// <summary>"Finch", or "player"</summary>
        public string Second { get; }

        /// <summary>None for an opponent who stands no sign beside their name.</summary>
        public Option<Icon> Sign { get; }

        /// <summary>"Copper Finch"</summary>
        internal string Whole { get; }

        internal static OpponentPicture Of(DuelResult.Played result) =>
            result.Opponent.TryGet(out PlayerBadge badge)
                ? new OpponentPicture(
                    Copy.FirstWordOf(badge.Name), Copy.SecondWordOf(badge.Name), Copy.NameOf(badge.Name),
                    badge.Sign.TryGet(out PlayerSign sign) ? Option.Some(Icons.Of(sign)) : Option.None<Icon>())
                : new OpponentPicture(Copy.RemovedPlayerLines[0], Copy.RemovedPlayerLines[1], Copy.InOneLine(Copy.RemovedPlayerLines), Option.None<Icon>());
    }

    /// <summary>
    /// What the duels' page shows (Q168), as the design the user picked draws it (Q199, docs/design-q198/pick/duel.html): the
    /// player's rating with their counts, and over it a try that is not in; the plate that starts a duel, and the three that
    /// lead to a friend's and to the rating board; the results that wait; the duels that are over; and the slip that lies over
    /// the page when no duel came. It holds every string the page shows.
    /// </summary>
    public sealed class DuelsPicture
    {
        private DuelsPicture(DuelsPage page, DuelNotice notice)
        {
            Rating = page.Rating.TryGet(out ShownRating rating) ? Copy.RatingOf(rating) : Copy.NoRatingYet;
            Counts = ReadOnlyArray.Of(
                new DuelCountPicture(page.Counts.Won, Copy.DuelsWon),
                new DuelCountPicture(page.Counts.Drawn, Copy.DuelsDrawn),
                new DuelCountPicture(page.Counts.Lost, Copy.DuelsLost));
            Try = DuelTryStubPicture.Of(page);
            IsSettled = page.Rating.TryGet(out ShownRating shown) && !shown.IsProvisional;
            RatingSettles = IsSettled || Try.HasValue ? Option.None<string>() : Option.Some(Copy.DuelRatingSettles);
            Plate = page.Open.HasValue ? Copy.DailyContinue : Copy.DuelStart;
            IsAsking = notice == DuelNotice.Asking;
            Ways = ReadOnlyArray.Of(
                new DuelWayPicture(DuelWay.PlayAFriend, Icon.Friend, Copy.PlayAFriendLines, isOpen: !page.Open.HasValue),
                new DuelWayPicture(DuelWay.EnterACode, Icon.Key, Copy.EnterACodeLines, isOpen: !page.Open.HasValue),
                new DuelWayPicture(DuelWay.RatingBoard, Icon.Trophy, Copy.RatingBoardLines, isOpen: true));
            WaitingCount = Copy.WaitingOf(page.Waiting.Count);
            Waiting = WaitingPlacePicture.AllOf(page);
            Results = RowsOf(page);
            Slip = SlipPicture.Of(notice, DuelKind.Rated);
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.DuelsHeading;

        /// <summary>"YOUR RATING"</summary>
        public string RatingHeading { get; } = Copy.DuelYourRating;

        /// <summary>"1,586", with a question mark while it has not settled, and the mark alone before the server has given one.</summary>
        public string Rating { get; }

        /// <summary>Whether the rating stands without a question mark.</summary>
        public bool IsSettled { get; }

        /// <summary>What the question mark means; None once the rating has settled, and while a try over it leaves no room for the sentence.</summary>
        public Option<string> RatingSettles { get; }

        /// <summary>The duels won, drawn and lost, among those the page lists.</summary>
        public ReadOnlyArray<DuelCountPicture> Counts { get; }

        /// <summary>The player's try that is not in; None when they have none.</summary>
        public Option<DuelTryStubPicture> Try { get; }

        /// <summary>The page's plate: "START A DUEL", or "CONTINUE" while a try is open.</summary>
        public string Plate { get; }

        /// <summary>Under the plate's word: "Same lot, one try each. Fewest bays wins."</summary>
        public string PlateUnder { get; } = Copy.DuelInShort;

        /// <summary>Whether the server is being asked for a duel: the plate stays down and takes no press until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        public ReadOnlyArray<DuelWayPicture> Ways { get; }

        /// <summary>"WAITING FOR A RIVAL"</summary>
        public string WaitingHeading { get; } = Copy.DuelsWaiting;

        /// <summary>"2 OF 3"</summary>
        public string WaitingCount { get; }

        /// <summary>The three places for results that wait.</summary>
        public ReadOnlyArray<WaitingPlacePicture> Waiting { get; }

        /// <summary>"RESULTS"</summary>
        public string ResultsHeading { get; } = Copy.DuelResults;

        /// <summary>The duels that are over, the newest first.</summary>
        public ReadOnlyArray<DuelRowPicture> Results { get; }

        /// <summary>In place of the list before the first: "No duels yet."</summary>
        public string NoResults { get; } = Copy.NoDuelsYet;

        /// <summary>Between the two halves of the ticket that stands there: "TO".</summary>
        public string To { get; } = Copy.DuelTo;

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        public static DuelsPicture Of(AppScreen.Duels screen) => new(screen.Page, screen.Notice);

        private static ReadOnlyArray<DuelRowPicture> RowsOf(DuelsPage page)
        {
            var rows = new List<DuelRowPicture>(page.Results.Count);
            foreach (DuelResult result in page.Results)
            {
                rows.Add(DuelRowPicture.Of(result, page.HasNewLine(result.Duel)));
            }

            return ReadOnlyArray.CopyOf(rows);
        }
    }
}
