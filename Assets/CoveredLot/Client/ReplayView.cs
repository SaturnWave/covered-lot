using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Sounds;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A try of a duel, watched (Q199; docs/design-q198/pick/replay.html): the play screen's lot and bays, whose pieces leave
    /// by themselves in the order they left in the try, the plate that says whose try it is, the sheet of its moves, and the
    /// plates that play it. The page keeps the time: a piece leaves every second, or every half, and the stage plays each
    /// one's way out while the next may already set off.
    /// </summary>
    public sealed class ReplayView : DuelView<AppScreen.Replay>
    {
        /// <summary>What passes before the first piece leaves, in which the lot's pieces drop in, before the next one, and before the one after a stop.</summary>
        private const float BeforeTheFirst = 1600f;
        private const float BeforeTheNext = 1000f;
        private const float AfterAStop = 200f;

        private readonly MotionClock _stageClock = new();

        /// <summary>The clock of the waits between the pieces. It is one of its own, as reduced motion, which the stage follows, cuts waits short too.</summary>
        private readonly MotionClock _paceClock = new();
        private readonly LotScene _scene;

        private Option<PrintedPage> _printed;

        /// <summary>The room the lot and the bays were laid out in, and where they stand there; None until the page is laid out after a print.</summary>
        private Option<PanelRect> _room;
        private Option<ReplayTable> _table;

        /// <summary>The try whose lot is on the stage.</summary>
        private Option<Watching> _staged;

        /// <param name="sounds">What the watched try sounds through, as it did when it was played.</param>
        public ReplayView(Navigator navigator, Ink ink, Action screenChanged, GameSounds sounds)
            : base(navigator, ink, screenChanged, StyleNames.Replay, Drawing.Light.Play)
        {
            _scene = new LotScene(ink, _stageClock, new UntouchedStage(), sounds, interactive: false);

            // The page's plates and its sheet lie over the stage, and a piece flies past under them.
            Column.Insert(0, _scene);
            Body.RegisterCallback<GeometryChangedEvent>(_ => LayTheTableOut());
            Pad(default);
        }

        /// <summary>Whether nothing moves on the page's stage.</summary>
        public bool IsIdle => _stageClock.IsIdle;

        /// <summary>The try that the page shows; None while there is none.</summary>
        private Option<Watching> Watched =>
            Navigator.Screen is AppScreen.Replay { State: ReplayState.Given given } ? Option.Some(given.Watching) : Option.None<Watching>();

        /// <summary>Steps the page's motions on by this many milliseconds.</summary>
        internal void Advance(float milliseconds)
        {
            _stageClock.Advance(milliseconds);
            _paceClock.Advance(milliseconds);
        }

        protected override ColumnPadding PaddingIn(WindowShape window, SafeInsets insets) => ColumnPadding.ForReplay(window, insets);

        protected override bool IsPrintedAlike(AppScreen.Replay before, AppScreen.Replay now) => ReferenceEquals(before.State, now.State);

        protected override void Print(AppScreen.Replay screen)
        {
            ReplayPicture page = ReplayPicture.Of(screen);
            if (_printed.TryGet(out PrintedPage? before))
            {
                before.Title.RemoveFromHierarchy();
            }

            Body.Clear();
            PrintedPage printed = PrintOf(page);
            _printed = Option.Some(printed);
            _room = Option.None<PanelRect>();
            _scene.style.display = page.Body is ReplayBodyPicture.Shown ? DisplayStyle.Flex : DisplayStyle.None;
            printed.Room.RegisterCallback<GeometryChangedEvent>(_ => LayTheTableOut());
        }

        protected override void Update(AppScreen.Replay screen)
        {
            ReplayPicture page = ReplayPicture.Of(screen);
            if (_printed.TryGet(out PrintedPage? printed) && page.Body is ReplayBodyPicture.Asking asking)
            {
                SayOnceItTakesAWhile(() => printed.Moves.AddWord(asking.Word));
            }

            ShowHowFarItHasCome();
            ShowSlip(page.Slip);
        }

        /// <summary>The page's slip is about the try that did not come: it is asked for once more, or left.</summary>
        protected override void Press(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Navigator.AskForTheReplayAgain();
                    break;
                case SlipAct.Back:
                    Navigator.LeaveDuels();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The slip over a replay has no such plate.");
            }
        }

        protected override void Close()
        {
            _paceClock.StopAll();
            _scene.StopAll();
            _staged = Option.None<Watching>();
        }

        private PrintedPage PrintOf(ReplayPicture page)
        {
            var title = new ReplayTitle(page.Title, Window);
            ReplayMoves moves = page.Body is ReplayBodyPicture.Shown shown ? ReplayMoves.Of(shown, Ink, Window) : ReplayMoves.Blank(Ink, Window);
            var plates = new ReplayPlates(
                page.Body.Fast,
                stepBack: () => WithTheTry(StepBack),
                playOrStop: () => WithTheTry(PlayOrStop),
                stepOn: () => WithTheTry(StepOn),
                changeSpeed: () => WithTheTry(ChangeSpeed));
            VisualElement foot = Classed.Box(StyleNames.ReplayFoot, moves, plates);
            if (Window.Ticket == TicketForm.Wide)
            {
                VisualElement column = Classed.Box(StyleNames.ReplaySide, title, foot);
                VisualElement table = Classed.Box(StyleNames.ReplayTable, column);
                Body.Add(table);

                return new PrintedPage(title, moves, plates, table, Option.Some(column));
            }

            VisualElement room = Classed.Element(StyleNames.ReplayTable, PickingMode.Ignore);
            AddToTheBar(title);
            Body.Add(room);
            Body.Add(foot);

            return new PrintedPage(title, moves, plates, room, Option.None<VisualElement>());
        }

        /// <summary>
        /// Stands the lot and its bays in the room that the page's print has left them, and begins to play a try that is not
        /// on the stage yet. A layout that leaves that room as it was changes nothing.
        /// </summary>
        private void LayTheTableOut()
        {
            if (!_printed.TryGet(out PrintedPage? printed) || !Watched.TryGet(out Watching? watching)
                || !StageBand.RectIn(Column, printed.Room).TryGet(out PanelRect room) || StageBand.IsWhereItWas(_room, room))
            {
                return;
            }

            ReplayTable table = ReplayTable.In(Window.Ticket, room, watching.Try.Entry.Level.Size);
            _room = Option.Some(room);
            _table = Option.Some(table);
            if (printed.Column.TryGet(out VisualElement? column))
            {
                column.style.width = table.Column.Value;
            }

            if (_staged.TryGet(out Watching? staged) && staged == watching)
            {
                _scene.Relayout(table.Lot, table.Bays);
                return;
            }

            _staged = Option.Some(watching);
            FollowTheSpeed(watching);
            PlayFrom(watching, BeforeTheFirst, intro: true);
        }

        private void WithTheTry(Action<Watching> step)
        {
            if (Watched.TryGet(out Watching? watching))
            {
                step(watching);
                ShowHowFarItHasCome();
            }
        }

        private void StepBack(Watching watching)
        {
            _paceClock.StopAll();
            watching.StepBack();
            Stage(watching, intro: false);
            _scene.DropBackIn(watching.Try.Order[watching.Step]);
        }

        private void StepOn(Watching watching)
        {
            _paceClock.StopAll();
            if (watching.StepOn().TryGet(out TapFeedback.Moved? moved))
            {
                _scene.PlayOut(moved);
            }
        }

        private void PlayOrStop(Watching watching)
        {
            bool beginsAgain = watching.IsOver;
            _paceClock.StopAll();
            watching.PlayOrStop();
            if (beginsAgain)
            {
                PlayFrom(watching, BeforeTheFirst, intro: true);
            }
            else if (watching.IsPlaying)
            {
                _paceClock.Start(Play(watching, AfterAStop));
            }
        }

        private void ChangeSpeed(Watching watching)
        {
            watching.ChangeSpeed();
            FollowTheSpeed(watching);
        }

        /// <summary>Puts the try's lot on the stage as it stands, and lets it play on from there unless it is stopped.</summary>
        private void PlayFrom(Watching watching, float first, bool intro)
        {
            Stage(watching, intro);
            if (watching.IsPlaying)
            {
                _paceClock.Start(Play(watching, first));
            }
        }

        private void Stage(Watching watching, bool intro)
        {
            if (_table.TryGet(out ReplayTable? table))
            {
                _scene.Load(watching.Session, table.Lot, table.Bays, LotStage.Replay, intro);
            }
        }

        /// <summary>Sends the pieces off one after the other, until the last has left.</summary>
        private IEnumerator<Cue> Play(Watching watching, float first)
        {
            yield return _paceClock.Wait(first);
            while (watching.PlayOn().TryGet(out TapFeedback.Moved? moved))
            {
                _scene.PlayOut(moved);
                ShowHowFarItHasCome();
                yield return _paceClock.Wait(BeforeTheNext);
            }
        }

        /// <summary>The page runs at the player's own speed (U18), or at twice that.</summary>
        private void FollowTheSpeed(Watching watching)
        {
            _stageClock.Follow(Navigator.Settings);
            _stageClock.Speed *= watching.IsFast ? 2f : 1f;
            _paceClock.Speed = _stageClock.Speed;
        }

        /// <summary>Brings the sheet and the plates up to the piece that left last.</summary>
        private void ShowHowFarItHasCome()
        {
            if (_printed.TryGet(out PrintedPage? printed) && Navigator.Screen is AppScreen.Replay screen
                && ReplayPicture.Of(screen).Body is ReplayBodyPicture.Shown replay)
            {
                printed.Moves.Show(replay.Moves);
                printed.Plates.Show(replay);
            }
        }

        /// <summary>What one print of the page holds: another window, or an answer from the server, has it printed anew.</summary>
        private sealed class PrintedPage
        {
            public PrintedPage(ReplayTitle title, ReplayMoves moves, ReplayPlates plates, VisualElement room, Option<VisualElement> column)
            {
                Title = title;
                Moves = moves;
                Plates = plates;
                Room = room;
                Column = column;
            }

            public ReplayTitle Title { get; }

            public ReplayMoves Moves { get; }

            public ReplayPlates Plates { get; }

            /// <summary>What the print leaves the lot and the bays; on a wide window, the whole page.</summary>
            public VisualElement Room { get; }

            /// <summary>A wide window's column beside the lot, which holds the title, the sheet and the plates.</summary>
            public Option<VisualElement> Column { get; }
        }
    }
}
