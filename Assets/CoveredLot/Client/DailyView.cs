using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The Daily Lot's page in the design the user picked (Q199, docs/design-q198/pick/daily.html): Back and the page's name,
    /// the day's ticket, and the plate that plays the lot. While the server is asked for the lot the plate stays down, and
    /// says so once the answer takes a while; when none comes, or there is no lot, a slip over the page says it. The league's
    /// plate and SHARE, which the design has beside it, come with the league's pages; until then their place on square and
    /// wide windows stays empty.
    /// </summary>
    public sealed class DailyView : VisualElement
    {
        /// <summary>How long the server may take before the plate says it is being asked: an answer sooner than this needs no word.</summary>
        private const long AskingWordAfterMs = 800;

        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly Action _screenChanged;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly Label _title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);

        private readonly VisualElement _bar = Classed.Element(StyleNames.PaperBar, PickingMode.Ignore);
        private readonly WordPlate _play;

        /// <summary>PLAY AGAIN under a phone's or a tall window's ticket, which is lower than the plate of a day still to play.</summary>
        private readonly WordPlate _playAgain;
        private readonly SlipView _slip;

        /// <summary>The day's ticket, under the bar, made anew for each page.</summary>
        private Option<DayTicket> _ticket;
        private Option<AppScreen.Daily> _shown;
        private Option<IVisualElementScheduledItem> _askingWord;
        private WindowShape _shape = WindowShape.PhoneUpright;
        private SafeInsets _insets;

        public DailyView(Navigator navigator, Ink ink, Action screenChanged)
        {
            _navigator = navigator;
            _ink = ink;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Daily);
            pickingMode = PickingMode.Ignore;

            var back = new PlateButton(chamfer: 6, depth: 5, Leave);
            back.SetTone(PlateTone.Dark);
            back.AddToClassList(StyleNames.Press4);
            back.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            _bar.Add(back);
            _bar.Add(_title);
            _column.Add(_bar);

            _play = WordPlate.HighToPlay(Play);
            _playAgain = WordPlate.LowToPlay(Play);
            VisualElement plates = Classed.Element(StyleNames.DailyPlates, PickingMode.Ignore);
            plates.Add(_play);
            plates.Add(_playAgain);
            plates.Add(Classed.Element(StyleNames.DailyLeague, PickingMode.Ignore));
            _column.Add(plates);

            _slip = new SlipView(ink, PressSlip);
            Add(_backdrop);
            Add(_column);
            Add(_slip);
            PaperSize.SetOn(this, _shape.Ticket);
            Pad(_insets);
        }

        /// <summary>Shows the page as the navigator's screen has it now.</summary>
        public void Show(AppScreen.Daily screen)
        {
            Option<AppScreen.Daily> before = _shown;
            _shown = Option.Some(screen);
            if (!before.TryGet(out AppScreen.Daily? shown))
            {
                Paint(screen, isNewPage: true);
            }
            else if (!ReferenceEquals(shown, screen))
            {
                Paint(screen, isNewPage: !ReferenceEquals(shown.Page, screen.Page));
            }
        }

        /// <summary>Lays the page out for the window: its ticket is printed in the size the window calls for.</summary>
        public void Shape(WindowShape shape)
        {
            if (shape.Matches(_shape))
            {
                return;
            }

            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            _slip.Shape(shape);
            Pad(_insets);
            if (_shown.TryGet(out AppScreen.Daily? shown))
            {
                Paint(shown, isNewPage: true);
            }
        }

        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            ColumnPadding padding = ColumnPadding.ForTicket(insets);
            _column.style.paddingTop = padding.Top.Value;
            _column.style.paddingLeft = padding.Left.Value;
            _column.style.paddingBottom = padding.Bottom.Value;
            _column.style.paddingRight = padding.Right.Value;
        }

        public void InkResolved() => _backdrop.Paint(_ink);

        private void Paint(AppScreen.Daily screen, bool isNewPage)
        {
            DailyPicture picture = DailyPicture.Of(screen);
            _title.text = picture.Title;
            if (isNewPage)
            {
                SetTicket(picture);
            }

            ShowPlate(picture);
            _slip.Show(picture.Slip);
        }

        /// <summary>Prints the page's ticket, and tells the sheet which of its states it is in.</summary>
        private void SetTicket(DailyPicture picture)
        {
            if (_ticket.TryGet(out DayTicket? before))
            {
                before.RemoveFromHierarchy();
            }

            var ticket = new DayTicket(_ink, picture, _shape.Ticket);
            _ticket = Option.Some(ticket);
            _column.Insert(_column.IndexOf(_bar) + 1, ticket);
            EnableInClassList(StyleNames.DailyAfter, picture.Everyone.HasValue);
            EnableInClassList(StyleNames.DailyLater, picture.Face is DailyFacePicture.SolvedLater);
            EnableInClassList(StyleNames.DailyUnsolved, picture.Face is DailyFacePicture.NotSolved);
            EnableInClassList(StyleNames.DailyFirst, picture.Days is DailyDaysPicture.FirstDay);
        }

        /// <summary>
        /// Shows the plate for the day: the high one, but on a phone or a tall window the lower one once the first try has
        /// ended. It is red while the day's lot is still to be solved, and dark after a win, when it only plays for practice.
        /// </summary>
        private void ShowPlate(DailyPicture picture)
        {
            bool isLow = picture.Everyone.HasValue && _shape.Ticket is TicketForm.Phone or TicketForm.Split or TicketForm.Tall;
            WordPlate plate = isLow ? _playAgain : _play;
            _play.style.display = isLow ? DisplayStyle.None : DisplayStyle.Flex;
            _playAgain.style.display = isLow ? DisplayStyle.Flex : DisplayStyle.None;
            plate.SetTone(picture.Face is DailyFacePicture.Solved ? PlateTone.Dark : PlateTone.Accent);
            plate.Word = picture.Plate;
            plate.EnableInClassList(StyleNames.DailyAsking, picture.IsAsking);
            if (_askingWord.TryGet(out IVisualElementScheduledItem? waiting))
            {
                waiting.Pause();
            }

            _askingWord = picture.IsAsking
                ? Option.Some(schedule.Execute(() => plate.Word = picture.AskingPlate).StartingIn(AskingWordAfterMs))
                : Option.None<IVisualElementScheduledItem>();
        }

        private void Play()
        {
            _navigator.PlayDaily();
            _screenChanged();
        }

        private void Leave()
        {
            _navigator.LeaveDaily();
            _screenChanged();
        }

        /// <summary>Does what the slip's plate says: asks for the lot once more, or puts the slip away.</summary>
        private void PressSlip(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Play();
                    break;
                case SlipAct.Back:
                    _navigator.CloseDailyNotice();
                    _screenChanged();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The page's slips have no such plate.");
            }
        }
    }
}
