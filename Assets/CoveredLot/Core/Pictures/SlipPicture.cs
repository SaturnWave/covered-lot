using System;
using CoveredLot.Core.Navigation;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>What a press on a slip's plate does. Closed set.</summary>
    public enum SlipAct
    {
        /// <summary>Asks the server once more, for the day's lot or for the league's table.</summary>
        TryAgain,

        /// <summary>Puts the slip away, or leaves the page that has nothing to show without the answer.</summary>
        Back,

        /// <summary>Goes on with the try in play.</summary>
        KeepPlaying,

        /// <summary>Leaves the try in play.</summary>
        Leave,

        /// <summary>Gives the first try up.</summary>
        GiveUp,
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
            : this(act, look, text, Option.None<string>())
        {
        }

        internal SlipPlate(SlipAct act, SlipPlateLook look, string text, Option<string> under)
        {
            Act = act;
            Look = look;
            Text = text;
            Under = under;
        }

        public SlipAct Act { get; }

        public SlipPlateLook Look { get; }

        public string Text { get; }

        /// <summary>What the press comes to, under the plate's word; None on a plate that needs no telling.</summary>
        public Option<string> Under { get; }
    }

    /// <summary>
    /// A slip: a question or a message on a paper ticket of its own over the dimmed screen, with its plates on the ticket's
    /// foot (docs/design-q198/pick/a.css, "The slip").
    /// </summary>
    public sealed class SlipPicture
    {
        private SlipPicture(string heading, ReadOnlyArray<string> sentence, string line, ReadOnlyArray<SlipPlate> plates)
        {
            Heading = heading;
            Sentence = sentence;
            Line = line;
            Plates = plates;
        }

        /// <summary>The small red line at the top: "NO CONNECTION".</summary>
        public string Heading { get; }

        /// <summary>The large sentence, in parts that each stay on one line: "Today's lot needs" "the internet."</summary>
        public ReadOnlyArray<string> Sentence { get; }

        /// <summary>The line under it: "Levels play without it."</summary>
        public string Line { get; }

        /// <summary>The plates, the main one first.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; }

        /// <summary>No answer came when the player wanted to play the day's lot.</summary>
        internal static SlipPicture NoConnection { get; } = new(
            Copy.NoConnection,
            ReadOnlyArray.Of(Copy.NoConnectionStart, Copy.NoConnectionEnd),
            Copy.LevelsNeedNoConnection,
            ReadOnlyArray.Of(
                new SlipPlate(SlipAct.TryAgain, SlipPlateLook.Main, Copy.TryAgain),
                new SlipPlate(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back))));

        /// <summary>No answer came with the league's table.</summary>
        internal static SlipPicture NoTable { get; } = new(
            Copy.NoConnection,
            ReadOnlyArray.Of(Copy.LeagueTableNeeds, Copy.NoConnectionEnd),
            Copy.LevelsNeedNoConnection,
            ReadOnlyArray.Of(
                new SlipPlate(SlipAct.TryAgain, SlipPlateLook.Main, Copy.TryAgain),
                new SlipPlate(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back))));

        /// <summary>There is no lot today.</summary>
        internal static SlipPicture NoLot { get; } = new(
            Copy.DailyTitle,
            ReadOnlyArray.Of(Copy.NoLotTodayStart, Copy.NoLotTodayEnd),
            Copy.LevelsAreOpen,
            ReadOnlyArray.Of(new SlipPlate(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back))));

        /// <summary>The player wants to leave the try at the day's lot: the first, which stays open and can be given up, or a practice, which is lost.</summary>
        public static SlipPicture Of(LeavingTheTry leaving)
        {
            var keep = new SlipPlate(SlipAct.KeepPlaying, SlipPlateLook.Main, Copy.KeepPlaying);
            var leave = new SlipPlate(SlipAct.Leave, SlipPlateLook.Plain, Copy.LeaveTry);
            return leaving switch
            {
                LeavingTheTry.StaysOpen => new SlipPicture(
                    Copy.DailyTitle,
                    ReadOnlyArray.Of(Copy.LeaveTheTry),
                    Copy.TryStaysOpen,
                    ReadOnlyArray.Of(keep, leave, new SlipPlate(SlipAct.GiveUp, SlipPlateLook.Quiet, Copy.GiveUpTheTry, Option.Some(Copy.GivenUpIsNotSolved)))),
                LeavingTheTry.IsLost => new SlipPicture(
                    Copy.DailyTitle,
                    ReadOnlyArray.Of(Copy.LeaveTheTry),
                    Copy.PracticeIsLost,
                    ReadOnlyArray.Of(keep, leave)),
                _ => throw new ArgumentOutOfRangeException(nameof(leaving), leaving, "There is no slip for this."),
            };
        }
    }
}
