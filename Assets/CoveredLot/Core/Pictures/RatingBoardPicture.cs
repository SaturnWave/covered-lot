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

    /// <summary>
    /// A part of the board's list, or all of it: its rows, and on the part that has the player's row their plate, laid across
    /// the list, with the rows under it.
    /// </summary>
    public sealed class RatingListPicture
    {
        /// <summary>How many rows high each half of the list is on a square or a wide window, and how many of them the player's plate takes.</summary>
        private const int RowsOfAHalf = 11;
        private const int RowsOfThePlate = 3;

        /// <summary>How many rows stand over the plate at most where rows can stand under it too, so that the player sees both neighbours.</summary>
        private const int MostOverThePlate = 4;

        private RatingListPicture(
            IEnumerable<RatingRowPicture> above, Option<RatingYouPicture> you, IEnumerable<RatingRowPicture> below, bool goesOn)
        {
            Above = ReadOnlyArray.CopyOf(above);
            You = you;
            Below = ReadOnlyArray.CopyOf(below);
            GoesOn = goesOn;
        }

        /// <summary>The rows over the player's plate; on a part without it, all of them.</summary>
        public ReadOnlyArray<RatingRowPicture> Above { get; }

        /// <summary>The player's own row; None on a part without it.</summary>
        public Option<RatingYouPicture> You { get; }

        public ReadOnlyArray<RatingRowPicture> Below { get; }

        /// <summary>Whether the list goes on after this part, which is then torn off it there.</summary>
        public bool GoesOn { get; }

        /// <summary>These rows, one of which is the player's.</summary>
        internal static RatingListPicture WithThePlayer(ReadOnlyArray<RatingRow> rows, bool goesOn) => new(
            RatingRowPicture.AllOf(rows.TakeWhile(row => !row.IsYou)),
            Option.Some(new RatingYouPicture(rows.Single(row => row.IsYou))),
            RatingRowPicture.AllOf(rows.SkipWhile(row => !row.IsYou).Skip(1)),
            goesOn);

        /// <summary>The first of these rows, none of them the player's, in columns of so many: as many columns as they fill, up to the most a window has room for.</summary>
        internal static ReadOnlyArray<RatingListPicture> InColumns(ReadOnlyArray<RatingRowPicture> rows, int rowsOfAColumn, int mostColumns)
        {
            var columns = new List<RatingListPicture>(mostColumns);
            for (int from = 0; from < rows.Count && columns.Count < mostColumns; from += rowsOfAColumn)
            {
                columns.Add(new RatingListPicture(
                    rows.Skip(from).Take(rowsOfAColumn), Option.None<RatingYouPicture>(), ReadOnlyArray.Empty<RatingRowPicture>(), goesOn: from + rowsOfAColumn < rows.Count));
            }

            return ReadOnlyArray.CopyOf(columns);
        }

        /// <summary>
        /// The whole list in the two halves a square or a wide window has: its first rows, and the player's plate with their
        /// neighbours, both as high as each other where there are players enough. The plate lies on the first half while it has
        /// room there; rows are left out between the halves for a player far down the list.
        /// </summary>
        internal ReadOnlyArray<RatingListPicture> InHalves()
        {
            const int besideThePlate = RowsOfAHalf - RowsOfThePlate;
            if (Above.Count <= besideThePlate)
            {
                int under = Math.Min(Below.Count, besideThePlate - Above.Count);
                var first = new RatingListPicture(Above, You, Below.Take(under), goesOn: under < Below.Count);
                return first.GoesOn
                    ? ReadOnlyArray.Of(first, new RatingListPicture(
                        Below.Skip(under).Take(RowsOfAHalf), Option.None<RatingYouPicture>(), ReadOnlyArray.Empty<RatingRowPicture>(), goesOn: under + RowsOfAHalf < Below.Count))
                    : ReadOnlyArray.Of(first);
            }

            // The row before the plate stands over it, so that the half begins with paper and not with the plate.
            int afterTheFirstHalf = Above.Count - RowsOfAHalf;
            int underThePlate = Math.Min(Below.Count, besideThePlate - Math.Min(Math.Max(afterTheFirstHalf, 1), MostOverThePlate));
            int overThePlate = Math.Max(Math.Min(afterTheFirstHalf, besideThePlate - underThePlate), 1);
            return ReadOnlyArray.Of(
                new RatingListPicture(
                    Above.Take(Math.Min(RowsOfAHalf, Above.Count - overThePlate)), Option.None<RatingYouPicture>(), ReadOnlyArray.Empty<RatingRowPicture>(), goesOn: true),
                new RatingListPicture(Above.Skip(Above.Count - overThePlate), You, Below.Take(underThePlate), goesOn: underThePlate < Below.Count));
        }
    }

    /// <summary>In place of the player's part of the list, for one who is not on the board: their rating, why, and the plate that starts a duel.</summary>
    public sealed class RatingOffTheBoardPicture
    {
        private RatingOffTheBoardPicture(RatingBoardAnswer answer, params string[] why)
        {
            Heading = answer.Top.IsEmpty ? Option.None<string>() : Option.Some(Copy.DuelYourRating);
            Rating = Copy.RatingOf(new ShownRating(answer.Rating, answer.IsProvisional));
            Why = ReadOnlyArray.CopyOf(why);
        }

        /// <summary>"YOUR RATING", under a list of others' ratings; None where theirs is the only one on the page.</summary>
        public Option<string> Heading { get; }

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
            internal InTheTop(RatingBoardAnswer answer)
            {
                List = RatingListPicture.WithThePlayer(answer.Top, goesOn: false);
                Halves = List.InHalves();
            }

            /// <summary>The whole list, as a phone or a tall window has it, which scrolls it.</summary>
            public RatingListPicture List { get; }

            /// <summary>What a square or a wide window has of it, side by side: two halves, or one where it holds the whole list.</summary>
            public ReadOnlyArray<RatingListPicture> Halves { get; }
        }

        /// <summary>The player is under the board's top: the top, and the part of the list around them.</summary>
        public sealed class UnderTheTop : RatingBoardBodyPicture
        {
            internal UnderTheTop(RatingBoardAnswer answer, ReadOnlyArray<RatingRow> around)
            {
                Top = RatingRowPicture.AllOf(answer.Top);
                Around = RatingListPicture.WithThePlayer(around, goesOn: true);
            }

            public ReadOnlyArray<RatingRowPicture> Top { get; }

            /// <summary>What this window has of the top beside the player's part: its first seven rows, the whole list, which scrolls, or two columns of ten.</summary>
            public ReadOnlyArray<RatingListPicture> TopOn(TicketForm form) => form switch
            {
                TicketForm.Phone or TicketForm.Split or TicketForm.Tall => RatingListPicture.InColumns(Top, rowsOfAColumn: 7, mostColumns: 1),
                TicketForm.Square => RatingListPicture.InColumns(Top, rowsOfAColumn: DuelRules.BoardTop, mostColumns: 1),
                TicketForm.Wide => RatingListPicture.InColumns(Top, rowsOfAColumn: 10, mostColumns: 2),
                _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The board has no layout for this window."),
            };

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

            public RatingOffTheBoardPicture You { get; }

            /// <summary>What this window has of the top over the player's rating: its first eleven rows, or two columns of nine; no column while nobody is on the board.</summary>
            public ReadOnlyArray<RatingListPicture> TopOn(TicketForm form) => IsLarge(form)
                ? RatingListPicture.InColumns(Top, rowsOfAColumn: 9, mostColumns: 2)
                : RatingListPicture.InColumns(Top, rowsOfAColumn: 11, mostColumns: 1);

            /// <summary>What the board's paper says while nobody is on it, in the lines this window breaks it into: "No one is on", "the board yet."</summary>
            public static ReadOnlyArray<string> NoOneOn(TicketForm form) => IsLarge(form)
                ? ReadOnlyArray.Of(Copy.NoOne, Copy.IsOn + " " + Copy.The, Copy.BoardYet)
                : ReadOnlyArray.Of(Copy.NoOne + " " + Copy.IsOn, Copy.The + " " + Copy.BoardYet);

            private static bool IsLarge(TicketForm form) => form switch
            {
                TicketForm.Phone or TicketForm.Split or TicketForm.Tall => false,
                TicketForm.Square or TicketForm.Wide => true,
                _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The board has no layout for this window."),
            };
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
    }
}
