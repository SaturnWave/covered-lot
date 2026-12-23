using System;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>What a press on a slip's plate does. Closed set.</summary>
    public enum SlipAct
    {
        /// <summary>Asks the server once more, for the day's lot, the league's table, a duel, the rating board or a replay.</summary>
        TryAgain,

        /// <summary>Puts the slip away, or leaves the page that has nothing to show without the answer.</summary>
        Back,

        /// <summary>Goes on with the try in play.</summary>
        KeepPlaying,

        /// <summary>Leaves the try in play.</summary>
        Leave,

        /// <summary>Gives the first try up.</summary>
        GiveUp,

        /// <summary>Goes to the page where a friend's code is typed.</summary>
        EnterCode,

        /// <summary>Asks the server that the player is never paired with the opponent again.</summary>
        BlockOpponent,

        /// <summary>Leaves the opponent as they are.</summary>
        KeepOpponent,
    }

    /// <summary>How a slip's plate looks. Closed set.</summary>
    public enum SlipPlateLook
    {
        /// <summary>The red one, which the slip recommends.</summary>
        Main,

        /// <summary>The dark one beside it.</summary>
        Plain,

        /// <summary>A darker one that stands apart, for what cannot be taken back.</summary>
        Quiet,
    }

    /// <summary>A plate of a slip.</summary>
    public sealed class SlipPlate
    {
        internal SlipPlate(SlipAct act, SlipPlateLook look, string text)
            : this(act, look, text, Option.None<Icon>(), Option.None<string>())
        {
        }

        internal SlipPlate(SlipAct act, SlipPlateLook look, string text, Icon icon)
            : this(act, look, text, Option.Some(icon), Option.None<string>())
        {
        }

        internal SlipPlate(SlipAct act, SlipPlateLook look, string text, string under)
            : this(act, look, text, Option.None<Icon>(), Option.Some(under))
        {
        }

        private SlipPlate(SlipAct act, SlipPlateLook look, string text, Option<Icon> icon, Option<string> under)
        {
            Act = act;
            Look = look;
            Text = text;
            Icon = icon;
            Under = under;
        }

        public SlipAct Act { get; }

        public SlipPlateLook Look { get; }

        public string Text { get; }

        /// <summary>The icon before the plate's word; None on a plate that has the word alone.</summary>
        public Option<Icon> Icon { get; }

        /// <summary>What the press comes to, under the plate's word; None on a plate that needs no telling.</summary>
        public Option<string> Under { get; }
    }

    /// <summary>
    /// A slip: a question or a message on a paper ticket of its own over the dimmed screen, with its plates on the ticket's
    /// foot (docs/design-q198/pick/a.css, "The slip").
    /// </summary>
    public sealed class SlipPicture
    {
        private static readonly SlipPlate TryAgain = new(SlipAct.TryAgain, SlipPlateLook.Main, Copy.TryAgain);
        private static readonly SlipPlate Back = new(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back));
        private static readonly SlipPlate EnterCode = new(SlipAct.EnterCode, SlipPlateLook.Main, Copy.EnterACode, Drawing.Icon.Key);

        private SlipPicture(string heading, ReadOnlyArray<string> sentence, ReadOnlyArray<string> lines, ReadOnlyArray<SlipPlate> plates)
        {
            Heading = heading;
            Sentence = sentence;
            Lines = lines;
            Plates = plates;
        }

        /// <summary>The small red line at the top: "NO CONNECTION".</summary>
        public string Heading { get; }

        /// <summary>The large sentence, in parts that each stay on one line: "Today's lot needs" "the internet."</summary>
        public ReadOnlyArray<string> Sentence { get; }

        /// <summary>The smaller sentences under it, each on a line of its own: "Levels play without it."</summary>
        public ReadOnlyArray<string> Lines { get; }

        /// <summary>The plates, the main one first.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; }

        /// <summary>No answer came when the player wanted to play the day's lot.</summary>
        internal static SlipPicture NoConnection { get; } = WithoutTheInternet(Copy.NoConnectionStart);

        /// <summary>No answer came with the league's table.</summary>
        internal static SlipPicture NoTable { get; } = WithoutTheInternet(Copy.LeagueTableNeeds);

        /// <summary>No answer came with the rating board.</summary>
        internal static SlipPicture NoRatingBoard { get; } = WithoutTheInternet(Copy.RatingBoardNeeds);

        /// <summary>No answer came with the try the player wants to watch.</summary>
        internal static SlipPicture NoReplay { get; } = WithoutTheInternet(Copy.ReplayNeeds);

        /// <summary>The try the player wants to watch is kept no more.</summary>
        internal static SlipPicture ReplayGone { get; } = new(
            Copy.ReplayTitle, ReadOnlyArray.Of(Copy.ReplayGoneStart, Copy.ReplayGoneEnd), ReadOnlyArray.Of(Copy.ReplaysStay), ReadOnlyArray.Of(Back));

        /// <summary>There is no lot today.</summary>
        internal static SlipPicture NoLot { get; } = new(
            Copy.DailyTitle,
            ReadOnlyArray.Of(Copy.NoLotTodayStart, Copy.NoLotTodayEnd),
            ReadOnlyArray.Of(Copy.LevelsAreOpen),
            ReadOnlyArray.Of(Back));

        /// <summary>
        /// The player wants to leave the try at the day's lot, the first, which stays open and can be given up, or a practice,
        /// which is lost; or the one try in a duel, which stays open and can be given up too.
        /// </summary>
        public static SlipPicture Of(LeavingTheTry leaving)
        {
            var keep = new SlipPlate(SlipAct.KeepPlaying, SlipPlateLook.Main, Copy.KeepPlaying);
            var leave = new SlipPlate(SlipAct.Leave, SlipPlateLook.Plain, Copy.LeaveTry);
            var giveUp = new SlipPlate(SlipAct.GiveUp, SlipPlateLook.Quiet, Copy.GiveUpTheTry, Copy.GivenUpIsNotSolved);
            return leaving switch
            {
                LeavingTheTry.StaysOpen => Leaving(Copy.DailyTitle, Copy.TryStaysOpen, keep, leave, giveUp),
                LeavingTheTry.IsLost => Leaving(Copy.DailyTitle, Copy.PracticeIsLost, keep, leave),
                LeavingTheTry.DuelStaysOpen => Leaving(Copy.DuelTitle, Copy.TryStaysOpen, keep, leave, giveUp),
                _ => throw new ArgumentOutOfRangeException(nameof(leaving), leaving, "There is no slip for this."),
            };
        }

        /// <summary>What a page of the duels says over itself about the duel the player asked for; None while it says nothing, or that it asks, which its plate tells.</summary>
        /// <param name="notice">What it says.</param>
        /// <param name="kind">The kind of duel the page offers: three results that wait leave no place for a new one with a friend either.</param>
        internal static Option<SlipPicture> Of(DuelNotice notice, DuelKind kind) => notice switch
        {
            DuelNotice.None or DuelNotice.Asking => Option.None<SlipPicture>(),
            DuelNotice.NoConnection => Option.Some(WithoutTheInternet(Copy.DuelNeeds)),
            DuelNotice.Full => Option.Some(kind == DuelKind.Friend
                ? new SlipPicture(
                    Copy.ThreeWait, ReadOnlyArray.Of(Copy.ThreeWaitStart, Copy.ThreeWaitEnd), ReadOnlyArray.Of(Copy.FriendCodeStillWorks, Copy.TryAgainLater), ReadOnlyArray.Of(EnterCode, Back))
                : new SlipPicture(
                    Copy.ThreeWait, ReadOnlyArray.Of(Copy.NoRivalStart, Copy.RightNowEnd), ReadOnlyArray.Of(Copy.ThreeStillWait, Copy.TryAgainLater), ReadOnlyArray.Of(EnterCode, Back))),
            DuelNotice.NoLot => Option.Some(new SlipPicture(
                Copy.DuelTitle, ReadOnlyArray.Of(Copy.NoDuelLotStart, Copy.RightNowEnd), ReadOnlyArray.Of(Copy.TryAgainLater), ReadOnlyArray.Of(Back))),
            DuelNotice.NotCounted => Option.Some(new SlipPicture(
                Copy.DuelTitle, ReadOnlyArray.Of(Copy.DuelNotCountedStart, Copy.DuelNotCountedEnd), ReadOnlyArray.Of(Copy.InOneLine(Copy.RatingStaysLines)), ReadOnlyArray.Of(Back))),
            _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, "There is no slip for this notice."),
        };

        /// <summary>How far the player is with never meeting the opponent again; None while nothing is asked or said over the page.</summary>
        internal static Option<SlipPicture> Of(OpponentBlock block, string opponent) => block switch
        {
            OpponentBlock.None or OpponentBlock.Blocked => Option.None<SlipPicture>(),
            OpponentBlock.Asks or OpponentBlock.Sending => Option.Some(new SlipPicture(
                Copy.BlockWord,
                ReadOnlyArray.Of(opponent + Copy.QuestionMark),
                ReadOnlyArray.Of(Copy.NeverPairedAgain, Copy.TheyAreNotTold),
                ReadOnlyArray.Of(
                    new SlipPlate(SlipAct.BlockOpponent, SlipPlateLook.Main, Copy.BlockWord, Drawing.Icon.Block),
                    new SlipPlate(SlipAct.KeepOpponent, SlipPlateLook.Plain, Copy.KeepWord)))),
            OpponentBlock.NoConnection => Option.Some(new SlipPicture(
                Copy.NoConnection,
                ReadOnlyArray.Of(Copy.BlockingNeeds, Copy.NoConnectionEnd),
                ReadOnlyArray.Empty<string>(),
                ReadOnlyArray.Of(
                    new SlipPlate(SlipAct.BlockOpponent, SlipPlateLook.Main, Copy.TryAgain),
                    new SlipPlate(SlipAct.KeepOpponent, SlipPlateLook.Plain, Copy.Caps(Copy.Back))))),
            _ => throw new ArgumentOutOfRangeException(nameof(block), block, "There is no slip for this step."),
        };

        /// <summary>No answer came to what needs the internet: "Today's lot needs" "the internet."</summary>
        private static SlipPicture WithoutTheInternet(string needs) => new(
            Copy.NoConnection, ReadOnlyArray.Of(needs, Copy.NoConnectionEnd), ReadOnlyArray.Of(Copy.LevelsNeedNoConnection), ReadOnlyArray.Of(TryAgain, Back));

        private static SlipPicture Leaving(string heading, string whatBecomesOfIt, params SlipPlate[] plates) =>
            new(heading, ReadOnlyArray.Of(Copy.LeaveTheTry), ReadOnlyArray.Of(whatBecomesOfIt), ReadOnlyArray.CopyOf(plates));
    }
}
