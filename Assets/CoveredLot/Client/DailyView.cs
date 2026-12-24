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
    /// the day's ticket, the plate that plays the lot and the league's. While the server is asked for the lot the plate stays
    /// down, and says so once the answer takes a while; when none comes, or there is no lot, a slip over the page says it.
    /// Once the first try has solved the lot, SHARE stands before that plate and sends a picture of the day, until a later try
    /// earns more stars. A player who is not in the league has no plate of it: its place on square and wide windows stays empty.
    /// </summary>
    public sealed class DailyView : PaperPage
    {
        private const float ShareIconSize = 20f;

        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly IPhoneSharing _phone;
        private readonly PaperBar _bar;

        /// <summary>The place of the league's plate, which is made anew with the ticket.</summary>
        private readonly VisualElement _league = Classed.Element(StyleNames.DailyLeague, PickingMode.Ignore);

        /// <summary>The place of the page's own plates, which are made anew with the ticket too.</summary>
        private readonly VisualElement _own = Classed.Element(StyleNames.DailyOwn, PickingMode.Ignore);
        private readonly SlipView _slip;
        private readonly PageTimer _asking;

        /// <summary>The one of them that plays the lot; None until the page shows a day.</summary>
        private Option<WordPlate> _play;

        /// <summary>The day's ticket, under the bar, made anew for each page.</summary>
        private Option<DayTicket> _ticket;
        private Option<AppScreen.Daily> _shown;

        /// <param name="phone">Where the picture of a solved day goes when it is shared.</param>
        public DailyView(Navigator navigator, Ink ink, Action screenChanged, IPhoneSharing phone)
            : base(ink, StyleNames.Daily)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            _phone = phone;
            _bar = new PaperBar(Leave);
            Column.Add(_bar);
            Column.Add(Classed.Box(StyleNames.DailyPlates, _league, _own));

            _slip = new SlipView(ink, PressSlip);
            _asking = PageTimer.ForTheAskingWord(this);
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

        internal override void Back()
        {
            if (!_slip.Back())
            {
                _bar.Back();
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
                SetPlates(picture);
            }

            SetLeague(picture.League);
            SayWhetherItIsAsking(picture);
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
            EnableInClassList(StyleNames.DailyStreakOff, picture.Days is DailyDaysPicture.Totals);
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
        /// Makes the day's plates: the one that plays the lot, high, but lower on a phone or a tall window once the first try
        /// has ended. It is the page's red plate while the lot is still to be solved. After a win at the first try that is
        /// SHARE, and the one beside it, which plays the lot again, is dark.
        /// </summary>
        private void SetPlates(DailyPicture picture)
        {
            bool isLow = picture.Everyone.HasValue && Window.Ticket is TicketForm.Phone or TicketForm.Split or TicketForm.Tall;
            _own.Clear();
            if (picture.Shared.TryGet(out SharedDayPicture? day))
            {
                _own.Add(PlateToShare(picture.SharePlate, day, isLow));
                SetPlay(PlateToPlayAgain(isLow));
                return;
            }

            WordPlate play = isLow ? WordPlate.LowToPlay(Play) : WordPlate.HighToPlay(Play);
            play.SetTone(PlateTone.Accent);
            SetPlay(play);
        }

        private void SetPlay(WordPlate play)
        {
            _own.Add(play);
            _play = Option.Some(play);
        }

        private WordPlate PlateToShare(string word, SharedDayPicture day, bool isLow)
        {
            Action share = () => _phone.Share(word, new SharedDayCard(Ink, day));
            WordPlate plate = isLow ? WordPlate.Low(share) : WordPlate.High(share);
            plate.SetTone(PlateTone.Accent);
            plate.SetIcon(Icon.Share, ShareIconSize);
            plate.Word = word;
            plate.AddToClassList(StyleNames.DailyShare);

            return plate;
        }

        private WordPlate PlateToPlayAgain(bool isLow)
        {
            WordPlate plate = isLow ? WordPlate.Low(Play) : WordPlate.High(Play);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.DailyAgain);

            return plate;
        }

        /// <summary>While the server is asked for the lot, the plate that plays it stays down, and says so after a while.</summary>
        private void SayWhetherItIsAsking(DailyPicture picture)
        {
            _asking.Stop();
            if (!_play.TryGet(out WordPlate? play))
            {
                return;
            }

            play.Word = picture.Plate;
            play.EnableInClassList(StyleNames.PlateAsking, picture.IsAsking);
            if (picture.IsAsking)
            {
                _asking.SayLater(() => play.Word = picture.AskingPlate);
            }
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
