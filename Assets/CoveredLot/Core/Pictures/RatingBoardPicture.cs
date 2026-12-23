using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A player's row on the rating board, any but the player's own.</summary>
    public sealed class RatingRowPicture
    {
        private RatingRowPicture(RatingRow row)
        {
            Place = PlaceOf(row);
            Sign = SignOf(row);
            Name = Copy.NameOf(row.Badge.Name);
            Rating = Copy.RatingNumber(row.Rating);
        }

        /// <summary>"12"; None under the board's top, where nobody is counted.</summary>
        public Option<string> Place { get; }

        /// <summary>The sign beside the name; None when the player stands none there.</summary>
        public Option<Icon> Sign { get; }

        /// <summary>"Copper Finch"</summary>
        public string Name { get; }

        /// <summary>"2,059"</summary>
        public string Rating { get; }

        internal static ReadOnlyArray<RatingRowPicture> AllOf(IEnumerable<RatingRow> rows)
        {
            var pictures = new List<RatingRowPicture>();
            foreach (RatingRow row in rows)
            {
                pictures.Add(new RatingRowPicture(row));
            }

            return ReadOnlyArray.CopyOf(pictures);
        }

        internal static Option<string> PlaceOf(RatingRow row) =>
            row.Place.TryGet(out LeaguePlace place) ? Option.Some(Copy.DuelNumber(place.Value)) : Option.None<string>();

        internal static Option<Icon> SignOf(RatingRow row) =>
            row.Badge.Sign.TryGet(out PlayerSign sign) ? Option.Some(Icons.Of(sign)) : Option.None<Icon>();
    }

    /// <summary>The player's own row, on the red plate that lies across the list.</summary>
    public sealed class RatingYouPicture
    {
        internal RatingYouPicture(RatingRow row)
        {
            Place = RatingRowPicture.PlaceOf(row);
            Sign = RatingRowPicture.SignOf(row);
            Rating = Copy.RatingNumber(row.Rating);
        }

        /// <summary>"12"; None for a player under the board's top.</summary>
        public Option<string> Place { get; }

        public Option<Icon> Sign { get; }

        public string You { get; } = Copy.DailyYou;

        /// <summary>"1,586"</summary>
        public string Rating { get; }
    }

    /// <summary>A part of the board's list with the player's plate across it: the rows over the plate, the plate, and the rows under it.</summary>
    public sealed class RatingListPicture
    {
        internal RatingListPicture(ReadOnlyArray<RatingRow> rows)
        {
            Above = RatingRowPicture.AllOf(rows.TakeWhile(row => !row.IsYou));
            You = new RatingYouPicture(rows.Single(row => row.IsYou));
            Below = RatingRowPicture.AllOf(rows.SkipWhile(row => !row.IsYou).Skip(1));
        }

        public ReadOnlyArray<RatingRowPicture> Above { get; }

        public RatingYouPicture You { get; }

        public ReadOnlyArray<RatingRowPicture> Below { get; }
    }

    /// <summary>In place of the player's part of the list, for one who is not on the board: their rating, why, and the plate that starts a duel.</summary>
    public sealed class RatingOffTheBoardPicture
    {
        private RatingOffTheBoardPicture(RatingBoardAnswer answer, params string[] why)
        {
            Rating = Copy.RatingOf(new ShownRating(answer.Rating, answer.IsProvisional));
            Why = ReadOnlyArray.CopyOf(why);
        }

        /// <summary>"YOUR RATING"</summary>
        public string Heading { get; } = Copy.DuelYourRating;

        /// <summary>"1,662?"</summary>
        public string Rating { get; }

        /// <summary>The sentences under it, each on a line of its own: "Your rating is still settling.", "Play more rated duels."</summary>
        public ReadOnlyArray<string> Why { get; }

        /// <summary>"START A DUEL"</summary>
        public string Plate { get; } = Copy.DuelStart;

        internal static RatingOffTheBoardPicture Of(RatingBoardAnswer answer) => answer.Standing is RatingBoardStanding.Unsettled
            ? new RatingOffTheBoardPicture(answer, Copy.StillSettling, Copy.PlayMoreRated)
            : new RatingOffTheBoardPicture(answer, Copy.BoardShowsTheLastWeek);
    }

    /// <summary>What lies on the rating board's page. Closed set.</summary>
    public abstract class RatingBoardBodyPicture
    {
        private RatingBoardBodyPicture()
        {
        }

        /// <summary>The server is being asked: "ONE MOMENT", once it takes a while.</summary>
        public sealed class Asking : RatingBoardBodyPicture
        {
            internal Asking()
            {
            }

            public string Word { get; } = Copy.DailyAsking;
        }

        /// <summary>Nothing, under the slip that says why.</summary>
        public sealed class Blank : RatingBoardBodyPicture
        {
            internal Blank()
            {
            }
        }

        /// <summary>The player is among the board's top, and their plate lies in its list.</summary>
        public sealed class InTheTop : RatingBoardBodyPicture
        {
            internal InTheTop(RatingBoardAnswer answer) => List = new RatingListPicture(answer.Top);

            public RatingListPicture List { get; }
        }

        /// <summary>The player is under the board's top: the top, and the part of the list around them.</summary>
        public sealed class UnderTheTop : RatingBoardBodyPicture
        {
            internal UnderTheTop(RatingBoardAnswer answer, ReadOnlyArray<RatingRow> around)
            {
                Top = RatingRowPicture.AllOf(answer.Top);
                Around = new RatingListPicture(around);
            }

            public ReadOnlyArray<RatingRowPicture> Top { get; }

            /// <summary>"AROUND YOU"</summary>
            public string AroundHeading { get; } = Copy.AroundYou;

            /// <summary>"Only the top 100 have a place."</summary>
            public string NoPlace { get; } = Copy.OnlyTheTopHaveAPlace;

            public RatingListPicture Around { get; }
        }

        /// <summary>The player is not on the board: its top, which may have no row, and their own rating.</summary>
        public sealed class WithoutThePlayer : RatingBoardBodyPicture
        {
            internal WithoutThePlayer(RatingBoardAnswer answer)
            {
                Top = RatingRowPicture.AllOf(answer.Top);
                You = RatingOffTheBoardPicture.Of(answer);
            }

            public ReadOnlyArray<RatingRowPicture> Top { get; }

            /// <summary>
            /// On the board's paper while nobody is on it, one sentence in the parts its lines are made of: "No one is on the
            /// board yet."
            /// </summary>
            public ReadOnlyArray<string> NoOne { get; } = ReadOnlyArray.Of(Copy.NoOne, Copy.IsOn, Copy.The, Copy.BoardYet);

            public RatingOffTheBoardPicture You { get; }
        }

        internal static RatingBoardBodyPicture Of(RatingBoardState state) => state switch
        {
            RatingBoardState.Asked => new Asking(),
            RatingBoardState.NoAnswer => new Blank(),
            RatingBoardState.Given given => Of(given.Answer),
            _ => throw new ArgumentOutOfRangeException(nameof(state), "The board's page has nothing for this state."),
        };

        private static RatingBoardBodyPicture Of(RatingBoardAnswer answer) => answer.Standing switch
        {
            RatingBoardStanding.InTop => new InTheTop(answer),
            RatingBoardStanding.Below below => new UnderTheTop(answer, below.Around),
            RatingBoardStanding.Unsettled or RatingBoardStanding.Inactive => new WithoutThePlayer(answer),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), "The board's page has nothing for this standing."),
        };
    }

    /// <summary>
    /// What the rating board's page shows (Q194), as the design the user picked draws it (Q199,
    /// docs/design-q198/pick/board.html): the board's top and the player's part of the list, or their rating while they are
    /// not on it, and the slip that lies over the page. It holds every string the page shows.
    /// </summary>
    public sealed class RatingBoardPicture
    {
        /// <summary>How many rows of the top stand on a narrow window before the list is torn, so that the player's part shows too; on a wide one, two columns of ten.</summary>
        private const int RowsOnANarrowWindow = 7;

        private const int RowsOnAWideWindow = 20;

        private RatingBoardPicture(RatingBoardState state, DuelNotice notice)
        {
            Body = RatingBoardBodyPicture.Of(state);
            IsAsking = notice == DuelNotice.Asking;
            Slip = state is RatingBoardState.NoAnswer ? Option.Some(SlipPicture.NoRatingBoard) : SlipPicture.Of(notice, DuelKind.Rated);
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.RatingBoardHeading;

        /// <summary>"TOP 100", over the list.</summary>
        public string TopHeading { get; } = Copy.TopHundred;

        public RatingBoardBodyPicture Body { get; }

        /// <summary>Whether the server is being asked for a duel: the plate stays down and takes no press until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        public static RatingBoardPicture Of(AppScreen.RatingBoard screen) => new(screen.State, screen.Notice);

        /// <summary>How many rows of the top the window shows beside another part of the page: on a square one the whole list, which scrolls.</summary>
        public static int TopRowsOn(TicketForm form) => form switch
        {
            TicketForm.Phone or TicketForm.Split or TicketForm.Tall => RowsOnANarrowWindow,
            TicketForm.Square => DuelRules.BoardTop,
            TicketForm.Wide => RowsOnAWideWindow,
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The board has no layout for this window."),
        };
    }
}
