using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The owner's level list, which the design does not draw (Covered Lot v2 has only a tester's home): built from the
    /// home screen's parts, it shows the way back to the owner's home (Q179), the back arrow that Rules and Settings have,
    /// Rules, "COVERED LOT" as the code screen sets it, the pack button, a development build's culture button, the Settings
    /// button (P12 item 11), which also leads to Test data (Q170), and a scrolling grid of the home screen's level cells,
    /// the Example first in a cell two wide that holds its name, each opening its entry, as the list always has.
    /// </summary>
    public sealed class LevelListView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly Action _screenChanged;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);

        /// <summary>The owner's way back to their home (Q179); a navigator made over a catalogue has no home, and shows none.</summary>
        private readonly PlateButton _home;
        private readonly PlateButton _pack;
        private readonly Label _packLabel;
        private readonly PlateButton _culture;
        private readonly Label _cultureLabel;
        private readonly ScrollView _entries = new(ScrollViewMode.Vertical);
        private readonly VisualElement _grid = Classed.Element(StyleNames.LevelCells, PickingMode.Ignore);
        private readonly List<PlateButton> _entryButtons = new();

        public LevelListView(Navigator navigator, Ink ink, Action screenChanged, Action showRules, Action nextCulture, BuildKind build, Action showSettings)
        {
            _navigator = navigator;
            _ink = ink;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.LevelList);
            pickingMode = PickingMode.Ignore;

            VisualElement bar = Classed.Element(StyleNames.ListBar, PickingMode.Ignore);
            _home = new PlateButton(chamfer: 6, depth: 5, ShowHome);
            _home.SetTone(PlateTone.Dark);
            _home.AddToClassList(StyleNames.Press4);
            _home.AddToClassList(StyleNames.ListHome);
            _home.Face.Add(new IconFigure(Icon.Back, 20f, 2.4f, IconStroke.Round));
            _home.style.display = DisplayStyle.None;
            bar.Add(_home);
            VisualElement title = Classed.Element(StyleNames.CodeTitle, PickingMode.Ignore);
            Label covered = Classed.Label(StyleNames.CodeTitle, PickingMode.Ignore);
            covered.text = Copy.TitleCovered;
            Label lot = Classed.Label(StyleNames.CodeTitle, PickingMode.Ignore);
            lot.text = Copy.TitleLot;
            lot.AddToClassList(StyleNames.TitleLot);
            title.Add(covered);
            title.Add(lot);
            bar.Add(title);
            bar.Add(Classed.Element(StyleNames.Spacer, PickingMode.Ignore));
            var rules = new PlateButton(chamfer: 6, depth: 5, showRules);
            rules.SetTone(PlateTone.Dark);
            rules.AddToClassList(StyleNames.Press4);
            rules.AddToClassList(StyleNames.HomeBar);
            rules.Face.Add(new IconFigure(Icon.Help, 20f, 2.4f, IconStroke.Round));
            bar.Add(rules);
            _column.Add(bar);

            VisualElement switches = Classed.Element(StyleNames.ListBar, PickingMode.Ignore);
            if (build == BuildKind.Development)
            {
                // The culture plate makes the switches too wide for a phone's one line (P12's phone check): they wrap.
                switches.AddToClassList(StyleNames.ListBarWraps);
            }

            _pack = Wide(SwitchPack, out _packLabel);
            _culture = Wide(nextCulture, out _cultureLabel);
            _cultureLabel.text = Copy.Caps(Copy.CultureButton(DevCulture.Device));
            _culture.style.display = build == BuildKind.Development ? DisplayStyle.Flex : DisplayStyle.None;
            switches.Add(_pack);
            switches.Add(_culture);
            PlateButton settings = Wide(showSettings, out Label settingsLabel);
            settingsLabel.text = Copy.Caps(Copy.SettingsHeading);
            switches.Add(settings);
            _column.Add(switches);

            _entries.AddToClassList(StyleNames.LevelScroll);
            _entries.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _entries.Add(_grid);
            _column.Add(_entries);
            Add(_backdrop);
            Add(_column);
        }

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        public void Show(AppScreen.LevelList list)
        {
            _home.style.display = _navigator.CanShowHome ? DisplayStyle.Flex : DisplayStyle.None;
            Option<ShippedPack> ownersPack = _navigator.Player.TryGet(out TestPlayer? player) && player is TestPlayer.Owner owner
                ? Option.Some(owner.Pack)
                : Option.None<ShippedPack>();
            _pack.style.display = ownersPack.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (ownersPack.TryGet(out ShippedPack pack))
            {
                _packLabel.text = Copy.Caps(Copy.PackButton(pack));
            }

            if (_entryButtons.Count == list.Entries.Count)
            {
                return;
            }

            _grid.Clear();
            _entryButtons.Clear();
            for (int index = 0; index < list.Entries.Count; index++)
            {
                int entry = index;
                var cell = new PlateButton(chamfer: 7, depth: 5, () => Open(entry));
                cell.SetTone(PlateTone.Dark);
                cell.AddToClassList(StyleNames.LevelCell);
                cell.AddToClassList(StyleNames.Press4);
                Label number = Classed.Label(StyleNames.CellNumber, PickingMode.Ignore);
                EntryTitle title = LevelEntries.TitleAt(entry);
                if (title is EntryTitle.Numbered numbered)
                {
                    number.text = Copy.LevelNumberText(numbered.Number);
                }
                else
                {
                    number.text = Copy.Caps(Copy.TitleOf(title));
                    cell.AddToClassList(StyleNames.CellWide);
                }

                cell.Face.Add(number);
                _entryButtons.Add(cell);
                _grid.Add(cell);
            }
        }

        public void ShowCulture(DevCulture culture) => _cultureLabel.text = Copy.Caps(Copy.CultureButton(culture));

        private static PlateButton Wide(Action clicked, out Label label)
        {
            var button = new PlateButton(chamfer: 7, depth: 5, clicked);
            button.SetTone(PlateTone.Raised);
            button.AddToClassList(StyleNames.Press4);
            label = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            button.Face.Add(label);
            return button;
        }

        private void Open(int index)
        {
            _navigator.Open(index);
            _screenChanged();
        }

        private void SwitchPack()
        {
            _navigator.SwitchPack();
            _screenChanged();
        }

        private void ShowHome()
        {
            _navigator.ShowHome();
            _screenChanged();
        }
    }
}
