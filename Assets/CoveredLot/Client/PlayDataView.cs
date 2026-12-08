using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Data;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient.Analytics;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The play data's two screens (P12 item 8), which the design does not draw: built from the rules' parts (the bar, the
    /// panel cards and their text, which scroll) and plates across the column under them, always in view, and kept plain
    /// until the user designs them. The consent
    /// screen asks once the save names who plays and before anything starts (consent.md's P12-1): its text, then two answers
    /// of the same tone and size, neither drawn as the main one, and no way past it but an answer. Test data, which the home
    /// screen and the level list open, has Back and shows what the kept answer means: while the game sends, the withdrawal
    /// and its one confirmation ("Stop and delete" or "Cancel"); while it does not send, that nothing leaves the phone, and no
    /// way to start sending later (round 1: after "Play without sending" nothing starts); once withdrawn, what follows.
    /// A card whose line shows the notice's address, once a release build has filled it in (B6, <see cref="Copy.LinkOf(string)"/>),
    /// opens it in the phone's browser when pressed; it looks like the other cards, as how a link looks is the user's to
    /// design. While the address is a blank, no card can be pressed.
    /// </summary>
    public sealed class PlayDataView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly IPlayDataChoice _choice;
        private readonly Action _back;
        private readonly Action _answered;
        private readonly Func<string, Option<string>> _linkOf;
        private readonly Action<string> _open;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly PlateButton _backButton;
        private readonly Label _title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);
        private readonly ScrollView _scroll = new(ScrollViewMode.Vertical);
        private readonly VisualElement _choices = Classed.Element(StyleNames.Choices, PickingMode.Ignore);

        /// <summary>Whether Test data asks to confirm the withdrawal.</summary>
        private bool _confirming;

        /// <param name="navigator">The game's screen flow, whose save names who plays.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="choice">The play data's consent, which the answers go to.</param>
        /// <param name="back">Closes Test data.</param>
        /// <param name="answered">What follows the consent screen's answer: the screens show the navigator's screen.</param>
        public PlayDataView(Navigator navigator, Ink ink, IPlayDataChoice choice, Action back, Action answered)
            : this(navigator, ink, choice, back, answered, Copy.LinkOf, UnityEngine.Application.OpenURL)
        {
        }

        /// <param name="navigator">The game's screen flow, whose save names who plays.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="choice">The play data's consent, which the answers go to.</param>
        /// <param name="back">Closes Test data.</param>
        /// <param name="answered">What follows the consent screen's answer: the screens show the navigator's screen.</param>
        /// <param name="linkOf">The address a line of the text opens when its card is pressed, if any.</param>
        /// <param name="open">Opens an address in the phone's browser.</param>
        internal PlayDataView(Navigator navigator, Ink ink, IPlayDataChoice choice, Action back, Action answered, Func<string, Option<string>> linkOf, Action<string> open)
        {
            _navigator = navigator;
            _ink = ink;
            _choice = choice;
            _back = back;
            _answered = answered;
            _linkOf = linkOf;
            _open = open;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.PlayData);
            pickingMode = PickingMode.Ignore;
            VisualElement bar = Classed.Element(StyleNames.RulesBar, PickingMode.Ignore);
            _backButton = new PlateButton(chamfer: 6, depth: 5, Back);
            _backButton.SetTone(PlateTone.Dark);
            _backButton.AddToClassList(StyleNames.Press4);
            _backButton.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            bar.Add(_backButton);
            bar.Add(_title);
            _column.Add(bar);
            _scroll.AddToClassList(StyleNames.RulesScroll);
            _scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _column.Add(_scroll);
            _column.Add(_choices);
            Add(_backdrop);
            Add(_column);
        }

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>Shows the consent screen: its text and its two answers, with no Back.</summary>
        public void ShowConsent()
        {
            _confirming = false;
            _backButton.style.display = DisplayStyle.None;
            _title.text = Copy.Caps(Copy.PlayDataHeading);
            Fill(Copy.ConsentLines, (Copy.SendMyPlayData, Answer(_choice.SendMyPlayData)), (Copy.PlayWithoutSending, Answer(_choice.PlayWithoutSending)));
        }

        /// <summary>
        /// Shows Test data as the kept answer tells it, with Back; the confirmation stays up until it is answered or Back is
        /// pressed. With no one named as playing it shows nothing, as only a player's home screen and level list open it.
        /// </summary>
        public void ShowTestData()
        {
            _backButton.style.display = DisplayStyle.Flex;
            _title.text = Copy.Caps(Copy.TestData);
            if (!_navigator.Player.TryGet(out TestPlayer? player))
            {
                Fill(ReadOnlyArray.Empty<string>());
                return;
            }

            TesterId tester = PlayData.TesterIdOf(player);
            Option<PlayDataConsent> consent = _choice.Consent;
            if (consent.TryGet(out PlayDataConsent? kept) && kept is PlayDataConsent.Sending)
            {
                if (_confirming)
                {
                    Fill(Copy.ConfirmLines, (Copy.StopAndDelete, StopAndDelete), (Copy.Cancel, Cancel));
                }
                else
                {
                    Fill(Copy.SendingLines(tester), (Copy.StopSendingAndDelete, Confirm));
                }
            }
            else if (consent.TryGet(out PlayDataConsent? answer) && answer is PlayDataConsent.Withdrawn)
            {
                Fill(Copy.DeletedLines);
            }
            else
            {
                Fill(Copy.NotSendingLines(tester));
            }
        }

        /// <summary>
        /// The screen's text, a card for each line, which scrolls, and under it a plate for each answer. A line that links to
        /// an address makes its card a button that opens it; the other cards take no press.
        /// </summary>
        private void Fill(ReadOnlyArray<string> lines, params (string Words, Action Clicked)[] answers)
        {
            _scroll.Clear();
            _choices.Clear();
            foreach (string line in lines)
            {
                Option<string> link = _linkOf(line);
                var card = new PlateButton(chamfer: 7, depth: 0, link.TryGet(out string? address) ? Opening(address) : null);
                card.SetTone(PlateTone.Panel);
                card.AddToClassList(StyleNames.RuleCard);
                card.pickingMode = link.HasValue ? PickingMode.Position : PickingMode.Ignore;
                card.Face.pickingMode = PickingMode.Ignore;
                var text = new Paragraph(line);
                text.AddToClassList(StyleNames.RuleText);
                card.Face.Add(text);
                _scroll.Add(card);
            }

            foreach ((string words, Action clicked) in answers)
            {
                var plate = new PlateButton(chamfer: 7, depth: 5, clicked);
                plate.SetTone(PlateTone.Raised);
                plate.AddToClassList(StyleNames.Press4);
                plate.AddToClassList(StyleNames.Choice);
                var label = new Paragraph(Copy.Caps(words));
                label.AddToClassList(StyleNames.ChoiceText);
                plate.Face.Add(label);
                _choices.Add(plate);
            }
        }

        /// <summary>A card's press: opens the address its line links to.</summary>
        private Action Opening(string address) => () => _open(address);

        /// <summary>A consent screen's answer: given, then the navigator's screen shows.</summary>
        private Action Answer(Action given) => () =>
        {
            given();
            _answered();
        };

        private void Confirm()
        {
            _confirming = true;
            ShowTestData();
        }

        private void Cancel()
        {
            _confirming = false;
            ShowTestData();
        }

        private void StopAndDelete()
        {
            _confirming = false;
            _choice.StopAndDelete();
            ShowTestData();
        }

        private void Back()
        {
            _confirming = false;
            _back();
        }
    }
}
