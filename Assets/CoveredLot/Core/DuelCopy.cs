using System;
using System.Globalization;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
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
        public const string DuelTitle = "DUEL";

        /// <summary>Beside it on the play screen's plate.</summary>
        public const string DuelOneTry = "ONE TRY";

        /// <summary>The pages' titles, beside their way back; the page where a code is typed has <see cref="EnterACode"/>.</summary>
        public const string DuelsHeading = "DUELS";

        public const string FriendDuelHeading = "FRIEND DUEL";

        public const string RatingBoardHeading = "RATING BOARD";

        /// <summary>Over the player's rating, and under it while it carries a question mark.</summary>
        public const string DuelYourRating = "YOUR RATING";

        public const string DuelRatingSettles = "The ? goes when your rating settles.";

        /// <summary>The words after the counts of the player's duels.</summary>
        public const string DuelsWon = "WON";

        public const string DuelsDrawn = "DRAWN";

        public const string DuelsLost = "LOST";

        /// <summary>The duels' page's plate, and what a duel is, under it.</summary>
        public const string DuelStart = "START A DUEL";

        public const string DuelInShort = "Same lot, one try each. Fewest bays wins.";

        /// <summary>Over the rating while a try is open: the two parts of one line, each kept whole.</summary>
        public const string DuelTryOpenStart = "YOUR TRY";

        public const string DuelTryOpenEnd = "IS OPEN";

        /// <summary>Over the rating while the record of a try waits for a connection, after the first of the two parts above; and once its day is over.</summary>
        public const string DuelTryUnsentEnd = "IS NOT SENT";

        public const string DuelTryDayOver = "Its day is over.";

        /// <summary>The page's three other plates, each on two lines.</summary>
        public const string PlayAFriendTop = "PLAY A";

        public const string PlayAFriendBottom = "FRIEND";

        public const string EnterACodeTop = "ENTER";

        public const string EnterACodeBottom = "A CODE";

        public const string RatingBoardTop = "RATING";

        public const string RatingBoardBottom = "BOARD";

        /// <summary>Over the three places for results that wait.</summary>
        public const string DuelsWaiting = "WAITING FOR A RIVAL";

        /// <summary>In place of the day on a friend duel that waits, and of the rating's change on one that is over.</summary>
        public const string DuelFriend = "FRIEND";

        /// <summary>Over the duels that are over, and in their place before the first.</summary>
        public const string DuelResults = "RESULTS";

        public const string NoDuelsYet = "No duels yet.";

        /// <summary>How a duel in the list ended for the player, and the word between its two halves.</summary>
        public const string DuelWon = "WON";

        public const string DuelDrew = "DREW";

        public const string DuelLost = "LOST";

        public const string DuelTo = "TO";

        /// <summary>In place of the bays of a try that did not solve the lot, or was never sent, on two lines.</summary>
        public const string TryNot = "NOT";

        public const string TryNotSolved = "SOLVED";

        public const string TryNotSent = "SENT";

        /// <summary>In place of the name of an opponent who has left the game, or whom the server took out of the results.</summary>
        public const string RemovedTop = "A removed";

        public const string RemovedBottom = "player";

        /// <summary>A duel that ended without a result: nobody took the player's, or the opponent left the game.</summary>
        public const string NoRival = "NO RIVAL";

        public const string DuelCalledOff = "CALLED OFF";

        /// <summary>The slip when three results wait and no rival's does: its heading, its two parts of one sentence and its lines.</summary>
        public const string ThreeWait = "3 OF 3 WAIT";

        public const string NoRivalStart = "No rival is waiting";

        public const string RightNowEnd = "right now.";

        public const string ThreeStillWait = "Your three results still wait for one.";

        public const string TryAgainLater = "Try again later.";

        /// <summary>The way to type a friend's code, and the title of the page where it is typed.</summary>
        public const string EnterACode = "ENTER A CODE";

        /// <summary>The same slip for a new duel with a friend.</summary>
        public const string ThreeWaitStart = "Three results";

        public const string ThreeWaitEnd = "wait already.";

        public const string FriendCodeStillWorks = "A friend's code still works.";

        /// <summary>The slip when the game has no lot for a new duel.</summary>
        public const string NoDuelLotStart = "No lot is ready";

        /// <summary>The slip when no answer came to the player who wants to duel, and when none came with the rating board.</summary>
        public const string DuelNeeds = "A duel needs";

        public const string RatingBoardNeeds = "The board needs";

        /// <summary>The slip over a try the server did not take, and has no such duel of.</summary>
        public const string DuelNotCountedStart = "This duel could";

        public const string DuelNotCountedEnd = "not be counted.";

        /// <summary>Before the player's own try in a friend duel: the tarp's words over the code's wells, a line each, and what comes.</summary>
        public const string YouPlayFirstTop = "YOU";

        public const string YouPlayFirstMiddle = "PLAY";

        public const string YouPlayFirstBottom = "FIRST";

        public const string ThenACode = "Then you get a code for one friend.";

        public const string TheyPlayTheSame = "They play the same lot.";

        public const string OneTryEach = "One try each.";

        public const string FewestBaysWins = "Fewest bays wins.";

        public const string FriendDuelsKeepRating = "Friend duels do not change your rating.";

        /// <summary>The code to send: over it, what it is good for, what the friend does with it, and the plates.</summary>
        public const string SendThisCode = "SEND THEM THIS CODE";

        public const string CodeForOneFriend = "For one friend, for 7 days.";

        public const string TheyTapEnterACode = "They open DUELS and tap ENTER A CODE.";

        public const string FriendSeesItAfter = "Your friend sees it after their own try.";

        public const string ShareCode = "SHARE";

        public const string CopyCode = "COPY";

        public const string CodeCopied = "COPIED";

        /// <summary>Once the player's own try is in: the parts of one line that stay whole.</summary>
        public const string YourTryIsInStart = "YOUR TRY";

        public const string YourTryIsInEnd = "IS IN";

        /// <summary>Where a friend's code is typed.</summary>
        public const string TypeTheCode = "The 8 letters and numbers your friend sent.";

        public const string PasteCode = "PASTE";

        /// <summary>Why a code opens no duel: the stamp over the wells, and the sentence.</summary>
        public const string CodeUsed = "ALREADY USED";

        public const string CodeUsedWhy = "This code is already used. Ask for a new one.";

        public const string CodeUnknown = "NO SUCH CODE";

        public const string CodeUnknownWhy = "No duel has this code. Check it with your friend.";

        public const string CodeYourOwn = "YOUR OWN";

        public const string CodeYourOwnWhy = "This is your own code. Send it to a friend.";

        public const string CodeEnded = "ENDED";

        public const string CodeEndedWhy = "This code has ended. Ask for a new one.";

        /// <summary>A duel's own page: over the rating's change, the stamps, and the plates.</summary>
        public const string DuelRating = "RATING";

        public const string YouWon = "YOU WON";

        public const string YouLost = "YOU LOST";

        public const string ADraw = "A DRAW";

        public const string WatchYours = "WATCH YOURS";

        public const string WatchTheirs = "WATCH THEIRS";

        public const string ReplaysStay = "Replays stay 30 days.";

        /// <summary>The page of a replay: the plate that plays it twice as fast, and its sheet of moves after a try given up before the first.</summary>
        public const string TwiceAsFast = "2X";

        public const string NoPieceLeft = "No piece left the lot.";

        /// <summary>The slips over it: no answer came with the try, or it is kept no more, under the slip's own heading.</summary>
        public const string ReplayNeeds = "A replay needs";

        public const string ReplayTitle = "REPLAY";

        public const string ReplayGoneStart = "This replay";

        public const string ReplayGoneEnd = "is gone.";

        public const string NextDuel = "NEXT DUEL";

        public const string StartAnother = "START ANOTHER";

        public const string DuelsPlate = "DUELS";

        /// <summary>In the free half beside the player's own while a rival is to come, or a friend is playing, and what happens then.</summary>
        public const string ARival = "A RIVAL";

        public const string YourFriend = "YOUR FRIEND";

        /// <summary>The player's own try while its record has had no answer: the two parts of one line.</summary>
        public const string NotSentStart = "NOT SENT";

        public const string NotSentEnd = "YET";

        /// <summary>Never meeting an opponent again: the word, the slip's lines, its other answer, and the word once it is kept.</summary>
        public const string BlockWord = "BLOCK";

        public const string NeverPairedAgain = "You will never be paired again.";

        public const string TheyAreNotTold = "They are not told.";

        public const string KeepWord = "KEEP";

        public const string BlockedWord = "BLOCKED";

        public const string BlockingNeeds = "Blocking needs";

        /// <summary>The ready-made lines (Q232): what stands in the free place for the player's, over the lines, and what one needs that had no answer.</summary>
        internal const string SayIt = "SAY IT";

        internal const string OneLine = "One line.";

        internal const string SayingNeeds = "Saying it needs";

        /// <summary>The rating board: over its list, over the player's part of it, and what a place needs.</summary>
        public const string TopHundred = "TOP 100";

        public const string AroundYou = "AROUND YOU";

        public const string OnlyTheTopHaveAPlace = "Only the top 100 have a place.";

        /// <summary>A board without a player on it: one sentence in the parts its lines are made of.</summary>
        public const string NoOne = "No one";

        public const string IsOn = "is on";

        public const string The = "the";

        public const string BoardYet = "board yet.";

        /// <summary>In place of the player's part: a rating that has not settled, and a player who has not duelled for a week.</summary>
        public const string StillSettling = "Your rating is still settling.";

        public const string PlayMoreRated = "Play more rated duels.";

        public const string BoardShowsTheLastWeek = "The board shows players who duelled in the last 7 days.";

        /// <summary>Home's ticket for a player who has not been on the duels' page, in place of the rating, on two lines.</summary>
        public const string SameLotTop = "SAME LOT,";

        public const string SameLotBottom = "ONE TRY EACH";

        /// <summary>
        /// The sentences beside the player's half of a duel's ticket, where the design breaks each into its lines by hand: why a
        /// duel ended without a result, what is to come, and what a record that had no answer needs.
        /// </summary>
        public static ReadOnlyArray<string> NobodyTookItLines { get; } = ReadOnlyArray.Of("Nobody took it", "in 7 days.");

        public static ReadOnlyArray<string> YourRivalLeftLines { get; } = ReadOnlyArray.Of("Your rival left", "the game.");

        public static ReadOnlyArray<string> RatingStaysLines { get; } = ReadOnlyArray.Of("Your rating", "does not change.");

        public static ReadOnlyArray<string> WaitsForARivalLines { get; } = ReadOnlyArray.Of("It waits for", "a rival,", "for 7 days.");

        public static ReadOnlyArray<string> FriendHasTheCodeLines { get; } = ReadOnlyArray.Of("Your friend has", "the code and", "one day to play.");

        public static ReadOnlyArray<string> ResultInDuelsLines { get; } = ReadOnlyArray.Of("You see the result", "in DUELS.");

        public static ReadOnlyArray<string> SendingNeedsLines { get; } = ReadOnlyArray.Of("It needs", "the internet.");

        /// <summary>The words of a rubber stamp once the server's answer takes a while, one under the other as a line's are: "ONE" "MOMENT".</summary>
        internal static ReadOnlyArray<string> OneMomentLines { get; } = ReadOnlyArray.Of("ONE", "MOMENT");

        /// <summary>A rating before the server has given one.</summary>
        internal const string NoRatingYet = RatingUnsettledMark;

        private const string RatingUnsettledMark = "?";

        /// <summary>After an opponent's name, when the player is asked whether to block them: "Copper Finch?"</summary>
        internal const string QuestionMark = "?";

        /// <summary>Whom the player's line is for, over the lines: "FOR COPPER FINCH".</summary>
        internal static string LineFor(string opponent) => "FOR " + Caps(opponent);

        /// <summary>The words of a ready-made line, one under the other as a stamp prints them: "THAT WAS" "TIGHT".</summary>
        internal static ReadOnlyArray<string> WordsOf(DuelLine line) => line switch
        {
            DuelLine.WellPlayed => ReadOnlyArray.Of("WELL", "PLAYED"),
            DuelLine.GoodDuel => ReadOnlyArray.Of("GOOD", "DUEL"),
            DuelLine.ToughLot => ReadOnlyArray.Of("TOUGH", "LOT"),
            DuelLine.ThatWasTight => ReadOnlyArray.Of("THAT WAS", "TIGHT"),
            DuelLine.Thanks => ReadOnlyArray.Of("THANKS"),
            DuelLine.AgainSoon => ReadOnlyArray.Of("AGAIN", "SOON"),
            _ => throw new ArgumentOutOfRangeException(nameof(line), line, "There are no words for this line."),
        };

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
        internal static string BaysWord(int bays) => bays == 1 ? DailyBay : DailyBays;

        /// <summary>How many of the places for waiting results are taken: "2 OF 3".</summary>
        internal static string WaitingOf(int waiting) => Number(waiting) + " OF " + Number(DuelRules.MostWaiting);

        /// <summary>On home's ticket: "2 WAITING".</summary>
        internal static string WaitingInShort(int waiting) => Number(waiting) + " WAITING";

        /// <summary>On home's ticket: "1 NEW RESULT", "2 NEW RESULTS".</summary>
        internal static string NewResults(int results) => Number(results) + (results == 1 ? " NEW RESULT" : " NEW RESULTS");

        /// <summary>When an open try must be sent by, on the player's own clock: "Send it by" "tomorrow, 14:20."</summary>
        internal static ReadOnlyArray<string> SendByLines(NearMoment due) =>
            ReadOnlyArray.Of("Send it by", DayInASentence(due) + ", " + TimeOf(due.Moment) + ".");

        /// <summary>A sentence of several lines where it stands on one.</summary>
        internal static string InOneLine(ReadOnlyArray<string> lines) => string.Join(" ", lines);

        /// <summary>Since when a result waits: "TODAY", "YESTERDAY", then the weekday, "TUE".</summary>
        internal static string DayOf(NearMoment moment) => moment.DaysFromToday switch
        {
            0 => "TODAY",
            -1 => "YESTERDAY",
            _ => ShortNameOf(moment.Moment.Date.Weekday),
        };

        private static string DayInASentence(NearMoment moment) => moment.DaysFromToday switch
        {
            0 => "today",
            1 => "tomorrow",
            _ => InASentence(moment.Moment.Date.Weekday),
        };

        /// <summary>A weekday as a sentence has it: "Thursday".</summary>
        private static string InASentence(Weekday weekday)
        {
            string name = NameOf(weekday);
            return name.Substring(0, 1) + name.Substring(1).ToLowerInvariant();
        }

        /// <summary>A code as its two groups are read out: "7KQ4 MXT9".</summary>
        internal static string CodeInGroups(FriendCode code) =>
            code.Text.Substring(0, CodeSoFar.GroupLength) + " " + code.Text.Substring(CodeSoFar.GroupLength);

        /// <summary>What a player sends a friend with a code; the page where codes are typed finds the code in it.</summary>
        internal static string Invitation(FriendCode code) =>
            "Duel me in Covered Lot! Open DUELS, tap ENTER A CODE and paste this: " + CodeInGroups(code);

        /// <summary>The time of day on a 24-hour clock: "14:20", "09:05".</summary>
        private static string TimeOf(LocalMoment moment) => TwoDigits(moment.Hour) + ":" + TwoDigits(moment.Minute);

        private static string TwoDigits(int value) => value.ToString("D2", CultureInfo.InvariantCulture);
    }
}
