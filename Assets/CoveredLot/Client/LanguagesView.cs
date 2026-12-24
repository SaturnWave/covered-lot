using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The page of the languages (Q234; docs/design-q198/pick/settings.html, "language"): a plate for each the game speaks, one
    /// under the other, and in two columns on a square or a wide window, where a fold runs between the plates. It lies over the
    /// settings, whose plate opens it. A choice counts at once, and the page stays.
    /// </summary>
    public sealed class LanguagesView : PaperPage
    {
        private readonly Action<Language> _speak;
        private readonly PaperBar _bar;
        private readonly PageScroll _scroll = new();
        private readonly VisualElement _list = Classed.Element(StyleNames.LanguageList, PickingMode.Ignore);

        /// <summary>The languages shown; None until the page is opened.</summary>
        private Option<LanguagesPicture> _shown;

        /// <param name="ink">The design's colours.</param>
        /// <param name="speak">Has the game speak the language pressed.</param>
        /// <param name="leave">Closes the page.</param>
        public LanguagesView(Ink ink, Action<Language> speak, Action leave)
            : base(ink, StyleNames.Languages)
        {
            _speak = speak;
            _bar = new PaperBar(leave);
            AddToClassList(StyleNames.ScreenPage);
            _scroll.Page.Add(_list);

            // The sheet lays the later one on top, as on every page of paper.
            Column.Add(_scroll);
            Column.Add(_bar);
        }

        public void Show(LanguagesPicture languages)
        {
            _shown = Option.Some(languages);
            Reprint();
        }

        internal override void Back() => _bar.Back();

        /// <summary>Has the game speak the language, as a press on its plate does, for a test of the whole game.</summary>
        internal void ScriptChoose(Language language) => _speak(language);

        protected override void Repad(SafeInsets insets) => Fit();

        protected override void Reprint()
        {
            Fit();
            _list.Clear();
            if (!_shown.TryGet(out LanguagesPicture? languages))
            {
                return;
            }

            _bar.Title = languages.Heading;
            foreach (LanguageRow row in languages.Rows)
            {
                _list.Add(Classed.Box(StyleNames.LanguageCell, PlateOf(row)));
            }
        }

        /// <summary>Gives the scroll its place, past which the list shows down to the window's edge.</summary>
        private void Fit() => _scroll.Reach(Padding.Left.Value, Padding);

        private PlateButton PlateOf(LanguageRow row)
        {
            bool isLarge = Window.Ticket is TicketForm.Square or TicketForm.Wide;
            var plate = new PlateButton(chamfer: isLarge ? 14 : 9, depth: isLarge ? 8 : 6, () => Choose(row));
            plate.SetTone(row.IsSpoken ? PlateTone.On : PlateTone.Dark);
            plate.AddToClassList(StyleNames.LanguagePlate);
            plate.AddToClassList(isLarge ? StyleNames.Press6 : StyleNames.Press5);
            Label name = Classed.Label(StyleNames.LanguageName, PickingMode.Ignore);
            name.text = row.Name;
            plate.Face.Add(name);
            if (row.IsSpoken)
            {
                plate.Face.Add(new IconFigure(Icon.Check, isLarge ? 32f : 24f, 3.2f, IconStroke.Square));
            }

            return plate;
        }

        private void Choose(LanguageRow row)
        {
            if (!row.IsSpoken)
            {
                _speak(row.Language);
            }
        }
    }
}
