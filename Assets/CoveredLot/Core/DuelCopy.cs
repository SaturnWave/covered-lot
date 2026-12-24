using System;
using System.Globalization;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>
    /// The duels' words (Q168, Q191 to Q197), as the design the user picked has them (Q199, docs/design-q198/STATES.md). Where
    /// the design has no words, for a try without a connection or a friend who is playing, they are in its manner. The slip
    /// that asks for Google Play Games waits for that sign-in.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>A duel's name: home's ticket, the play screen's kicker and the heading of its slips, in capitals.</summary>
        public static string DuelTitle => Say("DUEL");

        /// <summary>Beside it on the play screen's plate.</summary>
        public static string DuelOneTry => Say("ONE TRY");

        /// <summary>The pages' titles, beside their way back; the page where a code is typed has <see cref="EnterACode"/>.</summary>
        public static string DuelsHeading => Say("DUELS");

        public static string FriendDuelHeading => Say("FRIEND DUEL");

        public static string RatingBoardHeading => Say("RATING BOARD");

        /// <summary>Over the player's rating, and under it while it carries a question mark.</summary>
        public static string DuelYourRating => Say("YOUR RATING");

        public static string DuelRatingSettles => Say("The ? goes when your rating settles.");

        /// <summary>The words after the counts of the player's duels.</summary>
        public static string DuelsWon => Say("WON");

        public static string DuelsDrawn => Say("DRAWN");

        public static string DuelsLost => Say("LOST");

        /// <summary>The duels' page's plate, and what a duel is, under it.</summary>
        public static string DuelStart => Say("START A DUEL");

        public static string DuelInShort => Say("Same lot, one try each. Fewest bays wins.");

        /// <summary>Over the rating while a try is open: the two parts of one line, each kept whole.</summary>
        internal static ReadOnlyArray<string> DuelTryOpenLines => SayLines("YOUR TRY\nIS OPEN");

        /// <summary>Over the rating while the record of a try waits for a connection, in two parts too; and once its day is over.</summary>
        internal static ReadOnlyArray<string> DuelTryNotSentLines => SayLines("YOUR TRY\nIS NOT SENT");

        public static string DuelTryDayOver => Say("Its day is over.");

        /// <summary>The page's three other plates, each on two lines.</summary>
        internal static ReadOnlyArray<string> PlayAFriendLines => SayLines("PLAY A\nFRIEND");

        internal static ReadOnlyArray<string> EnterACodeLines => SayLines("ENTER\nA CODE");

        internal static ReadOnlyArray<string> RatingBoardLines => SayLines("RATING\nBOARD");

        /// <summary>Over the three places for results that wait.</summary>
        public static string DuelsWaiting => Say("WAITING FOR A RIVAL");

        /// <summary>In place of the day on a friend duel that waits, and of the rating's change on one that is over.</summary>
        public static string DuelFriend => Say("FRIEND");

        /// <summary>Over the duels that are over, and in their place before the first.</summary>
        public static string DuelResults => Say("RESULTS");

        public static string NoDuelsYet => Say("No duels yet.");

        /// <summary>How a duel in the list ended for the player, and the word between its two halves.</summary>
        public static string DuelWon => Say("WON");

        public static string DuelDrew => Say("DREW");

        public static string DuelLost => Say("LOST");

        public static string DuelTo => Say("TO");

        /// <summary>In place of the bays of a try that did not solve the lot, or was never sent, on two lines.</summary>
        internal static ReadOnlyArray<string> TryNotSolvedLines => SayLines("NOT\nSOLVED");

        internal static ReadOnlyArray<string> TryNotSentLines => SayLines("NOT\nSENT");

        /// <summary>In place of the name of an opponent who has left the game, or whom the server took out of the results.</summary>
        internal static ReadOnlyArray<string> RemovedPlayerLines => SayLines("A removed\nplayer");

        /// <summary>A duel that ended without a result: nobody took the player's, or the opponent left the game.</summary>
        public static string NoRival => Say("NO RIVAL");

        public static string DuelCalledOff => Say("CALLED OFF");

        /// <summary>The slip when three results wait and no rival's does: its heading, its two parts of one sentence and its lines.</summary>
        public static string ThreeWait => Say("3 OF 3 WAIT");

        internal static ReadOnlyArray<string> NoRivalLines => SayLines("No rival is waiting\nright now.");

        public static string ThreeStillWait => Say("Your three results still wait for one.");

        public static string TryAgainLater => Say("Try again later.");

        /// <summary>The way to type a friend's code, and the title of the page where it is typed.</summary>
        public static string EnterACode => Say("ENTER A CODE");

        /// <summary>The same slip for a new duel with a friend.</summary>
        internal static ReadOnlyArray<string> ThreeWaitLines => SayLines("Three results\nwait already.");

        public static string FriendCodeStillWorks => Say("A friend's code still works.");

        /// <summary>The slip when the game has no lot for a new duel.</summary>
        internal static ReadOnlyArray<string> NoDuelLotLines => SayLines("No lot is ready\nright now.");

        /// <summary>The slip when no answer came to the player who wants to duel, and when none came with the rating board.</summary>
        internal static ReadOnlyArray<string> DuelNeedsTheInternet => SayLines("A duel needs\nthe internet.");

        internal static ReadOnlyArray<string> RatingBoardNeedsTheInternet => SayLines("The board needs\nthe internet.");

        /// <summary>The slip over a try the server did not take, and has no such duel of.</summary>
        internal static ReadOnlyArray<string> DuelNotCountedLines => SayLines("This duel could\nnot be counted.");

        /// <summary>Before the player's own try in a friend duel: the tarp's words over the code's wells, a line each, and what comes.</summary>
        internal static ReadOnlyArray<string> YouPlayFirstLines => SayLines("YOU\nPLAY\nFIRST");

        public static string ThenACode => Say("Then you get a code for one friend.");

        public static string TheyPlayTheSame => Say("They play the same lot.");

        public static string OneTryEach => Say("One try each.");

        public static string FewestBaysWins => Say("Fewest bays wins.");

        public static string FriendDuelsKeepRating => Say("Friend duels do not change your rating.");

        /// <summary>The code to send: over it, what it is good for, what the friend does with it, and the plates.</summary>
        public static string SendThisCode => Say("SEND THEM THIS CODE");

        public static string CodeForOneFriend => Say("For one friend, for 7 days.");

        public static string TheyTapEnterACode => Say("They open DUELS and tap ENTER A CODE.");

        public static string FriendSeesItAfter => Say("Your friend sees it after their own try.");

        public static string ShareCode => Say("SHARE");

        public static string CopyCode => Say("COPY");

        public static string CodeCopied => Say("COPIED");

        /// <summary>Once the player's own try is in: the parts of one line that stay whole.</summary>
        internal static ReadOnlyArray<string> YourTryIsInLines => SayLines("YOUR TRY\nIS IN");

        /// <summary>Where a friend's code is typed.</summary>
        public static string TypeTheCode => Say("The 8 letters and numbers your friend sent.");

        public static string PasteCode => Say("PASTE");

        /// <summary>Why a code opens no duel: the stamp over the wells, and the sentence.</summary>
        public static string CodeUsed => Say("ALREADY USED");

        public static string CodeUsedWhy => Say("This code is already used. Ask for a new one.");

        public static string CodeUnknown => Say("NO SUCH CODE");

        public static string CodeUnknownWhy => Say("No duel has this code. Check it with your friend.");

        public static string CodeYourOwn => Say("YOUR OWN");

        public static string CodeYourOwnWhy => Say("This is your own code. Send it to a friend.");

        public static string CodeEnded => Say("ENDED");

        public static string CodeEndedWhy => Say("This code has ended. Ask for a new one.");

        /// <summary>A duel's own page: over the rating's change, the stamps, and the plates.</summary>
        public static string DuelRating => Say("RATING");

        public static string YouWon => Say("YOU WON");

        public static string YouLost => Say("YOU LOST");

        public static string ADraw => Say("A DRAW");

        public static string WatchYours => Say("WATCH YOURS");

        public static string WatchTheirs => Say("WATCH THEIRS");

        public static string ReplaysStay => Say("Replays stay 30 days.");

        /// <summary>The page of a replay: the plate that plays it twice as fast, and its sheet of moves after a try given up before the first.</summary>
        public static string TwiceAsFast => Say("2X");

        public static string NoPieceLeft => Say("No piece left the lot.");

        /// <summary>The slips over it: no answer came with the try, or it is kept no more, under the slip's own heading.</summary>
        internal static ReadOnlyArray<string> ReplayNeedsTheInternet => SayLines("A replay needs\nthe internet.");

        public static string ReplayTitle => Say("REPLAY");

        internal static ReadOnlyArray<string> ReplayGoneLines => SayLines("This replay\nis gone.");

        public static string NextDuel => Say("NEXT DUEL");

        public static string StartAnother => Say("START ANOTHER");

        public static string DuelsPlate => Say("DUELS");

        /// <summary>In the free half beside the player's own while a rival is to come, or a friend is playing, and what happens then.</summary>
        public static string ARival => Say("A RIVAL");

        public static string YourFriend => Say("YOUR FRIEND");

        /// <summary>The player's own try while its record has had no answer: the two parts of one line.</summary>
        internal static ReadOnlyArray<string> NotSentYetLines => SayLines("NOT SENT\nYET");

        /// <summary>Never meeting an opponent again: the word, the slip's lines, its other answer, and the word once it is kept.</summary>
        public static string BlockWord => Say("BLOCK");

        public static string NeverPairedAgain => Say("You will never be paired again.");

        public static string TheyAreNotTold => Say("They are not told.");

        public static string KeepWord => Say("KEEP");

        public static string BlockedWord => Say("BLOCKED");

        internal static ReadOnlyArray<string> BlockingNeedsTheInternet => SayLines("Blocking needs\nthe internet.");

        /// <summary>The ready-made lines (Q232): what stands in the free place for the player's, over the lines, and what one needs that had no answer.</summary>
        internal static string SayIt => Say("SAY IT");

        internal static string OneLine => Say("One line.");

        internal static ReadOnlyArray<string> SayingNeedsTheInternet => SayLines("Saying it needs\nthe internet.");

        /// <summary>The rating board: over its list, over the player's part of it, and what a place needs.</summary>
        public static string TopHundred => Say("TOP 100");

        public static string AroundYou => Say("AROUND YOU");

        public static string OnlyTheTopHaveAPlace => Say("Only the top 100 have a place.");

        /// <summary>A board without a player on it: one sentence, in the lines of a large window's paper and in those of a phone's.</summary>
        internal static ReadOnlyArray<string> NoOneOnTheBoardInThree => SayLines("No one\nis on the\nboard yet.");

        internal static ReadOnlyArray<string> NoOneOnTheBoardInTwo => SayLines("No one is on\nthe board yet.");

        /// <summary>In place of the player's part: a rating that has not settled, and a player who has not duelled for a week.</summary>
        public static string StillSettling => Say("Your rating is still settling.");

        public static string PlayMoreRated => Say("Play more rated duels.");

        public static string BoardShowsTheLastWeek => Say("The board shows players who duelled in the last 7 days.");

        /// <summary>Home's ticket for a player who has not been on the duels' page, in place of the rating, on two lines.</summary>
        internal static ReadOnlyArray<string> SameLotLines => SayLines("SAME LOT,\nONE TRY EACH");

        /// <summary>
        /// The sentences beside the player's half of a duel's ticket, where the design breaks each into its lines by hand: why a
        /// duel ended without a result, what is to come, and what a record that had no answer needs.
        /// </summary>
        public static ReadOnlyArray<string> NobodyTookItLines => SayLines("Nobody took it\nin 7 days.");

        public static ReadOnlyArray<string> YourRivalLeftLines => SayLines("Your rival left\nthe game.");

        public static ReadOnlyArray<string> RatingStaysLines => SayLines("Your rating\ndoes not change.");

        public static ReadOnlyArray<string> WaitsForARivalLines => SayLines("It waits for\na rival,\nfor 7 days.");

        public static ReadOnlyArray<string> FriendHasTheCodeLines => SayLines("Your friend has\nthe code and\none day to play.");

        public static ReadOnlyArray<string> ResultInDuelsLines => SayLines("You see the result\nin DUELS.");

        public static ReadOnlyArray<string> SendingNeedsLines => SayLines("It needs\nthe internet.");

        /// <summary>The words of a rubber stamp once the server's answer takes a while, one under the other as a line's are: "ONE" "MOMENT".</summary>
        internal static ReadOnlyArray<string> OneMomentLines => SayLines("ONE\nMOMENT");

        /// <summary>A rating before the server has given one.</summary>
        internal const string NoRatingYet = RatingUnsettledMark;

        private const string RatingUnsettledMark = "?";

        /// <summary>What the player is asked before they block an opponent: "Copper Finch?"</summary>
        internal static string BlockAsked(string opponent) => Filled(BlockThem, opponent);

        /// <summary>A question that is the opponent's name alone, under the heading <see cref="BlockWord"/>.</summary>
        private static string BlockThem => Say("{0}?");

        /// <summary>Whom the player's line is for, over the lines: "FOR COPPER FINCH".</summary>
        internal static string LineFor(string opponent) => Filled(ForThem, Caps(opponent));

        /// <summary>{0} is the opponent's name in capitals.</summary>
        private static string ForThem => Say("FOR {0}");

        /// <summary>The words of a ready-made line, one under the other as a stamp prints them: "THAT WAS" "TIGHT".</summary>
        internal static ReadOnlyArray<string> WordsOf(DuelLine line) => line switch
        {
            DuelLine.WellPlayed => LineWellPlayed,
            DuelLine.GoodDuel => LineGoodDuel,
            DuelLine.ToughLot => LineToughLot,
            DuelLine.ThatWasTight => LineThatWasTight,
            DuelLine.Thanks => LineThanks,
            DuelLine.AgainSoon => LineAgainSoon,
            _ => throw new ArgumentOutOfRangeException(nameof(line), line, "There are no words for this line."),
        };

        /// <summary>The ready-made lines a player can say to the other after a duel, each a rubber stamp on the duel's ticket.</summary>
        private static ReadOnlyArray<string> LineWellPlayed => SayLines("WELL\nPLAYED");

        private static ReadOnlyArray<string> LineGoodDuel => SayLines("GOOD\nDUEL");

        private static ReadOnlyArray<string> LineToughLot => SayLines("TOUGH\nLOT");

        private static ReadOnlyArray<string> LineThatWasTight => SayLines("THAT WAS\nTIGHT");

        private static ReadOnlyArray<string> LineThanks => SayLines("THANKS");

        private static ReadOnlyArray<string> LineAgainSoon => SayLines("AGAIN\nSOON");

        /// <summary>A rating as the game prints it, its thousands apart, with the mark of one that has not settled: "1,586", "1,662?".</summary>
        internal static string RatingOf(ShownRating rating) => RatingNumber(rating.Points) + (rating.IsProvisional ? RatingUnsettledMark : string.Empty);

        /// <summary>A rating in digits, its thousands apart: "1,586".</summary>
        internal static string RatingNumber(int points) => InThousands(points);

        /// <summary>What a duel made of the rating: "+12", "-9", "0".</summary>
        internal static string RatingChange(DuelRatingChange change) =>
            (change.After > change.Before ? "+" : string.Empty) + Number(change.After - change.Before);

        /// <summary>A number of the duels' pages in digits: a try's bays, a count of duels, a place.</summary>
        internal static string DuelNumber(int value) => Number(value);

        /// <summary>The word beside a try's bays: "BAYS", and "BAY" for one.</summary>
        internal static string BaysWord(int bays) => BaysAfterACount.For(bays);

        /// <summary>The word alone, after a number of bays that stands large before it.</summary>
        private static CountedText BaysAfterACount => SayCounted("BAY", "BAYS");

        /// <summary>How many of the places for waiting results are taken: "2 OF 3".</summary>
        internal static string WaitingOf(int waiting) => Filled(PlacesTaken, Number(waiting), Number(DuelRules.MostWaiting));

        /// <summary>How many of the places for results that wait for a rival are taken, and how many there are.</summary>
        private static string PlacesTaken => Say("{0} OF {1}");

        /// <summary>On home's ticket: "2 WAITING".</summary>
        internal static string WaitingInShort(int waiting) => ResultsWaiting.For(waiting, Number(waiting));

        /// <summary>How many of the player's results wait for a rival.</summary>
        private static CountedText ResultsWaiting => SayCounted("{0} WAITING", "{0} WAITING");

        /// <summary>On home's ticket: "1 NEW RESULT", "2 NEW RESULTS".</summary>
        internal static string NewResults(int results) => ResultsNotSeen.For(results, Number(results));

        /// <summary>How many duels have ended that the player has not looked at.</summary>
        private static CountedText ResultsNotSeen => SayCounted("{0} NEW RESULT", "{0} NEW RESULTS");

        /// <summary>When an open try must be sent by, on the player's own clock: "Send it by" "tomorrow, 14:20."</summary>
        internal static ReadOnlyArray<string> SendByLines(NearMoment due) => LinesOf(Filled(SendBy, DayInASentence(due), TimeOf(due.Moment)));

        /// <summary>{0} is <see cref="TodayInASentence"/>, <see cref="TomorrowInASentence"/> or a weekday, and {1} the time.</summary>
        private static string SendBy => Say("Send it by\n{0}, {1}.");

        /// <summary>A sentence of several lines where it stands on one.</summary>
        internal static string InOneLine(ReadOnlyArray<string> lines) => string.Join(LanguageRules.BetweenWords(Language), lines);

        /// <summary>Since when a result waits: "TODAY", "YESTERDAY", then the weekday, "TUE".</summary>
        internal static string DayOf(NearMoment moment) => moment.DaysFromToday switch
        {
            0 => Today,
            -1 => Yesterday,
            _ => ShortNameOf(moment.Moment.Date.Weekday),
        };

        /// <summary>Since when a result waits, in capitals.</summary>
        private static string Today => Say("TODAY");

        private static string Yesterday => Say("YESTERDAY");

        private static string DayInASentence(NearMoment moment) => moment.DaysFromToday switch
        {
            0 => TodayInASentence,
            1 => TomorrowInASentence,
            _ => WeekdayInASentence(moment.Moment.Date.Weekday),
        };

        /// <summary>The days that <see cref="SendBy"/> says beside the weekdays.</summary>
        private static string TodayInASentence => Say("today");

        private static string TomorrowInASentence => Say("tomorrow");

        /// <summary>A code as its two groups are read out: "7KQ4 MXT9".</summary>
        internal static string CodeInGroups(FriendCode code) =>
            code.Text.Substring(0, CodeSoFar.GroupLength) + " " + code.Text.Substring(CodeSoFar.GroupLength);

        /// <summary>What a player sends a friend with a code; the page where codes are typed finds the code in it.</summary>
        internal static string Invitation(FriendCode code) => Filled(DuelMe, CodeInGroups(code));

        /// <summary>It quotes <see cref="DuelsPlate"/> and <see cref="EnterACode"/>; {0} is the code.</summary>
        private static string DuelMe => Say("Duel me in Covered Lot! Open DUELS, tap ENTER A CODE and paste this: {0}");

        /// <summary>The time of day on a 24-hour clock: "14:20", "09:05".</summary>
        private static string TimeOf(LocalMoment moment) => TwoDigits(moment.Hour) + ":" + TwoDigits(moment.Minute);

        private static string TwoDigits(int value) => value.ToString("D2", CultureInfo.InvariantCulture);
    }
}
