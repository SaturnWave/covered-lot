using System;
using CoveredLot.Core.Development;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>What a press on a slip's plate does. Closed set.</summary>
    public enum SlipAct
    {
        /// <summary>Asks once more: the server for the day's lot, the league's table, a duel, the rating board or a replay, or the store for the purchases.</summary>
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

        /// <summary>Tells the server once more the line to the opponent that had no answer.</summary>
        SayTheLine,

        /// <summary>Says no line to the opponent.</summary>
        SayNothing,

        /// <summary>Pays a development build's store for what it asks about, which takes no money.</summary>
        Buy,

        /// <summary>Plays the ad that brings a life.</summary>
        WatchForALife,

        /// <summary>Goes to the Daily Lot's page, whose lot needs no life.</summary>
        GoToTheDailyLot,

        /// <summary>Plays the level that waited for a life.</summary>
        PlayTheLevel,

        /// <summary>Starts to pick the cover that Insight lifts.</summary>
        LiftACover,

        /// <summary>Has all that the servers hold of the player deleted, or what a deletion without an answer may have left.</summary>
        DeleteOnlineData,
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

        internal SlipPlate(SlipAct act, SlipPlateLook look, string text, Icon icon, string under)
            : this(act, look, text, Option.Some(icon), Option.Some(under))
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

        /// <summary>The way back where the slip has no other plate: a lone plate is the main one.</summary>
        private static readonly SlipPlate OnlyBack = new(SlipAct.Back, SlipPlateLook.Main, Copy.Caps(Copy.Back));
        private static readonly SlipPlate EnterCode = new(SlipAct.EnterCode, SlipPlateLook.Main, Copy.EnterACode, Drawing.Icon.Key);

        private SlipPicture(
            string heading,
            ReadOnlyArray<string> sentence,
            ReadOnlyArray<string> lines,
            ReadOnlyArray<SlipPlate> plates,
            bool keepsItsLines = false,
            bool linesRunOn = false)
        {
            Heading = heading;
            Sentence = sentence;
            KeepsItsLines = keepsItsLines;
            Lines = lines;
            LinesRunOn = linesRunOn;
            Plates = plates;
            WayBack = WayBackOf(plates);
        }

        /// <summary>The small red line at the top: "NO CONNECTION".</summary>
        public string Heading { get; }

        /// <summary>The large sentence, in the parts that a large window prints as its lines: "No rival is waiting" "right now."</summary>
        public ReadOnlyArray<string> Sentence { get; }

        /// <summary>The same in one piece, for a narrow window, which breaks it as evenly as it has room for.</summary>
        public string WholeSentence => Copy.InOneLine(Sentence);

        /// <summary>
        /// Whether each part is a line in every window, the sentence printed a size smaller for it, so that none of its words
        /// stands alone: "Today's lot needs" "the internet."
        /// </summary>
        public bool KeepsItsLines { get; }

        /// <summary>The smaller sentences under it, each on a line of its own: "Levels play without it."</summary>
        public ReadOnlyArray<string> Lines { get; }

        /// <summary>
        /// Whether those are one thought, which a large window prints as one paragraph and a narrow one without a gap between
        /// its lines: "Your three results still wait for one." "Try again later."
        /// </summary>
        public bool LinesRunOn { get; }

        /// <summary>The smaller sentences in one piece.</summary>
        public string WholeLines => Copy.InOneLine(Lines);

        /// <summary>The plates, the main one first.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; }

        /// <summary>
        /// What Android's Back does on the slip: what its plate that changes nothing does, which goes back, on with the try, or
        /// keeps the opponent.
        /// </summary>
        public SlipAct WayBack { get; }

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
            Copy.ReplayTitle, ReadOnlyArray.Of(Copy.ReplayGoneStart, Copy.ReplayGoneEnd), ReadOnlyArray.Of(Copy.ReplaysStay), ReadOnlyArray.Of(OnlyBack));

        /// <summary>There is no lot today.</summary>
        internal static SlipPicture NoLot { get; } = new(
            Copy.DailyTitle,
            ReadOnlyArray.Of(Copy.NoLotTodayStart, Copy.NoLotTodayEnd),
            ReadOnlyArray.Of(Copy.LevelsAreOpen),
            ReadOnlyArray.Of(OnlyBack));

        /// <summary>
        /// The player wants to leave the try at the day's lot, the first, which stays open and can be given up, or a later one,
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
                LeavingTheTry.IsLost => Leaving(Copy.DailyTitle, Copy.LaterTryIsLost, keep, leave),
                LeavingTheTry.DuelStaysOpen => Leaving(Copy.DuelTitle, Copy.TryStaysOpen, keep, leave, giveUp),
                _ => throw new ArgumentOutOfRangeException(nameof(leaving), leaving, "There is no slip for this."),
            };
        }

        /// <summary>What a development build's store asks in place of a phone's own window: whether the player pays for this.</summary>
        public static SlipPicture OfTheTestStore(StoreProduct product) => new(
            Copy.TestStoreHeading,
            Copy.TestStoreAsks(product, ShopSamples.Prices.Of(product)),
            ReadOnlyArray.Of(Copy.TestStoreTakesNothing),
            ReadOnlyArray.Of(new SlipPlate(SlipAct.Buy, SlipPlateLook.Main, Copy.BuyWord), Back));

        /// <summary>What a development build shows in place of an ad between two levels, until the player closes it.</summary>
        public static SlipPicture OfTheTestAd { get; } = new(
            Copy.TestAdHeading,
            ReadOnlyArray.Of(Copy.TestAdStart, Copy.TestAdEnd),
            ReadOnlyArray.Of(Copy.TestAdWhy),
            ReadOnlyArray.Of(new SlipPlate(SlipAct.Back, SlipPlateLook.Main, Copy.CloseWord)));

        /// <summary>What a page of the duels says over itself about the duel the player asked for; None while it says nothing, or that it asks, which its plate tells.</summary>
        /// <param name="notice">What it says.</param>
        /// <param name="kind">The kind of duel the page offers: three results that wait leave no place for a new one with a friend either.</param>
        internal static Option<SlipPicture> Of(DuelNotice notice, DuelKind kind) => notice switch
        {
            DuelNotice.None or DuelNotice.Asking => Option.None<SlipPicture>(),
            DuelNotice.NoConnection => Option.Some(WithoutTheInternet(Copy.DuelNeeds)),
            DuelNotice.Full => Option.Some(kind == DuelKind.Friend
                ? ThreeWait(ReadOnlyArray.Of(Copy.ThreeWaitStart, Copy.ThreeWaitEnd), Copy.FriendCodeStillWorks)
                : ThreeWait(ReadOnlyArray.Of(Copy.NoRivalStart, Copy.RightNowEnd), Copy.ThreeStillWait)),
            DuelNotice.NoLot => Option.Some(new SlipPicture(
                Copy.DuelTitle, ReadOnlyArray.Of(Copy.NoDuelLotStart, Copy.RightNowEnd), ReadOnlyArray.Of(Copy.TryAgainLater), ReadOnlyArray.Of(OnlyBack))),
            DuelNotice.NotCounted => Option.Some(new SlipPicture(
                Copy.DuelTitle, ReadOnlyArray.Of(Copy.DuelNotCountedStart, Copy.DuelNotCountedEnd), ReadOnlyArray.Of(Copy.InOneLine(Copy.RatingStaysLines)), ReadOnlyArray.Of(OnlyBack))),
            _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, "There is no slip for this notice."),
        };

        /// <summary>How far the player is with never meeting the opponent again; None while nothing is asked or said over the page.</summary>
        internal static Option<SlipPicture> Of(OpponentBlock block, string opponent) => block switch
        {
            OpponentBlock.None => Option.None<SlipPicture>(),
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
                    new SlipPlate(SlipAct.KeepOpponent, SlipPlateLook.Plain, Copy.Caps(Copy.Back))),
                keepsItsLines: true)),
            _ => throw new ArgumentOutOfRangeException(nameof(block), block, "There is no slip for this step."),
        };

        /// <summary>That no answer came to the player's line to the opponent; None at the other steps, of which the lines' own slip shows one (<see cref="LinesSlipPicture"/>).</summary>
        internal static Option<SlipPicture> Of(LineStep step) => step is LineStep.NoConnection
            ? Option.Some(new SlipPicture(
                Copy.NoConnection,
                ReadOnlyArray.Of(Copy.SayingNeeds, Copy.NoConnectionEnd),
                ReadOnlyArray.Empty<string>(),
                ReadOnlyArray.Of(
                    new SlipPlate(SlipAct.SayTheLine, SlipPlateLook.Main, Copy.TryAgain),
                    new SlipPlate(SlipAct.SayNothing, SlipPlateLook.Plain, Copy.Caps(Copy.Back))),
                keepsItsLines: true))
            : Option.None<SlipPicture>();

        /// <summary>What came of the player's purchases; None while the shop's page says nothing over itself.</summary>
        internal static Option<SlipPicture> Of(ShopNotice notice) => notice switch
        {
            ShopNotice.None or ShopNotice.AtTheStore => Option.None<SlipPicture>(),
            ShopNotice.Restored => Option.Some(Restoring(Copy.RestoredTop, Copy.RestoredBottom, OnlyBack)),
            ShopNotice.NothingMissing => Option.Some(Restoring(Copy.NothingMissingTop, Copy.NothingMissingBottom, OnlyBack)),
            ShopNotice.StoreSilent => Option.Some(Restoring(Copy.StoreSilentTop, Copy.StoreSilentBottom, TryAgain, Back)),
            ShopNotice.PaidLater => Option.Some(OfPurchases(Copy.NotPaidYet, Copy.PaidLaterTop, Copy.PaidLaterBottom, OnlyBack)),
            _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, "There is no slip for this notice."),
        };

        /// <summary>The act of the plate that changes nothing, which every slip has one of.</summary>
        private static SlipAct WayBackOf(ReadOnlyArray<SlipPlate> plates)
        {
            foreach (SlipPlate plate in plates)
            {
                if (plate.Act is SlipAct.Back or SlipAct.KeepPlaying or SlipAct.KeepOpponent or SlipAct.SayNothing)
                {
                    return plate.Act;
                }
            }

            throw new ArgumentException("A slip has a plate that changes nothing.", nameof(plates));
        }

        private static SlipPicture Restoring(string start, string end, params SlipPlate[] plates) => OfPurchases(Copy.RestorePurchases, start, end, plates);

        private static SlipPicture OfPurchases(string heading, string start, string end, params SlipPlate[] plates) =>
            new(heading, ReadOnlyArray.Of(start, end), ReadOnlyArray.Empty<string>(), ReadOnlyArray.CopyOf(plates));

        /// <summary>No answer came to what needs the internet: "Today's lot needs" "the internet."</summary>
        private static SlipPicture WithoutTheInternet(string needs) => new(
            Copy.NoConnection,
            ReadOnlyArray.Of(needs, Copy.NoConnectionEnd),
            ReadOnlyArray.Of(Copy.LevelsNeedNoConnection),
            ReadOnlyArray.Of(TryAgain, Back),
            keepsItsLines: true);

        /// <summary>Three results wait, so a new duel has no place, while a friend's can still be taken: "3 OF 3 WAIT".</summary>
        private static SlipPicture ThreeWait(ReadOnlyArray<string> sentence, string why) => new(
            Copy.ThreeWait, sentence, ReadOnlyArray.Of(why, Copy.TryAgainLater), ReadOnlyArray.Of(EnterCode, Back), linesRunOn: true);

        private static SlipPicture Leaving(string heading, string whatBecomesOfIt, params SlipPlate[] plates) =>
            new(heading, ReadOnlyArray.Of(Copy.LeaveTheTry), ReadOnlyArray.Of(whatBecomesOfIt), ReadOnlyArray.CopyOf(plates));
    }
}
