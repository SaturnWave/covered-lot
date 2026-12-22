using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The home's strip of level cells (Q180), which slides under a finger (Q181): sideways a cell at a time on a phone or a
    /// tall window, up and down a row at a time on a square or a wide one. It follows the finger once the finger has moved
    /// past the slop along it, gives as a band does past either end, and once let go settles on a whole step, further on
    /// after a flick; a touch while it settles holds it where it is. It opens where <see cref="LevelStrip"/> says, the next
    /// level's cell in view, whenever the home is shown or laid out again. A cell shows its level's number over the stars
    /// its wins earned, or over a lock for a level not reached. A press reaches only a cell that plays its level
    /// (<see cref="AppScreen.Home.Plays"/>): the next level's, the cream one, as PLAY does, and on the owner's home a
    /// passed level's too; and only while the strip stands still, so a slide that starts on a cell plays nothing.
    /// </summary>
    public sealed class LevelStripView : VisualElement
    {
        /// <summary>The room between two cells, across and down.</summary>
        private const float Gap = 10f;

        /// <summary>How far a finger moves before the strip follows it: the touch slop.</summary>
        private const float Slop = 8f;

        /// <summary>How far back the finger's speed at release is measured, in milliseconds of the device's time.</summary>
        private const float SpeedSpan = 80f;

        /// <summary>The most finger samples kept: the newest, a few frames' worth.</summary>
        private const int MostSamples = 16;

        /// <summary>How far a flick carries the strip on: the finger's speed at release, kept up for this many milliseconds.</summary>
        private const float FlickReach = 200f;

        /// <summary>The settle's shortest and longest time, in milliseconds as designed.</summary>
        private const float ShortestSettle = 160f;

        private const float LongestSettle = 600f;

        /// <summary>The band's stiffness past either end, UIScrollView's.</summary>
        private const float BandStiffness = 0.55f;

        /// <summary>The settle's ease-out, the quadratic one: it starts at twice its mean speed and slows to a stop.</summary>
        private static readonly Curve SettleCurve = Curve.Bezier(0.5f, 1f, 0.89f, 1f);

        /// <summary>The most cells a layout's strip lays out: the wide window's.</summary>
        private static readonly int MostSlots = LevelStrip.Of(ScreenLayout.Wide).Slots;

        private readonly MotionClock _clock;
        private readonly Action<LevelNumber> _play;
        private readonly VisualElement _track = Classed.Element(StyleNames.LevelTrack, PickingMode.Ignore);
        private readonly List<LevelCellButton> _slots = new();

        /// <summary>Whether each slot holds a level at the step painted: the slots past the pack's last level hold none.</summary>
        private readonly bool[] _filled;
        private readonly List<FingerSample> _samples = new();
        private LevelStrip _strip = LevelStrip.Of(ScreenLayout.Column);
        private StripLevels _levels;
        private Option<AppScreen.Home> _home = Option.None<AppScreen.Home>();

        /// <summary>How far the strip has slid, in steps; below 0 or past the last step while the band gives.</summary>
        private float _position;
        private int _paintedStep = -1;
        private Motion _motion = Motion.Resting;

        /// <summary>The finger the strip follows, from its press to its release.</summary>
        private int _pointer = PointerId.invalidPointerId;

        /// <summary>Whether the strip holds the finger's pointer, so that it alone hears it.</summary>
        private bool _holdsPointer;

        /// <summary>Where the finger pressed, along the strip and across it, in the window's units; along, moved on by the slop once it slides.</summary>
        private float _pressedAlong;
        private float _pressedAcross;
        private float _pressedPosition;

        /// <summary>Counts the settles started: a settle's tween steps the strip only while it is the last one started.</summary>
        private int _settles;

        /// <summary>The window's width the slots were placed for; none before the first layout.</summary>
        private float _placedWidth = -1f;

        /// <param name="clock">The home's clock: it runs the strip's settle and times the finger's speed.</param>
        /// <param name="play">Plays a level, as PLAY plays the next one: a press on a cell that plays its level.</param>
        public LevelStripView(MotionClock clock, Action<LevelNumber> play)
        {
            _clock = clock;
            _play = play;
            _levels = _strip.Over(0);
            _filled = new bool[MostSlots];
            AddToClassList(StyleNames.LevelWindow);
            pickingMode = PickingMode.Position;
            Add(_track);
            for (int slot = 0; slot < MostSlots; slot++)
            {
                int pressed = slot;
                var cell = new LevelCellButton(() => PlayCell(pressed));
                // A cell that plays holds the pointer it is pressed by, so its finger's moves and release go to it alone.
                cell.RegisterCallback<PointerMoveEvent>(moved => FollowHeld(cell, moved.pointerId, moved.position), TrickleDown.TrickleDown);
                cell.RegisterCallback<PointerUpEvent>(up => LetGoHeld(cell, up.pointerId, up.position), TrickleDown.TrickleDown);
                cell.RegisterCallback<PointerCancelEvent>(cancelled => CancelHeld(cell, cancelled.pointerId), TrickleDown.TrickleDown);
                _slots.Add(cell);
                _track.Add(cell);
            }

            RegisterCallback<PointerDownEvent>(Press, TrickleDown.TrickleDown);
            RegisterCallback<PointerMoveEvent>(moved => FollowHeld(this, moved.pointerId, moved.position), TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(up => LetGoHeld(this, up.pointerId, up.position), TrickleDown.TrickleDown);
            RegisterCallback<PointerCancelEvent>(cancelled => CancelHeld(this, cancelled.pointerId), TrickleDown.TrickleDown);
            RegisterCallback<PointerCaptureOutEvent>(LoseHold);
            RegisterCallback<GeometryChangedEvent>(_ => PlaceSlots());
        }

        /// <summary>What the strip is doing. Closed set.</summary>
        private enum Motion
        {
            /// <summary>Still on a whole step: the cells that play their levels take a press.</summary>
            Resting,

            /// <summary>A finger is down and has not moved past the slop: its press on a cell that plays may still play its level.</summary>
            Pressed,

            /// <summary>A finger slides the strip.</summary>
            Sliding,

            /// <summary>Let go, the strip settles on a whole step.</summary>
            Settling,
        }

        /// <summary>A cell's height in the strip laid out.</summary>
        private float CellHeight => _strip.CellHeight.Value;

        /// <summary>How far one step moves the strip: a cell and its gap sideways, a row and its gap up and down; 0 before the window is laid out.</summary>
        private float Pitch => _strip.Slide switch
        {
            StripSlide.Sideways => _placedWidth > 0f ? (_placedWidth + Gap) / LevelStrip.RowLength : 0f,
            StripSlide.UpAndDown => CellHeight + Gap,
            _ => throw new ArgumentOutOfRangeException(nameof(_strip), _strip.Slide, "A strip slides one of two ways."),
        };

        /// <summary>The window's height for its rows.</summary>
        private float RowsHeight => (_strip.Rows * CellHeight) + ((_strip.Rows - 1) * Gap);

        /// <summary>Lays the strip out for a layout: its rows, its way of sliding, and where it opens for the home shown.</summary>
        public void Lay(LevelStrip strip)
        {
            Halt();
            _strip = strip;
            style.height = RowsHeight;
            _placedWidth = -1f;
            PlaceSlots();
            Reopen();
        }

        /// <summary>Shows the home's levels, the strip opening with the next level's cell in view.</summary>
        public void Show(AppScreen.Home home)
        {
            Halt();
            _home = Option.Some(home);
            Reopen();
        }

        /// <summary>Stops the strip where it is, as the home is left: a finger on it and its settle no longer move it.</summary>
        public void Stop() => Halt();

        private void Halt()
        {
            _settles++;
            _motion = Motion.Resting;
            Unhold();
            _samples.Clear();
        }

        /// <summary>Paints the levels of the home shown at the step the strip opens at, or no level before the first home.</summary>
        private void Reopen()
        {
            _paintedStep = -1;
            if (!_home.TryGet(out AppScreen.Home? home))
            {
                _levels = _strip.Over(0);
                MoveTo(0f);
                return;
            }

            _levels = _strip.Over(home.Levels);
            MoveTo(_levels.StartFor(home.Next).Value);
            TakePresses(true);
        }

        /// <summary>
        /// Places the cells for the window's width: sideways in one row, each slot a cell further on; up and down four to a
        /// row, each slot's row under the last. The slots past those shown sit outside the window, which clips them.
        /// </summary>
        private void PlaceSlots()
        {
            float width = layout.width;
            if (!(width > 0f) || Mathf.Approximately(width, _placedWidth))
            {
                return;
            }

            _placedWidth = width;
            float cellWidth = (width - ((LevelStrip.RowLength - 1) * Gap)) / LevelStrip.RowLength;
            bool sideways = _strip.Slide == StripSlide.Sideways;
            for (int slot = 0; slot < _strip.Slots; slot++)
            {
                int column = sideways ? slot : slot % LevelStrip.RowLength;
                int row = sideways ? 0 : slot / LevelStrip.RowLength;
                LevelCellButton cell = _slots[slot];
                cell.style.left = column * (cellWidth + Gap);
                cell.style.top = row * (CellHeight + Gap);
                cell.style.width = cellWidth;
                cell.style.height = CellHeight;
            }

            Place();
        }

        // ----- The finger -----

        private void Press(PointerDownEvent down)
        {
            bool fingerDown = _motion is Motion.Pressed or Motion.Sliding;
            if (!(Pitch > 0f) || (fingerDown && down.pointerId != _pointer))
            {
                return;
            }

            bool caught = _motion == Motion.Settling;
            _settles++;
            Unhold();
            _pointer = down.pointerId;
            Vector2 pressed = this.WorldToLocal(down.position);
            _pressedAlong = Along(pressed);
            _pressedAcross = Across(pressed);
            _pressedPosition = Unbanded(_position);
            if (caught)
            {
                // The touch stops the settle where it is, and the finger slides the strip on from there.
                StartSliding();
                Record(0f);
                return;
            }

            _motion = Motion.Pressed;
            _samples.Clear();
            if (down.target == this)
            {
                // A press between the cells, or on one that takes none: the window hears the finger from here on.
                Hold();
            }
        }

        /// <summary>A move of the finger the strip follows, heard where the pointer is held: by the cell pressed or by the window.</summary>
        private void FollowHeld(VisualElement hearer, int pointer, Vector2 position)
        {
            if (Hears(hearer, pointer))
            {
                Follow(pointer, position);
            }
        }

        private void LetGoHeld(VisualElement hearer, int pointer, Vector2 position)
        {
            if (Hears(hearer, pointer))
            {
                LetGo(pointer, position);
            }
        }

        private void CancelHeld(VisualElement hearer, int pointer)
        {
            if (Hears(hearer, pointer))
            {
                Cancel(pointer);
            }
        }

        /// <summary>
        /// Whether this element hears the pointer's event for the strip: the cell that holds the pointer, or the window when no
        /// cell does. A held pointer's events go to its holder, and may pass the window on their way, so each is heard once.
        /// </summary>
        private bool Hears(VisualElement hearer, int pointer)
        {
            if (hearer != this)
            {
                return hearer.HasPointerCapture(pointer);
            }

            foreach (LevelCellButton cell in _slots)
            {
                if (cell.HasPointerCapture(pointer))
                {
                    return false;
                }
            }

            return true;
        }

        private void Follow(int pointer, Vector2 position)
        {
            if (pointer != _pointer || _motion is not (Motion.Pressed or Motion.Sliding))
            {
                return;
            }

            Vector2 local = this.WorldToLocal(position);
            float along = Along(local) - _pressedAlong;
            if (_motion == Motion.Pressed)
            {
                float across = Across(local) - _pressedAcross;
                if (Mathf.Abs(along) < Slop && Mathf.Abs(across) < Slop)
                {
                    return;
                }

                if (Mathf.Abs(across) > Mathf.Abs(along))
                {
                    // The finger goes across the strip, not along it: no slide, and a press on a cell that plays stays one.
                    _motion = Motion.Resting;
                    Unhold();
                    return;
                }

                // The strip starts from where the finger left the slop, so it follows without a jump.
                float slop = Mathf.Sign(along) * Slop;
                _pressedAlong += slop;
                along -= slop;
                StartSliding();
            }

            Record(along);
            MoveTo(Banded(_pressedPosition - (along / Pitch)));
        }

        /// <summary>
        /// Starts a slide: the window holds the pointer, which takes it from the cell pressed if that held it, so the cell's
        /// press ends without playing; no cell takes a press until the strip rests again. The finger's speed is measured from
        /// the samples taken from here on.
        /// </summary>
        private void StartSliding()
        {
            _motion = Motion.Sliding;
            _samples.Clear();
            Hold();
            TakePresses(false);
            Place();
        }

        private void LetGo(int pointer, Vector2 position)
        {
            if (pointer != _pointer)
            {
                return;
            }

            switch (_motion)
            {
                case Motion.Pressed:
                    // A tap: the cell pressed plays its level, if it plays one.
                    _motion = Motion.Resting;
                    Unhold();
                    break;
                case Motion.Sliding:
                    Record(Along(this.WorldToLocal(position)) - _pressedAlong);
                    Settle(FingerSpeed());
                    Unhold();
                    break;
                case Motion.Resting:
                case Motion.Settling:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_motion), _motion, "The strip has four motions.");
            }
        }

        /// <summary>The system took the finger away: a press ends, and a slide settles as if the finger had stopped.</summary>
        private void Cancel(int pointer)
        {
            if (pointer != _pointer)
            {
                return;
            }

            if (_motion == Motion.Sliding)
            {
                Settle(0f);
            }
            else if (_motion == Motion.Pressed)
            {
                _motion = Motion.Resting;
            }

            Unhold();
        }

        /// <summary>
        /// The window lost the pointer it held to something else: the strip lets the finger go where it is. A capture's loss
        /// passes the elements above the one that lost it, so a cell losing the pointer to the window, as a slide starts on
        /// it, reaches the window too, and is not the window's.
        /// </summary>
        private void LoseHold(PointerCaptureOutEvent lost)
        {
            if (lost.target != this || !_holdsPointer || lost.pointerId != _pointer)
            {
                return;
            }

            _holdsPointer = false;
            Cancel(lost.pointerId);
        }

        private void Hold()
        {
            this.CapturePointer(_pointer);
            _holdsPointer = true;
        }

        private void Unhold()
        {
            if (!_holdsPointer)
            {
                return;
            }

            _holdsPointer = false;
            this.ReleasePointer(_pointer);
        }

        private void Record(float along)
        {
            if (_samples.Count == MostSamples)
            {
                _samples.RemoveAt(0);
            }

            _samples.Add(new FingerSample(_clock.Now, along));
        }

        /// <summary>The finger's speed along the strip as it let go, in units a millisecond: over its last 80 ms, 0 if it had stopped.</summary>
        private float FingerSpeed()
        {
            if (_samples.Count < 2)
            {
                return 0f;
            }

            FingerSample last = _samples[_samples.Count - 1];
            FingerSample first = last;
            for (int index = _samples.Count - 2; index >= 0 && last.Time - _samples[index].Time <= SpeedSpan; index--)
            {
                first = _samples[index];
            }

            float time = last.Time - first.Time;
            return time > 0f ? (last.Along - first.Along) / time : 0f;
        }

        // ----- The settle -----

        /// <summary>
        /// Settles the strip on a whole step: the one nearest to where the finger's speed would carry it, never past either
        /// end. A flick's settle starts at the finger's speed; any other takes a little longer the further it goes.
        /// </summary>
        private void Settle(float fingerSpeed)
        {
            float pitch = Pitch;
            float speed = -fingerSpeed;
            int target = Mathf.Clamp(Mathf.RoundToInt(_position + (speed * FlickReach / pitch)), 0, _levels.Last.Value);
            float from = _position;
            float distance = Mathf.Abs(target - from) * pitch;
            if (distance < 0.5f)
            {
                Rest(target);
                return;
            }

            float glide = ShortestSettle + distance;
            bool towards = speed * (target - from) > 0f;
            float time = Mathf.Clamp(towards ? Mathf.Min(2f * distance / Mathf.Abs(speed), glide) : glide, ShortestSettle, LongestSettle);
            _motion = Motion.Settling;
            TakePresses(false);
            int settle = ++_settles;
            _clock.Run(time, (eased, raw) =>
            {
                if (settle != _settles)
                {
                    return;
                }

                if (raw >= 1f)
                {
                    Rest(target);
                    return;
                }

                MoveTo(from + ((target - from) * eased));
            }, SettleCurve);
        }

        private void Rest(int step)
        {
            _motion = Motion.Resting;
            MoveTo(step);
            TakePresses(true);
        }

        // ----- The cells -----

        private void MoveTo(float position)
        {
            _position = position;
            Place();
        }

        /// <summary>
        /// Shows the strip at its position: the cells of the step it has passed, the track moved on by the rest of a step. At
        /// rest the window shows its own cells; while the strip moves, the cells sliding in show too.
        /// </summary>
        private void Place()
        {
            int step = Mathf.Clamp(Mathf.FloorToInt(_position), 0, _levels.Last.Value);
            if (step != _paintedStep)
            {
                Paint(step);
            }

            float shift = (_position - step) * Pitch;
            _track.style.translate = _strip.Slide == StripSlide.Sideways ? new Translate(-shift, 0f) : new Translate(0f, -shift);
            bool moving = _motion is Motion.Sliding or Motion.Settling;
            for (int slot = 0; slot < _slots.Count; slot++)
            {
                bool shown = slot < _strip.Slots && _filled[slot] && (moving || slot < _strip.Cells);
                DisplayStyle display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (_slots[slot].style.display != display)
                {
                    _slots[slot].style.display = display;
                }
            }
        }

        /// <summary>Paints the slots with the levels from this step on; before the first home, none holds a level.</summary>
        private void Paint(int step)
        {
            _paintedStep = step;
            Array.Clear(_filled, 0, _filled.Length);
            if (!_home.TryGet(out AppScreen.Home? home))
            {
                return;
            }

            bool presses = _motion is Motion.Resting or Motion.Pressed;
            for (int slot = 0; slot < _strip.Slots; slot++)
            {
                if (_levels.At(new StripStep(step), slot).TryGet(out LevelNumber level))
                {
                    _slots[slot].Paint(home, level, presses);
                    _filled[slot] = true;
                }
            }
        }

        /// <summary>A press on the cell in this slot: plays the level painted in it, which the navigator plays only if its cell plays it.</summary>
        private void PlayCell(int slot)
        {
            if (_paintedStep >= 0 && _levels.At(new StripStep(_paintedStep), slot).TryGet(out LevelNumber level))
            {
                _play(level);
            }
        }

        private void TakePresses(bool presses)
        {
            foreach (LevelCellButton cell in _slots)
            {
                cell.TakePresses(presses);
            }
        }

        // ----- The band -----

        /// <summary>The position shown for a finger that takes the strip to this one: past either end the strip gives as a band does.</summary>
        private float Banded(float position)
        {
            float last = _levels.Last.Value;
            return position < 0f ? -Band(-position) : position > last ? last + Band(position - last) : position;
        }

        /// <summary>The position a finger takes the strip to for it to show at this one: the band's give undone.</summary>
        private float Unbanded(float position)
        {
            float last = _levels.Last.Value;
            return position < 0f ? -Unband(-position) : position > last ? last + Unband(position - last) : position;
        }

        /// <summary>
        /// How far a strip pulled this many steps past its end gives, in steps: UIScrollView's band, (1 − 1 / (over × 0.55 /
        /// length + 1)) × length, which never reaches the window's own length.
        /// </summary>
        private float Band(float over)
        {
            float length = WindowSteps();
            return (1f - (1f / ((over * BandStiffness / length) + 1f))) * length;
        }

        private float Unband(float given)
        {
            float length = WindowSteps();
            float share = Mathf.Min(given / length, 0.99f);
            return given / BandStiffness / (1f - share);
        }

        /// <summary>The window's length along the slide, in steps.</summary>
        private float WindowSteps() => (_strip.Slide == StripSlide.Sideways ? _placedWidth : RowsHeight) / Pitch;

        private float Along(Vector2 point) => _strip.Slide == StripSlide.Sideways ? point.x : point.y;

        private float Across(Vector2 point) => _strip.Slide == StripSlide.Sideways ? point.y : point.x;

        /// <summary>Where the finger was along the strip, from where it pressed, at a time of the clock in milliseconds.</summary>
        private readonly struct FingerSample
        {
            public FingerSample(float time, float along)
            {
                Time = time;
                Along = along;
            }

            public float Time { get; }

            public float Along { get; }
        }

        /// <summary>
        /// A level cell: the level's number over its stars, or over a lock for a level not reached (Q181); cream for the next
        /// level. A press reaches it only if it plays its level (<see cref="AppScreen.Home.Plays"/>).
        /// </summary>
        private sealed class LevelCellButton : PlateButton
        {
            private readonly Label _number = Classed.Label(StyleNames.CellNumber, PickingMode.Ignore);
            private readonly VisualElement _starsRow = Classed.Element(StyleNames.CellStars, PickingMode.Ignore);
            private readonly StarFigure[] _stars = { new(11f, 2.4f, LineJoin.Miter), new(11f, 2.4f, LineJoin.Miter), new(11f, 2.4f, LineJoin.Miter) };
            private readonly IconFigure _lock = new(Icon.Lock, 13f, 2.4f, IconStroke.Round);
            private bool _plays;

            public LevelCellButton(Action open)
                : base(chamfer: 7, depth: 5, open)
            {
                AddToClassList(StyleNames.LevelCell);
                AddToClassList(StyleNames.Press4);
                Face.Add(_number);
                foreach (StarFigure star in _stars)
                {
                    _starsRow.Add(star);
                }

                Face.Add(_starsRow);
                _lock.AddToClassList(StyleNames.CellLock);
                Face.Add(_lock);
            }

            public void Paint(AppScreen.Home home, LevelNumber level, bool presses)
            {
                HomeCell kind = home.CellOf(level);
                _plays = home.Plays(level);
                _number.text = Copy.LevelNumberText(level);
                SetTone(kind == HomeCell.Next ? PlateTone.On : PlateTone.Dark);
                bool locked = kind == HomeCell.Locked;
                _starsRow.style.display = locked ? DisplayStyle.None : DisplayStyle.Flex;
                _lock.style.display = locked ? DisplayStyle.Flex : DisplayStyle.None;
                int won = home.Stars.Of(level).TryGet(out StarRating rating) ? rating switch
                {
                    StarRating.One => 1,
                    StarRating.Two => 2,
                    _ => 3,
                } : 0;
                for (int index = 0; index < _stars.Length; index++)
                {
                    _stars[index].Show(index < won);
                }

                TakePresses(presses);
            }

            /// <summary>Whether a press reaches the cell: only if it plays its level, and only while the strip lets cells take presses.</summary>
            public void TakePresses(bool presses)
            {
                pickingMode = presses && _plays ? PickingMode.Position : PickingMode.Ignore;
                Face.pickingMode = pickingMode;
            }
        }
    }
}
