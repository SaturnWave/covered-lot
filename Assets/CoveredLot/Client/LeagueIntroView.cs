using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// How the league works, told once, with the choice to be in it or to stay out (Q190, Q199;
    /// docs/design-q198/pick/league.html, "intro"): a ticket as large as the window with the six tags hanging on it to be
    /// won, and the two plates under it. On a square or a wide window the ticket lies across, its words and the wider bands'
    /// tags on the left and the three places' on the right. It has no plate but the two answers; Android's Back leaves it
    /// without one, and it is told another time.
    /// </summary>
    public sealed class LeagueIntroView : PaperPage
    {
        /// <summary>The first of the wider bands' tags among the six; those before it are the three places'.</summary>
        private const int FirstBand = 3;

        private readonly Action _join;
        private readonly Action _stayOut;
        private readonly Action _leave;
        private bool _isPrinted;

        public LeagueIntroView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.LeagueIntro)
        {
            _join = () =>
            {
                navigator.JoinLeague();
                screenChanged();
            };
            _stayOut = () =>
            {
                navigator.StayOutOfLeague();
                screenChanged();
            };
            _leave = () =>
            {
                navigator.LeaveLeague();
                screenChanged();
            };
        }

        /// <summary>Whether the ticket lies across the window, a stub for the three places beside its words.</summary>
        private bool LiesAcross => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>Shows the page, which always says the same.</summary>
        public void Show()
        {
            if (!_isPrinted)
            {
                Print(LeagueIntroPicture.Instance);
            }
        }

        internal override void Back() => _leave();

        protected override void Reprint()
        {
            if (_isPrinted)
            {
                Print(LeagueIntroPicture.Instance);
            }
        }

        private void Print(LeagueIntroPicture intro)
        {
            _isPrinted = true;
            Column.Clear();
            Column.Add(PaperOf(intro));
            Column.Add(PlatesOf(intro));
            Column.Add(PaperText.Print(StyleNames.IntroFoot, intro.Foot));
        }

        private TicketPaper PaperOf(LeagueIntroPicture intro)
        {
            VisualElement title = Classed.Element(StyleNames.IntroTitle, PickingMode.Ignore);
            foreach (string line in LeagueIntroPicture.TitleOn(Window.Ticket))
            {
                title.Add(PaperText.Fitted(StyleNames.IntroLine, line));
            }

            VisualElement what = Classed.Box(
                StyleNames.IntroWhat,
                title,
                PaperText.Sentence(StyleNames.IntroWeek, intro.InAWeek),
                LeaguePrint.HowPointsCome(intro.Points));
            VisualElement rewards = Classed.Box(
                StyleNames.IntroRewards,
                PaperText.Sentence(StyleNames.IntroSentence, intro.Rewards),
                RackOf(intro, LiesAcross ? BandsBesideTheStub() : AllUnderTheWords()));
            var paper = new TicketPaper(Ink, PaperCut.Large, StyleNames.IntroPaper) { NotchesInside = false };
            paper.Add(Classed.Box(StyleNames.IntroFront, what, rewards));
            if (!LiesAcross)
            {
                paper.MakeOf(what, rewards);
                return paper;
            }

            VisualElement stub = Classed.Box(StyleNames.IntroStub, RackOf(intro, PlacesOnTheStub()));
            paper.Add(stub);
            paper.MakeOf(what, rewards, stub);
            return paper;
        }

        private VisualElement PlatesOf(LeagueIntroPicture intro)
        {
            WordPlate join = WordPlate.High(_join);
            join.SetTone(PlateTone.Accent);
            join.Word = intro.InPlate;
            WordPlate stayOut = LiesAcross ? WordPlate.High(_stayOut) : WordPlate.Lesser(_stayOut);
            stayOut.SetTone(PlateTone.Dark);
            stayOut.AddToClassList(StyleNames.IntroOut);
            stayOut.Word = intro.OutPlate;
            return Classed.Box(StyleNames.IntroPlates, join, stayOut);
        }

        /// <summary>The tags that hang in one of the ticket's rooms, each from a hole that lies so far from the room's middle.</summary>
        private VisualElement RackOf(LeagueIntroPicture intro, ReadOnlyArray<Hung> tags)
        {
            VisualElement middle = Classed.Element(StyleNames.IntroMiddle, PickingMode.Ignore);
            foreach (Hung hung in tags)
            {
                var tag = new HangingTag(Ink, intro.Tags[hung.Tag], TagBehind.Paper, hung.Width, cord: 78f, hung.Turn);
                tag.HangFrom(hung.Hole);
                middle.Add(tag);
            }

            return Classed.Box(StyleNames.IntroRoom, middle);
        }

        /// <summary>All six on a phone or a tall window: the three places in a row over the bands, the 1ST the largest and highest.</summary>
        private ReadOnlyArray<Hung> AllUnderTheWords() => Window.Ticket switch
        {
            TicketForm.Phone => ReadOnlyArray.Of(
                new Hung(1, -109f, -140.7f, 84f, 3f),
                new Hung(0, -1f, -150.7f, 108f, 2f),
                new Hung(2, 106f, -140.7f, 84f, -3f),
                new Hung(FirstBand, -109f, 1.3f, 82f, 2f),
                new Hung(FirstBand + 1, -1f, 23.3f, 82f, -2f),
                new Hung(FirstBand + 2, 106f, 1.3f, 82f, -2f)),
            TicketForm.Split => ReadOnlyArray.Of(
                new Hung(1, -120f, -135.4f, 92f, 3f),
                new Hung(0, 0f, -145.4f, 110f, 2f),
                new Hung(2, 118f, -135.4f, 92f, -3f),
                new Hung(FirstBand, -120f, 14.6f, 80f, 2f),
                new Hung(FirstBand + 1, 0f, 32.6f, 80f, -2f),
                new Hung(FirstBand + 2, 118f, 14.6f, 80f, -2f)),
            TicketForm.Tall => ReadOnlyArray.Of(
                new Hung(1, -154f, -148.7f, 104f, 3f),
                new Hung(0, 0f, -160.7f, 128f, 2f),
                new Hung(2, 154f, -148.7f, 104f, -3f),
                new Hung(FirstBand, -150f, 23.3f, 84f, 2f),
                new Hung(FirstBand + 1, 0f, 46.3f, 84f, -2f),
                new Hung(FirstBand + 2, 150f, 23.3f, 84f, -2f)),
            _ => throw new InvalidOperationException("The six tags hang together only where the ticket stands upright."),
        };

        /// <summary>The wider bands' three where the ticket lies across.</summary>
        private ReadOnlyArray<Hung> BandsBesideTheStub() => Window.Ticket == TicketForm.Wide ? ReadOnlyArray.Of(
                new Hung(FirstBand, -125f, -93.2f, 112f, 2f),
                new Hung(FirstBand + 1, 1f, -85.2f, 112f, -2f),
                new Hung(FirstBand + 2, 127f, -93.2f, 112f, -2f))
            : Window.FoldsAcrossTheMiddle ? ReadOnlyArray.Of(
                new Hung(FirstBand, -119f, -87.7f, 102f, 2f),
                new Hung(FirstBand + 1, -4f, -79.7f, 102f, -2f),
                new Hung(FirstBand + 2, 111f, -87.7f, 102f, -2f))
            : ReadOnlyArray.Of(
                new Hung(FirstBand, -109f, -84.3f, 96f, 2f),
                new Hung(FirstBand + 1, -1f, -76.3f, 96f, -2f),
                new Hung(FirstBand + 2, 107f, -84.3f, 96f, -2f));

        /// <summary>The three places on the stub: side by side on a wide window, and the 1ST over the other two on a square one.</summary>
        private ReadOnlyArray<Hung> PlacesOnTheStub() => Window.Ticket == TicketForm.Wide ? ReadOnlyArray.Of(
                new Hung(1, -284f, -142.5f, 206f, 2f),
                new Hung(0, 0f, -216.5f, 300f, 2f),
                new Hung(2, 284f, -142.5f, 206f, -2f))
            : Window.FoldsAcrossTheMiddle ? ReadOnlyArray.Of(
                new Hung(0, 0f, -260.5f, 212f, 2f),
                new Hung(1, -104f, 49.5f, 152f, 2f),
                new Hung(2, 104f, 49.5f, 152f, -2f))
            : ReadOnlyArray.Of(
                new Hung(0, 0f, -260.5f, 206f, 2f),
                new Hung(1, -94f, 47.5f, 146f, 2f),
                new Hung(2, 94f, 47.5f, 146f, -2f));

        /// <summary>One of the league's six tags in its place on the ticket.</summary>
        private readonly struct Hung
        {
            /// <param name="tag">Which of the six, from the best.</param>
            /// <param name="x">How far to the right of its room's middle its hole lies.</param>
            /// <param name="y">How far under the room's middle.</param>
            /// <param name="width">Its width, in units.</param>
            /// <param name="turn">How far it swings, in degrees clockwise.</param>
            public Hung(int tag, float x, float y, float width, float turn)
            {
                Tag = tag;
                Hole = new Vector2(x, y);
                Width = width;
                Turn = turn;
            }

            public int Tag { get; }

            public Vector2 Hole { get; }

            public float Width { get; }

            public float Turn { get; }
        }
    }
}
