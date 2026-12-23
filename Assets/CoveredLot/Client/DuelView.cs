using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A page of the duels (Q191 to Q197, Q199): the bar, whose way back leaves it, the page's own print under it, and the slip
    /// that lies over it while the page has something to say. It shows one kind of the navigator's screens, and prints anew
    /// only what a newer one of them changes.
    /// </summary>
    /// <typeparam name="TScreen">The kind of screen the page shows.</typeparam>
    public abstract class DuelView<TScreen> : PaperPage
        where TScreen : AppScreen
    {
        private readonly Action _screenChanged;
        private readonly PaperBar _bar;
        private readonly SlipView _slip;
        private readonly PageTimer _asking;
        private Option<TScreen> _shown;

        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="screenChanged">Tells the screens that a press may have changed the navigator's screen.</param>
        /// <param name="className">The page's own class, under which the sheet lays it out.</param>
        /// <param name="light">Where the light on the ground falls (<see cref="PaperPage"/>).</param>
        protected DuelView(Navigator navigator, Ink ink, Action screenChanged, string className, Drawing.Light light = Drawing.Light.High)
            : base(ink, className, light)
        {
            Navigator = navigator;
            _screenChanged = screenChanged;
            _bar = new PaperBar(() => Do(navigator.LeaveDuels));
            _slip = new SlipView(ink, act => Do(() => Press(act)));
            _asking = PageTimer.ForTheAskingWord(this);
            AddToClassList(StyleNames.DuelPage);

            // A page may scroll away under the bar, which takes the presses there: the sheet lays the later one on top.
            Column.Add(Body);
            Column.Add(_bar);
            Add(_slip);
        }

        protected Navigator Navigator { get; }

        /// <summary>The room under the bar, which holds the page's print.</summary>
        protected VisualElement Body { get; } = Classed.Element(StyleNames.DuelBody, PickingMode.Ignore);

        /// <summary>Shows the page as the navigator's screen has it now.</summary>
        public void Show(TScreen screen)
        {
            Option<TScreen> before = _shown;
            _shown = Option.Some(screen);
            if (!before.TryGet(out TScreen? shown))
            {
                Open();
                Print(screen);
            }
            else if (ReferenceEquals(shown, screen))
            {
                return;
            }
            else if (!IsPrintedAlike(shown, screen))
            {
                Print(screen);
            }

            Update(screen);
        }

        /// <summary>Another screen shows, and the page says nothing more. Told again while it is already left, it does nothing.</summary>
        public void Leave()
        {
            if (!_shown.HasValue)
            {
                return;
            }

            _shown = Option.None<TScreen>();
            _asking.Stop();
            Close();
        }

        protected sealed override void Reprint()
        {
            _slip.Shape(Window);
            Fit();
            if (_shown.TryGet(out TScreen? shown))
            {
                Print(shown);
                Update(shown);
            }
        }

        /// <summary>The player comes to the page from another screen; it is printed next.</summary>
        protected virtual void Open()
        {
        }

        /// <summary>The player has left the page: what moves on it stops. On most pages nothing does.</summary>
        protected virtual void Close()
        {
        }

        /// <summary>Fits what the page keeps from one print to the next to the window; most pages keep nothing.</summary>
        protected virtual void Fit()
        {
        }

        /// <summary>Whether what <see cref="Print"/> prints is the same for both screens, so that only <see cref="Update"/> is needed.</summary>
        protected abstract bool IsPrintedAlike(TScreen before, TScreen now);

        /// <summary>Prints the page for the window, as this screen has it.</summary>
        protected abstract void Print(TScreen screen);

        /// <summary>Brings what changes while the page stays printed up to this screen: its plates' words, and its slip.</summary>
        protected abstract void Update(TScreen screen);

        /// <summary>
        /// Does what the slip's plate says: asks the server once more, goes to a friend's code, or puts the slip away. A page
        /// whose slip has other plates, or means another thing by these, does that itself.
        /// </summary>
        protected virtual void Press(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Navigator.StartDuel();
                    break;
                case SlipAct.EnterCode:
                    Navigator.EnterFriendCode();
                    break;
                case SlipAct.Back:
                    Navigator.CloseDuelNotice();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The page's slip has no such plate.");
            }
        }

        protected void SetTitle(string title) => _bar.Title = title;

        /// <summary>Puts this at the bar's end, after the page's name.</summary>
        protected void AddToTheBar(VisualElement corner) => _bar.Add(corner);

        protected void ShowSlip(Option<SlipPicture> slip) => _slip.Show(slip);

        /// <summary>
        /// Shows whether the server is being asked for what the plate asks: the plate then stays down, and says so once the
        /// answer takes a while.
        /// </summary>
        /// <param name="print">Prints a word on the plate.</param>
        /// <param name="moment">The word that says so.</param>
        protected void HoldWhileAsking(PlateButton plate, Action<string> print, bool isAsking, string moment)
        {
            plate.EnableInClassList(StyleNames.PlateAsking, isAsking);
            _asking.Stop();
            if (isAsking)
            {
                _asking.SayLater(() => print(moment));
            }
        }

        /// <summary>Says that the server is being asked, once its answer takes a while: where no plate says it.</summary>
        protected void SayOnceItTakesAWhile(Action say) => _asking.SayLater(say);

        /// <summary>Does a step of the flow, and tells the screens that it may have changed.</summary>
        protected void Do(Action step)
        {
            step();
            _screenChanged();
        }
    }
}
