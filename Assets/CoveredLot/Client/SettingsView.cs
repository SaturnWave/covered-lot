using System;
using CoveredLot.Client.Account;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The settings (P12 item 11), built from the rules' bar, the levels' heading and the design's plates (Q128), as they are
    /// drawn in docs/design-q198/pick/settings.html (Q234). Back and "SETTINGS" on top, and at the bar's other end,
    /// from the first level won on, the plate that leads to the player's stats (Q101); under them a scroll holds
    /// the rest, so that a display as short as the Fold's inner screen reaches all of it while Back stays in view. Settings
    /// is the place a tester's tag and Test data share (Q170): for a tester the tag comes first, the code and the form as
    /// the home bar showed them. Then Sound and Music, each Off or On (P15 item 3), above the others, as a player looks for
    /// them in a hurry. Then each of the three settings the design gives (U18) under its heading: Slide by, Drag or Tap;
    /// Motion speed, Slower and Faster with the speed between them in percent, a step faded where the speed can go no
    /// further; and Reduce motion, Off or On. The Daily Lot's switches follow them: the streak's once the player knows that
    /// page (Q103), and the league's once they have been told how it works (Q190); and then the one for the ready-made lines
    /// after a duel, once the player knows the duels (Q232). With the play data, the Test data plate comes after, as the
    /// owner's list showed it, and Test data's Back returns here. Apart from all that lies what opens
    /// something else, and under it the version and the player's code (<see cref="SettingsFoot"/>); the slips about the
    /// player's online data lie over the settings (<see cref="OnlineDataSlipView"/>). A picked choice is cream with a tick,
    /// as a marked colour of the mark sheet is, the other dark. A press changes the setting at once: the navigator keeps it
    /// in the save (Q169), and the host applies it. A press that changes nothing, on the picked choice or on a faded step,
    /// keeps nothing, and on a faded step it is silent. Back returns to the screen the settings were opened from, as it was.
    /// On an inner screen no plate lies on the fold: the two of a row stand apart where it runs between them, and the rows
    /// where it runs across stand so that a heading lies on it.
    /// </summary>
    public sealed class SettingsView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly Action _changed;
        private readonly TesterIdentity _identity;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly ScrollView _scroll = new(ScrollViewMode.Vertical);

        /// <summary>The way to the player's stats, shown once they have any.</summary>
        private readonly PlateButton _stats;

        /// <summary>The row of a tester's tag, shown only while a tester plays.</summary>
        private readonly VisualElement _tag = Classed.Element(StyleNames.SettingsTag, PickingMode.Ignore);
        private readonly Label _testerCode = Classed.Label(StyleNames.TesterTag, PickingMode.Ignore);
        private readonly Label _testerForm = Classed.Label(StyleNames.TesterTag, PickingMode.Ignore);
        private readonly Choice _soundOff;
        private readonly Choice _soundOn;
        private readonly Choice _musicOff;
        private readonly Choice _musicOn;
        private readonly Choice _drag;
        private readonly Choice _tap;
        private readonly Step _slower;
        private readonly Label _speed = Classed.Label(StyleNames.SettingValue, PickingMode.Ignore);
        private readonly Step _faster;
        private readonly Choice _fullMotion;
        private readonly Choice _reducedMotion;
        private readonly Choice _streakOff;
        private readonly Choice _streakOn;

        /// <summary>The streak's switch, heading and row, shown once the player knows the Daily Lot.</summary>
        private readonly Setting _streak;
        private readonly Choice _outOfLeague;
        private readonly Choice _inLeague;

        /// <summary>The league's switch, heading and row, shown once the player has been told of the league.</summary>
        private readonly Setting _league;
        private readonly Choice _linesOff;
        private readonly Choice _linesOn;

        /// <summary>The switch for the ready-made lines, heading and row, shown once the player knows the duels.</summary>
        private readonly Setting _lines;
        private readonly string _version;
        private readonly SettingsFoot _foot;
        private readonly OnlineDataSlipView _onlineData;

        /// <param name="navigator">The game's screen flow, which keeps the player's settings.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="back">Closes the settings.</param>
        /// <param name="changed">Applies the settings the navigator keeps, after each change.</param>
        /// <param name="ways">What the plates open that lead elsewhere.</param>
        /// <param name="identity">Whether the tester's tag goes over the settings while a tester plays.</param>
        /// <param name="version">The game's version, as the player reads it at the settings' foot.</param>
        public SettingsView(
            Navigator navigator,
            Ink ink,
            Action back,
            Action changed,
            SettingsWays ways,
            TesterIdentity identity,
            string version)
        {
            _navigator = navigator;
            _ink = ink;
            _changed = changed;
            _identity = identity;
            _version = version;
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
            _stats = WayToTheStats(ways.Stats);
            bar.Add(_stats);
            _column.Add(bar);
            _scroll.AddToClassList(StyleNames.SettingsScroll);
            _scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _column.Add(_scroll);

            VisualElement testerTag = Classed.Element(StyleNames.TesterTag, PickingMode.Ignore);
            testerTag.Add(_testerCode);
            testerTag.Add(new SeparatorFigure(dash: false, 10f, 10f));
            testerTag.Add(_testerForm);
            _tag.Add(testerTag);
            _tag.style.display = DisplayStyle.None;
            _scroll.Add(_tag);

            _soundOff = new Choice(Copy.SoundOff, () => Change(Current.WithSound(SoundSwitch.Off)));
            _soundOn = new Choice(Copy.SoundOn, () => Change(Current.WithSound(SoundSwitch.On)));
            AddSetting(Copy.SoundHeading, _soundOff, _soundOn);
            _musicOff = new Choice(Copy.MusicOff, () => Change(Current.WithMusic(MusicSwitch.Off)));
            _musicOn = new Choice(Copy.MusicOn, () => Change(Current.WithMusic(MusicSwitch.On)));
            AddSetting(Copy.MusicHeading, _musicOff, _musicOn);

            _drag = new Choice(Copy.SlideByDrag, () => Change(Current.WithSlideBy(SlideBy.Drag)));
            _tap = new Choice(Copy.SlideByTap, () => Change(Current.WithSlideBy(SlideBy.Tap)));
            AddSetting(Copy.SlideByHeading, _drag, _tap);
            _slower = new Step(Copy.Slower, _backdrop, () => Change(Current.WithSpeed(Current.Speed.Slower())));
            _faster = new Step(Copy.Faster, _backdrop, () => Change(Current.WithSpeed(Current.Speed.Faster())));
            AddSetting(Copy.MotionSpeedHeading, _slower, _speed, _faster);
            _fullMotion = new Choice(Copy.ReduceMotionOff, () => Change(Current.WithMotion(Motion.Full)));
            _reducedMotion = new Choice(Copy.ReduceMotionOn, () => Change(Current.WithMotion(Motion.Reduced)));
            AddSetting(Copy.ReduceMotionHeading, _fullMotion, _reducedMotion);

            _streakOff = new Choice(Copy.StreakOff, () => Switch(StreakSwitch.Off));
            _streakOn = new Choice(Copy.StreakOn, () => Switch(StreakSwitch.On));
            _streak = AddSetting(Copy.StreakHeading, _streakOff, _streakOn);

            _outOfLeague = new Choice(Copy.LeagueOff, () => Switch(LeagueSwitch.Off));
            _inLeague = new Choice(Copy.LeagueOn, () => Switch(LeagueSwitch.On));
            _league = AddSetting(Copy.LeagueHeading, _outOfLeague, _inLeague);

            _linesOff = new Choice(Copy.LinesOff, () => Switch(LinesSwitch.Off));
            _linesOn = new Choice(Copy.LinesOn, () => Switch(LinesSwitch.On));
            _lines = AddSetting(Copy.LinesHeading, _linesOff, _linesOn);
            if (ways.TestData.TryGet(out Action? openTestData))
            {
                _scroll.Add(TestDataRow(openTestData));
            }

            _onlineData = new OnlineDataSlipView(ink, DeleteOnlineData);
            _foot = new SettingsFoot(FootNow, ways, _onlineData.Ask);
            _scroll.Add(_foot);

            Add(_backdrop);
            Add(_column);
            Add(_onlineData);
        }

        private PlaySettings Current => _navigator.Settings;

        private SettingsFootPicture FootNow => SettingsFootPicture.Of(_version, _navigator.OnlineCode, _navigator.Languages, _navigator.HasAdOptions);

        public void Pad(SafeInsets insets)
        {
            ScreenColumns.Pad(_column, insets);
            _onlineData.Pad(insets);
        }

        /// <summary>Keeps the plates clear of the fold a window of this shape may have.</summary>
        public void Shape(WindowShape shape)
        {
            EnableInClassList(StyleNames.FoldDown, shape.FoldsDownTheMiddle);
            EnableInClassList(StyleNames.FoldAcross, shape.FoldsAcrossTheMiddle);
            _foot.Shape(shape);
            _onlineData.Shape(shape);
        }

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>Shows the settings the navigator keeps, under the tag of the tester who plays, if a tester does and the tag is shown.</summary>
        public void Show()
        {
            if (_identity == TesterIdentity.Shown && _navigator.Player.TryGet(out TestPlayer? player) && player is TestPlayer.Tester tester)
            {
                _testerCode.text = Copy.TesterCaption(tester.Code);
                _testerForm.text = Copy.FormCaption(tester.Form);
                _tag.style.display = DisplayStyle.Flex;
            }
            else
            {
                _tag.style.display = DisplayStyle.None;
            }

            _stats.style.display = _navigator.Stats.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            PlaySettings settings = Current;
            _soundOff.Paint(settings.Sound == SoundSwitch.Off);
            _soundOn.Paint(settings.Sound == SoundSwitch.On);
            _musicOff.Paint(settings.Music == MusicSwitch.Off);
            _musicOn.Paint(settings.Music == MusicSwitch.On);
            _drag.Paint(settings.SlideBy == SlideBy.Drag);
            _tap.Paint(settings.SlideBy == SlideBy.Tap);
            _slower.Paint(!settings.Speed.IsSlowest);
            _speed.text = Copy.SpeedText(settings.Speed);
            _faster.Paint(!settings.Speed.IsFastest);
            _fullMotion.Paint(settings.Motion == Motion.Full);
            _reducedMotion.Paint(settings.Motion == Motion.Reduced);

            bool knowsTheDaily = _navigator.StreakSetting.TryGet(out StreakSwitch streak);
            _streak.Show(knowsTheDaily);
            _streakOff.Paint(streak == StreakSwitch.Off);
            _streakOn.Paint(streak == StreakSwitch.On);

            bool hasLeague = _navigator.LeagueSetting.TryGet(out LeagueSwitch league);
            _league.Show(hasLeague);
            _outOfLeague.Paint(league == LeagueSwitch.Off);
            _inLeague.Paint(league == LeagueSwitch.On);

            bool knowsTheDuels = _navigator.LinesSetting.TryGet(out LinesSwitch lines);
            _lines.Show(knowsTheDuels);
            _linesOff.Paint(lines == LinesSwitch.Off);
            _linesOn.Paint(lines == LinesSwitch.On);
            _foot.Show(FootNow);
        }

        /// <summary>Android's Back over the settings: puts away the slip about the online data, if it shows. Returns whether it did.</summary>
        internal bool Back() => _onlineData.Back();

        private static PlateButton WayToTheStats(Action showStats)
        {
            var plate = new PlateButton(chamfer: 6, depth: 5, showStats);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.SettingsStats);
            plate.AddToClassList(StyleNames.Press4);
            Label word = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            word.text = Copy.Caps(Copy.StatsHeading);
            plate.Face.Add(new IconFigure(Icon.Stats, 21f, 2.3f, IconStroke.Round));
            plate.Face.Add(word);

            return plate;
        }

        /// <summary>A setting: its heading, then the row of its parts.</summary>
        private Setting AddSetting(string heading, params VisualElement[] parts)
        {
            Label head = SettingParts.Head(Copy.Caps(heading));
            VisualElement row = SettingParts.Row(parts);
            _scroll.Add(head);
            _scroll.Add(row);
            return new Setting(head, row);
        }

        /// <summary>The row of Test data's plate under the settings: the owner's list's bar and raised plate, which it was on before Q170.</summary>
        private static VisualElement TestDataRow(Action open)
        {
            VisualElement row = Classed.Element(StyleNames.ListBar, PickingMode.Ignore);
            row.AddToClassList(StyleNames.SettingsData);
            var plate = new PlateButton(chamfer: 7, depth: 5, open);
            plate.SetTone(PlateTone.Raised);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(SettingParts.Words(Copy.Caps(Copy.TestData)));
            row.Add(plate);
            return row;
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

        /// <summary>Shows or hides the player's streak on the Daily Lot's page (Q103).</summary>
        private void Switch(StreakSwitch to)
        {
            _navigator.SwitchStreak(to);
            Show();
        }

        /// <summary>Turns the league on or off for the player (Q190).</summary>
        private void Switch(LeagueSwitch to)
        {
            _navigator.SwitchLeague(to);
            Show();
        }

        /// <summary>Shows and offers the player the ready-made lines after a duel, or neither (Q232).</summary>
        private void Switch(LinesSwitch to)
        {
            _navigator.SwitchLines(to);
            Show();
        }

        /// <summary>Has all that the servers hold of the player deleted, and says what came of it.</summary>
        private void DeleteOnlineData() => _navigator.DeleteOnlineData(isGone =>
        {
            _onlineData.Tell(isGone);
            Show();
        });

        /// <summary>A setting's heading and row, which come and go together.</summary>
        private readonly struct Setting
        {
            private readonly VisualElement _head;
            private readonly VisualElement _row;

            public Setting(VisualElement head, VisualElement row)
            {
                _head = head;
                _row = row;
            }

            public void Show(bool isShown)
            {
                DisplayStyle display = isShown ? DisplayStyle.Flex : DisplayStyle.None;
                _head.style.display = display;
                _row.style.display = display;
            }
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
                Face.Add(SettingParts.Words(Copy.Caps(words)));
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
                Face.Add(SettingParts.Words(Copy.Caps(words)));

                // The veil adds itself to the plate, as its last child.
                _ = new Veil(backdrop, this);
            }

            public void Paint(bool possible)
            {
                EnableInClassList(StyleNames.Faded, !possible);
                IsQuiet = !possible;
            }
        }
    }
}
