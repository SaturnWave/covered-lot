using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>The plate over a replay: whose try it is, and what it came to.</summary>
    public sealed class ReplayTitlePicture
    {
        internal ReplayTitlePicture(DuelHalfPicture half, Option<string> par)
        {
            Name = half.Name;
            NameLines = ReadOnlyArray.CopyOf(half.Name.Split(' '));
            Sign = half.Sign;
            Try = half.Try.InOneLine;
            Par = par;
        }

        /// <summary>"COPPER FINCH", or "YOU".</summary>
        public string Name { get; }

        /// <summary>Its words, for a window that prints them one under the other.</summary>
        public ReadOnlyArray<string> NameLines { get; }

        /// <summary>None for a player who stands no sign beside their name.</summary>
        public Option<Icon> Sign { get; }

        /// <summary>"4 BAYS", or "NOT SOLVED".</summary>
        public string Try { get; }

        /// <summary>"PAR 3"</summary>
        public Option<string> Par { get; }
    }

    /// <summary>How a piece stands on the sheet of a replay's moves. Closed set.</summary>
    public enum ReplayMoveState
    {
        /// <summary>It left before the latest one.</summary>
        Left,

        /// <summary>It is the one that left last, and stands up from the sheet.</summary>
        Latest,

        /// <summary>It is still in the lot.</summary>
        ToCome,
    }

    /// <summary>A piece on the sheet of a replay's moves.</summary>
    public sealed class ReplayMovePicture
    {
        internal ReplayMovePicture(Swatch swatch, ReplayMoveState state)
        {
            Swatch = swatch;
            State = state;
        }

        public Swatch Swatch { get; }

        public ReplayMoveState State { get; }
    }

    /// <summary>What the page of a replay shows under its title. Closed set.</summary>
    public abstract class ReplayBodyPicture
    {
        private ReplayBodyPicture()
        {
        }

        /// <summary>"2X", on the last of the plates that play a try, which stand on the page in every state: it is lit while the try plays at twice the speed.</summary>
        public string Fast { get; } = Copy.TwiceAsFast;

        /// <summary>The server is being asked: "ONE MOMENT", once it takes a while.</summary>
        public sealed class Asking : ReplayBodyPicture
        {
            internal Asking()
            {
            }

            public string Word { get; } = Copy.DailyAsking;
        }

        /// <summary>Nothing, under the slip that says why.</summary>
        public sealed class Blank : ReplayBodyPicture
        {
            internal Blank()
            {
            }
        }

        /// <summary>The try as far as it has been watched: the sheet of its moves under the lot and the bays, and the plates that play it.</summary>
        public sealed class Shown : ReplayBodyPicture
        {
            /// <summary>How many pieces a row of the sheet holds on a narrow or a square window, and on a wide one, where they are larger.</summary>
            private const int MostInARow = 11;

            private const int MostInAWideWindowsRow = 7;

            /// <summary>How many pieces the lot has: the rows are as long in every replay of a lot, also of a try that ended early.</summary>
            private readonly int _pieces;

            internal Shown(Watching watching)
            {
                _pieces = watching.Try.Entry.Level.VehicleCount;
                Moves = ReadOnlyArray.CopyOf(watching.Try.Order.Select((piece, index) => new ReplayMovePicture(
                    Palette.SwatchOf(ColourOf(watching.Try, piece)), StateOf(index + 1, watching.Step))));
                NoMoves = Moves.IsEmpty ? Option.Some(Copy.NoPieceLeft) : Option.None<string>();
                CanStepBack = !watching.IsAtTheStart;
                CanStepOn = !watching.IsOver;
                CanPlay = !Moves.IsEmpty;
                Play = watching.IsPlaying ? Icon.Bars : watching.IsOver ? Icon.Restart : Icon.Play;
                IsFast = watching.IsFast;
            }

            /// <summary>The pieces in the order they leave; none for a try given up before its first move.</summary>
            public ReadOnlyArray<ReplayMovePicture> Moves { get; }

            /// <summary>In their place when there is none: "No piece left the lot."</summary>
            public Option<string> NoMoves { get; }

            /// <summary>Whether a piece can come back, or another leave: at the try's start and at its end a plate takes no press.</summary>
            public bool CanStepBack { get; }

            public bool CanStepOn { get; }

            /// <summary>Whether there is anything to play: the red plate takes no press on a try in which no piece left.</summary>
            public bool CanPlay { get; }

            /// <summary>The mark on the red plate: two bars while it plays, which stop it, the play mark while it is stopped, and at the end the one that begins again.</summary>
            public Icon Play { get; }

            /// <summary>Whether the try plays at twice the speed.</summary>
            public bool IsFast { get; }

            /// <summary>
            /// The rows the window's sheet has for the pieces of the lot, as few as hold them, and each as long as the others: its
            /// places in order, empty after the try's last move, so that the sheet is as large for a try that ended early.
            /// </summary>
            public IReadOnlyList<ReadOnlyArray<Option<ReplayMovePicture>>> RowsOn(TicketForm form)
            {
                int most = form == TicketForm.Wide ? MostInAWideWindowsRow : MostInARow;
                int count = DividedUp(_pieces, most);
                int length = DividedUp(_pieces, count);
                var rows = new List<ReadOnlyArray<Option<ReplayMovePicture>>>(count);
                for (int first = 0; first < count * length; first += length)
                {
                    var places = new Option<ReplayMovePicture>[length];
                    for (int place = 0; place < length && first + place < Moves.Count; place++)
                    {
                        places[place] = Option.Some(Moves[first + place]);
                    }

                    rows.Add(ReadOnlyArray.CopyOf(places));
                }

                return rows;
            }

            private static ReplayMoveState StateOf(int move, int step) =>
                move < step ? ReplayMoveState.Left : move == step ? ReplayMoveState.Latest : ReplayMoveState.ToCome;

            private static ColourId ColourOf(WatchedTry watched, PieceId piece) => watched.Entry.Level.VehicleOf(piece).Colour;

            private static int DividedUp(int amount, int by) => (amount + by - 1) / by;
        }

        internal static ReplayBodyPicture Of(ReplayState state) => state switch
        {
            ReplayState.Asked => new Asking(),
            ReplayState.NoAnswer or ReplayState.Gone => new Blank(),
            ReplayState.Given given => new Shown(given.Watching),
            _ => throw new ArgumentOutOfRangeException(nameof(state), "The page of a replay has nothing for this state."),
        };
    }

    /// <summary>
    /// What the page of a replay shows (Q199), as the design the user picked draws it (docs/design-q198/pick/replay.html): the
    /// plate over the lot, the sheet of moves and the plates that play them, and the slip that lies over the page when there
    /// is no try to watch. The lot and its bays are the stage's. It holds every string the page shows.
    /// </summary>
    public sealed class ReplayPicture
    {
        private ReplayPicture(ReplayTitlePicture title, ReplayState state)
        {
            Title = title;
            Body = ReplayBodyPicture.Of(state);
            Slip = state switch
            {
                ReplayState.NoAnswer => Option.Some(SlipPicture.NoReplay),
                ReplayState.Gone => Option.Some(SlipPicture.ReplayGone),
                _ => Option.None<SlipPicture>(),
            };
        }

        public ReplayTitlePicture Title { get; }

        public ReplayBodyPicture Body { get; }

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        /// <summary>The page as it stands now: watching a try changes it with each piece.</summary>
        public static ReplayPicture Of(AppScreen.Replay screen) => new(TitleOf(screen), screen.State);

        private static ReplayTitlePicture TitleOf(AppScreen.Replay screen) => (screen.Side, screen.From.Standing) switch
        {
            (DuelSide.Mine, DuelStanding.Over over) =>
                new ReplayTitlePicture(DuelHalfPicture.OfThePlayer(screen.From.Sign, TryPicture.Of(over.Result.Mine)), TryPicture.ParOf(over.Result.Mine)),
            (DuelSide.Theirs, DuelStanding.Over { Result: DuelResult.Played played }) =>
                new ReplayTitlePicture(DuelHalfPicture.OfTheOpponent(played), TryPicture.ParOf(played.Theirs)),
            _ => throw new ArgumentOutOfRangeException(nameof(screen), "The duel has no such try to watch."),
        };
    }
}
