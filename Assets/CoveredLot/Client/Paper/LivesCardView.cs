using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The card over the home screen for a player who asked for a level while they held no life (Q102, Q104, Q229;
    /// docs/design-q198/pick/home.css, "Lives"): a slip with a giant figure, the strip of their lives across its paper, what a
    /// life is for, and its plates on the ticket's foot. It covers the home and takes every press while it shows. A minute that
    /// passes changes the figure alone, and when a life comes back the card says so where it stands. In a test build the ad that
    /// brings a life is a card too, which stands in this one's place while it counts its seconds down.
    /// </summary>
    internal sealed class LivesCardView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Action<SlipAct> _pressed;
        private readonly VisualElement _card = Classed.Element(StyleNames.SlipCard, PickingMode.Ignore);

        /// <summary>The giant figure beside its unit, which a passing minute prints anew.</summary>
        private readonly VisualElement _amount = Classed.Element(StyleNames.LivesAmount, PickingMode.Ignore);
        private readonly Label _figure = Classed.Label(StyleNames.LivesFigure, PickingMode.Ignore);
        private readonly Label _unit = Classed.Label(StyleNames.LivesUnit, PickingMode.Ignore);
        private readonly RewardedAdCard _ad = new();
        private Option<LivesCard> _shown;
        private bool _adPlays;
        private WindowShape _shape = WindowShape.PhoneUpright;

        /// <summary>Whether the window is large, square or wide, where the plates stand beside each other and so do the sentences.</summary>
        private bool IsLarge => _shape.Ticket is TicketForm.Square or TicketForm.Wide;

        public LivesCardView(Ink ink, Action<SlipAct> pressed)
        {
            _ink = ink;
            _pressed = pressed;
            AddToClassList(StyleNames.Slip);
            AddToClassList(StyleNames.LivesCard);
            _amount.Add(_figure);
            _amount.Add(_unit);
            PaperSize.SetOn(this, _shape.Ticket);
            Add(new Dim());
            Add(_card);
            Add(_ad);
            Display(this, false);
            LetTheAdStand(false);
        }

        /// <summary>Shows this card, or none.</summary>
        public void Show(Option<LivesCard> card)
        {
            if (card == _shown)
            {
                return;
            }

            bool onlyTimePassed = _shown.TryGet(out LivesCard? before) && card.TryGet(out LivesCard? now) && DiffersInItsMinutesAlone(before, now);
            _shown = card;
            Print(onlyTimePassed);
            Display(this, card.HasValue);
        }

        /// <summary>
        /// Lays the card out for the window: on a foldable's inner screen held sideways it has a place of its own, where the fold
        /// runs between the figure and the strip.
        /// </summary>
        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            EnableInClassList(StyleNames.SlipRaised, shape.FoldsAcrossTheMiddle);
            Print(figureAlone: false);
        }

        /// <summary>Plays the test build's ad in the card's place, on this clock.</summary>
        public IEnumerator<Cue> PlayTheAd(MotionClock clock)
        {
            LetTheAdStand(true);
            yield return clock.Start(_ad.CountDown(clock));
            LetTheAdStand(false);
        }

        /// <summary>Takes an ad that was playing off, as the home is left, whose clock then stops.</summary>
        public void StopTheAd() => LetTheAdStand(false);

        /// <summary>
        /// Android's Back over the home: what the card's BACK does, and nothing while the ad plays. Returns whether the card shows,
        /// which then has taken it.
        /// </summary>
        internal bool Back()
        {
            if (!_shown.HasValue)
            {
                return false;
            }

            if (!_adPlays)
            {
                _pressed(SlipAct.Back);
            }

            return true;
        }

        private static bool DiffersInItsMinutesAlone(LivesCard one, LivesCard other) =>
            one is LivesCard.NoneHeld before && other is LivesCard.NoneHeld now && before.OffersAnAd == now.OffersAnAd;

        private void LetTheAdStand(bool stands)
        {
            _adPlays = stands;
            Display(_ad, stands);
            Display(_card, !stands);
        }

        private static void Display(VisualElement element, bool shown) => element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Prints the card shown, or nothing while there is none.</summary>
        /// <param name="figureAlone">Whether the rest of it stands as it was printed before.</param>
        private void Print(bool figureAlone)
        {
            if (!_shown.TryGet(out LivesCard? card))
            {
                _card.Clear();
                return;
            }

            LivesCardPicture picture = LivesCardPicture.Of(card);
            _figure.text = picture.Figure;
            _amount.EnableInClassList(StyleNames.LivesOne, picture.HasOneDigit);
            if (!figureAlone)
            {
                Build(picture);
            }
        }

        private void Build(LivesCardPicture picture)
        {
            _unit.text = picture.Unit;
            _unit.EnableInClassList(StyleNames.LivesUnitLong, picture.Held > 1);
            VisualElement print = Classed.Box(StyleNames.LivesPart, PaperText.Print(StyleNames.LivesHeading, picture.Heading), _amount, SentencesOf(picture));
            var sheet = new TicketPaper(_ink, PaperCut.Large, StyleNames.SlipSheet) { Foot = PaperEdge.Square };
            sheet.Add(print);
            sheet.Add(new LifeStrip(_ink, picture.Held));
            sheet.MakeOf(print);
            _card.Clear();
            _card.Add(sheet);
            _card.Add(PlatesOf(picture));
        }

        /// <summary>The sentences under the strip, the first the heavier one: one under the other, each on a line, or side by side on a large window.</summary>
        private VisualElement SentencesOf(LivesCardPicture picture)
        {
            VisualElement sentences = Classed.Element(StyleNames.LivesTell, PickingMode.Ignore);
            foreach (ReadOnlyArray<string> parts in picture.Sentences)
            {
                VisualElement sentence = SentenceOf(parts);
                sentence.EnableInClassList(StyleNames.LivesSayNext, sentences.childCount > 0);
                sentence.EnableInClassList(StyleNames.LivesSayAlone, picture.Sentences.Count == 1);
                sentences.Add(sentence);
            }

            return sentences;
        }

        private VisualElement SentenceOf(ReadOnlyArray<string> parts)
        {
            if (IsLarge)
            {
                return PaperText.Lines(StyleNames.LivesSay, parts);
            }

            var line = new FittedLabel(StyleNames.LivesSay);
            line.Show(LivesCardPicture.Whole(parts));

            return line;
        }

        /// <summary>The red plate, and the ways on beside it or under it: one alone as on every slip, or two that share a row.</summary>
        private VisualElement PlatesOf(LivesCardPicture picture)
        {
            VisualElement plates = Classed.Element(StyleNames.SlipPlates, PickingMode.Ignore);
            plates.Add(MainPlate(picture.Plates[0]));
            VisualElement others = picture.Plates.Count > 2 ? Classed.Element(StyleNames.LivesWays, PickingMode.Ignore) : plates;
            for (int index = 1; index < picture.Plates.Count; index++)
            {
                WordPlate plate = SlipPlates.Plain(picture.Plates[index], IsLarge, _pressed);
                plate.EnableInClassList(StyleNames.SlipNext, others.childCount > 0);
                others.Add(plate);
            }

            if (others != plates)
            {
                plates.Add(others);
            }

            return plates;
        }

        /// <summary>The red plate: a word, or the home's own PLAY over the level that can be played now.</summary>
        private PlateButton MainPlate(SlipPlate plate) => plate.Under.TryGet(out string? level)
            ? new PlayPlate(() => _pressed(plate.Act)) { Line = level }
            : SlipPlates.Main(plate, _pressed);
    }
}
