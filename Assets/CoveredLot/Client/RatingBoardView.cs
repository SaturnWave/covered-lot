using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The rating board's page (Q194; docs/design-q198/pick/board.html): one long printed list, of which the page shows the
    /// board's top and the player's part, a red plate laid across it with their rating. A player among the top finds their
    /// plate in its list; one who is not on the board, their rating under it and the plate that starts a duel.
    /// </summary>
    public sealed class RatingBoardView : DuelView<AppScreen.RatingBoard>
    {
        /// <summary>The plate that starts a duel, made anew with the page; None on a page that has the player on the board.</summary>
        private Option<WordPlate> _start;

        /// <summary>The sheet that is blank while the board is asked for; None once something is printed.</summary>
        private Option<RatingSheet> _blank;

        public RatingBoardView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, StyleNames.RatingBoard)
        {
            List = new RatingList(ink);
            Fit();
        }

        /// <summary>What of the board scrolls, which is on the page on a phone, a tall or a square window.</summary>
        public RatingList List { get; }

        private bool IsLarge => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        protected override void Open() => List.ScrollToTheTop();

        protected override void Fit() => List.Reach(Padding, Window);

        protected override void Repad(SafeInsets insets) => Fit();

        protected override bool IsPrintedAlike(AppScreen.RatingBoard before, AppScreen.RatingBoard now) => ReferenceEquals(before.State, now.State);

        protected override void Print(AppScreen.RatingBoard screen)
        {
            RatingBoardPicture board = RatingBoardPicture.Of(screen);
            SetTitle(board.Title);
            EnableInClassList(StyleNames.BoardInTheTop, board.Body is RatingBoardBodyPicture.InTheTop);
            _start = Option.None<WordPlate>();
            _blank = Option.None<RatingSheet>();
            Body.Clear();
            Body.Add(BoardOf(board));
        }

        protected override void Update(AppScreen.RatingBoard screen)
        {
            RatingBoardPicture board = RatingBoardPicture.Of(screen);
            if (_start.TryGet(out WordPlate? start) && board.Body is RatingBoardBodyPicture.WithoutThePlayer { You: { } you })
            {
                start.Word = you.Plate;
                HoldWhileAsking(start, word => start.Word = word, board.IsAsking, board.AskingPlate);
            }

            if (_blank.TryGet(out RatingSheet? blank) && board.Body is RatingBoardBodyPicture.Asking asking)
            {
                SayOnceItTakesAWhile(() => blank.AddWord(asking.Word));
            }

            ShowSlip(board.Slip);
        }

        /// <summary>The slip over a page that got no board asks for it once more, or leaves; one over a board is about the duel that its plate asked for.</summary>
        protected override void Press(SlipAct act)
        {
            if (Navigator.Screen is not AppScreen.RatingBoard { State: RatingBoardState.NoAnswer })
            {
                base.Press(act);
                return;
            }

            switch (act)
            {
                case SlipAct.TryAgain:
                    Navigator.ShowRatingBoard();
                    break;
                case SlipAct.Back:
                    Navigator.LeaveDuels();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The slip over a page without a board has no such plate.");
            }
        }

        private VisualElement BoardOf(RatingBoardPicture board)
        {
            switch (board.Body)
            {
                case RatingBoardBodyPicture.Asking:
                case RatingBoardBodyPicture.Blank:
                    RatingSheet blank = RatingSheet.Blank(Ink, board.TopHeading);
                    _blank = Option.Some(blank);
                    return blank;
                case RatingBoardBodyPicture.InTheTop top when IsLarge:
                    return HalvesOf(top.Halves, board.TopHeading);
                case RatingBoardBodyPicture.InTheTop top:
                    List.ShowWhole(top.List, board.TopHeading, Window);
                    return List;
                case RatingBoardBodyPicture.UnderTheTop under:
                    return PartsOf(under, board.TopHeading);
                case RatingBoardBodyPicture.WithoutThePlayer without:
                    WordPlate start = WordPlate.High(() => Do(Navigator.StartDuel));
                    start.SetTone(PlateTone.Accent);
                    _start = Option.Some(start);
                    return new BoardWithoutThePlayer(Ink, without, board.TopHeading, Window, start);
                default:
                    throw new ArgumentOutOfRangeException(nameof(board), "The rating board's page has nothing for this.");
            }
        }

        /// <summary>The list with the player in it, in the two halves a square or a wide window has side by side, or alone on one sheet while it is short.</summary>
        private VisualElement HalvesOf(ReadOnlyArray<RatingListPicture> halves, string heading)
        {
            VisualElement panes = Classed.Box(StyleNames.BoardPanes, RatingSheet.FromTheHead(Ink, halves[0], heading, Window));
            if (halves.Count > 1)
            {
                RatingSheet rest = RatingSheet.TornOff(Ink, halves[1], Window);
                rest.AddToClassList(StyleNames.BoardNear);
                panes.Add(rest);
            }

            return panes;
        }

        /// <summary>The board's top and the strip around the player: under one another, or side by side on a square or a wide window.</summary>
        private VisualElement PartsOf(RatingBoardBodyPicture.UnderTheTop board, string heading)
        {
            ReadOnlyArray<RatingListPicture> top = board.TopOn(Window.Ticket);
            RatingSheet around = RatingSheet.Around(Ink, board, Window);
            around.AddToClassList(StyleNames.BoardNear);
            if (Window.Ticket == TicketForm.Wide)
            {
                RatingSheet columns = RatingSheet.InColumns(Ink, top, heading);
                columns.AddToClassList(StyleNames.BoardBest);
                return Classed.Box(StyleNames.BoardPanes, columns, around);
            }

            RatingSheet best = RatingSheet.FromTheHead(Ink, top[0], heading, Window);
            if (Window.Ticket == TicketForm.Square)
            {
                List.Show(best);
                return Classed.Box(StyleNames.BoardPanes, List, around);
            }

            List.Show(best, around);
            return List;
        }
    }
}
