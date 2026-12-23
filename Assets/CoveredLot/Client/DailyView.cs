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
    /// The Daily Lot's page in the design the user picked (Q199, docs/design-q198/pick/daily.html): Back and the page's name,
    /// the day's ticket, the plate that plays the lot and the league's. While the server is asked for the lot the plate stays
    /// down, and says so once the answer takes a while; when none comes, or there is no lot, a slip over the page says it.
    /// A player who is not in the league has no plate of it: its place on square and wide windows stays empty. SHARE, which
    /// the design has beside PLAY AGAIN after a win, is still to come.
    /// </summary>
    public sealed class DailyView : PaperPage
    {
        /// <summary>How long the server may take before the plate says it is being asked: an answer sooner than this needs no word.</summary>
        private const long AskingWordAfterMs = 800;

        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly PaperBar _bar;

        /// <summary>The place of the league's plate, which is made anew with the ticket.</summary>
        private readonly VisualElement _league = Classed.Element(StyleNames.DailyLeague, PickingMode.Ignore);
        private readonly WordPlate _play;

        /// <summary>PLAY AGAIN under a phone's or a tall window's ticket, which is lower than the plate of a day still to play.</summary>
        private readonly WordPlate _playAgain;
        private readonly SlipView _slip;

        /// <summary>The day's ticket, under the bar, made anew for each page.</summary>
        private Option<DayTicket> _ticket;
        private Option<AppScreen.Daily> _shown;
        private Option<IVisualElementScheduledItem> _askingWord;

        public DailyView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.Daily)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            _bar = new PaperBar(Leave);
            _play = WordPlate.HighToPlay(Play);
            _playAgain = WordPlate.LowToPlay(Play);
            Column.Add(_bar);
            Column.Add(Classed.Box(StyleNames.DailyPlates, _league, _play, _playAgain));

            _slip = new SlipView(ink, PressSlip);
            Add(_slip);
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

        protected override void Reprint()
        {
            _slip.Shape(Window);
            if (_shown.TryGet(out AppScreen.Daily? shown))
            {
                Paint(shown, isNewPage: true);
            }
        }

        private void Paint(AppScreen.Daily screen, bool isNewPage)
        {
            DailyPicture picture = DailyPicture.Of(screen);
            _bar.Title = picture.Title;
            if (isNewPage)
            {
                SetTicket(picture);
            }

            SetLeague(picture.League);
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

            var ticket = new DayTicket(Ink, picture, Window.Ticket);
            _ticket = Option.Some(ticket);
            Column.Insert(Column.IndexOf(_bar) + 1, ticket);
            EnableInClassList(StyleNames.DailyAfter, picture.Everyone.HasValue);
            EnableInClassList(StyleNames.DailyLater, picture.Face is DailyFacePicture.SolvedLater);
            EnableInClassList(StyleNames.DailyUnsolved, picture.Face is DailyFacePicture.NotSolved);
            EnableInClassList(StyleNames.DailyFirst, picture.Days is DailyDaysPicture.FirstDay);
        }

        /// <summary>
        /// Puts the league's plate in its place, which a phone or a tall window has only for a plate. The league's table can
        /// come while the day's page stays, so the plate is made anew each time.
        /// </summary>
        private void SetLeague(Option<LeaguePlatePicture> league)
        {
            _league.Clear();
            if (league.TryGet(out LeaguePlatePicture? picture))
            {
                _league.Add(LeaguePlate.In(Window, picture, ShowLeague));
            }

            _league.EnableInClassList(StyleNames.DailyLeagueNone, !league.HasValue);
        }

        /// <summary>
        /// Shows the plate for the day: the high one, but on a phone or a tall window the lower one once the first try has
        /// ended. It is red while the day's lot is still to be solved, and dark after a win, when it only plays for practice.
        /// </summary>
        private void ShowPlate(DailyPicture picture)
        {
            bool isLow = picture.Everyone.HasValue && Window.Ticket is TicketForm.Phone or TicketForm.Split or TicketForm.Tall;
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

        private void ShowLeague()
        {
            _navigator.ShowLeague();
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
