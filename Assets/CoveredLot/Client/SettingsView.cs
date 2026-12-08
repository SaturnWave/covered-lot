using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The settings (P12 item 11), which the design does not draw: built from the rules' bar, the levels' heading and the
    /// design's plates (Q128), and plain until the user designs them. Back and "SETTINGS" on top, then each of the three
    /// settings the design gives (U18) under its heading: Slide by, Drag or Tap; Motion speed, Slower and Faster with the
    /// speed between them in percent, a step faded where the speed can go no further; and Reduce motion, Off or On. A
    /// picked choice is cream with a tick, as a marked colour of the mark sheet is, the other dark. A press changes the
    /// setting at once: the navigator keeps it in the save (Q169), and the host applies it. A press that changes nothing,
    /// on the picked choice or on a faded step, keeps nothing. Back returns to the screen the settings were opened from, as
    /// it was.
    /// </summary>
    public sealed class SettingsView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly Action _changed;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly Choice _drag;
        private readonly Choice _tap;
        private readonly Step _slower;
        private readonly Label _speed = Classed.Label(StyleNames.SettingValue, PickingMode.Ignore);
        private readonly Step _faster;
        private readonly Choice _fullMotion;
        private readonly Choice _reducedMotion;

        /// <param name="navigator">The game's screen flow, which keeps the player's settings.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="back">Closes the settings.</param>
        /// <param name="changed">Applies the settings the navigator keeps, after each change.</param>
        public SettingsView(Navigator navigator, Ink ink, Action back, Action changed)
        {
            _navigator = navigator;
            _ink = ink;
            _changed = changed;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Settings);
            pickingMode = PickingMode.Ignore;
            VisualElement bar = Classed.Element(StyleNames.RulesBar, PickingMode.Ignore);
            var backButton = new PlateButton(chamfer: 6, depth: 5, back);
            backButton.SetTone(PlateTone.Dark);
            backButton.AddToClassList(StyleNames.Press4);
            backButton.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            bar.Add(backButton);
            Label title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);
            title.text = Copy.Caps(Copy.SettingsHeading);
            bar.Add(title);
            _column.Add(bar);
            _drag = new Choice(Copy.SlideByDrag, () => Change(Current.WithSlideBy(SlideBy.Drag)));
            _tap = new Choice(Copy.SlideByTap, () => Change(Current.WithSlideBy(SlideBy.Tap)));
            AddSetting(Copy.SlideByHeading, _drag, _tap);
            _slower = new Step(Copy.Slower, _backdrop, () => Change(Current.WithSpeed(Current.Speed.Slower())));
            _faster = new Step(Copy.Faster, _backdrop, () => Change(Current.WithSpeed(Current.Speed.Faster())));
            AddSetting(Copy.MotionSpeedHeading, _slower, _speed, _faster);
            _fullMotion = new Choice(Copy.ReduceMotionOff, () => Change(Current.WithMotion(Motion.Full)));
            _reducedMotion = new Choice(Copy.ReduceMotionOn, () => Change(Current.WithMotion(Motion.Reduced)));
            AddSetting(Copy.ReduceMotionHeading, _fullMotion, _reducedMotion);
            Add(_backdrop);
            Add(_column);
        }

        private PlaySettings Current => _navigator.Settings;

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>Shows the settings the navigator keeps.</summary>
        public void Show()
        {
            PlaySettings settings = Current;
            _drag.Paint(settings.SlideBy == SlideBy.Drag);
            _tap.Paint(settings.SlideBy == SlideBy.Tap);
            _slower.Paint(!settings.Speed.IsSlowest);
            _speed.text = Copy.SpeedText(settings.Speed);
            _faster.Paint(!settings.Speed.IsFastest);
            _fullMotion.Paint(settings.Motion == Motion.Full);
            _reducedMotion.Paint(settings.Motion == Motion.Reduced);
        }

        /// <summary>A setting: its heading, then the row of its parts.</summary>
        private void AddSetting(string heading, params VisualElement[] parts)
        {
            Label head = Classed.Label(StyleNames.SettingHead, PickingMode.Ignore);
            head.text = Copy.Caps(heading);
            VisualElement row = Classed.Element(StyleNames.SettingRow, PickingMode.Ignore);
            foreach (VisualElement part in parts)
            {
                row.Add(part);
            }

            _column.Add(head);
            _column.Add(row);
        }

        /// <summary>A press: settings other than the kept ones are kept, shown and applied.</summary>
        private void Change(PlaySettings settings)
        {
            if (settings.Equals(Current))
            {
                return;
            }

            _navigator.ChangeSettings(settings);
            Show();
            _changed();
        }

        /// <summary>A choice of a setting: its words, cream with a tick while it is picked, as a marked colour of the mark sheet is, and dark otherwise.</summary>
        private sealed class Choice : PlateButton
        {
            private readonly IconFigure _tick = new(Icon.Check, 13f, 3.4f, IconStroke.Square);

            public Choice(string words, Action clicked)
                : base(chamfer: 7, depth: 5, clicked)
            {
                AddToClassList(StyleNames.SettingChoice);
                AddToClassList(StyleNames.Press4);
                Label label = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
                label.text = Copy.Caps(words);
                Face.Add(label);
                _tick.style.marginLeft = 6f;
                Face.Add(_tick);
            }

            public void Paint(bool picked)
            {
                SetTone(picked ? PlateTone.On : PlateTone.Dark);
                _tick.style.display = picked ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>A step of the motion speed: its words on a dark plate, faded as one layer where the speed can go no further.</summary>
        private sealed class Step : PlateButton
        {
            public Step(string words, Backdrop backdrop, Action clicked)
                : base(chamfer: 7, depth: 5, clicked)
            {
                SetTone(PlateTone.Dark);
                AddToClassList(StyleNames.SettingChoice);
                AddToClassList(StyleNames.Press4);
                Label label = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
                label.text = Copy.Caps(words);
                Face.Add(label);

                // The veil adds itself to the plate, as its last child.
                _ = new Veil(backdrop, this);
            }

            public void Paint(bool possible) => EnableInClassList(StyleNames.Faded, !possible);
        }
    }
}
