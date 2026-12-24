using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>
    /// The fail card grown to hold what can still win (Q234; docs/design-q198/pick/fail.html): the free retry first, then one more
    /// bay, a rewind and an ad, all of one size, each with its thing on it; beside or under them the player's gold and the way
    /// out. What the player's gold does not reach stands there dull and takes no press. A fail that nothing can save has the
    /// plain card, and this one is empty.
    /// </summary>
    internal sealed class RescueCard : PlateButton
    {
        /// <summary>Where the player's gold and the way out stand. Closed set.</summary>
        private enum PlaceOfTheEnd
        {
            /// <summary>Over four choices in one row.</summary>
            BesideTheWords,

            /// <summary>Beside three choices.</summary>
            InTheFourthPlace,

            UnderTheChoices,
        }

        private readonly Ink _ink;
        private readonly IFailCardChoices _presses;
        private string _title = string.Empty;
        private Option<FailCardPicture> _picture;
        private Option<FailCardPlace> _place;

        public RescueCard(Ink ink, IFailCardChoices presses)
            : base(chamfer: 12, depth: 0, null)
        {
            _ink = ink;
            _presses = presses;
            SetTone(PlateTone.Panel);
            AddToClassList(StyleNames.Card);
            AddToClassList(StyleNames.FailCard);
            AddToClassList(StyleNames.RescueCard);
        }

        /// <summary>Whether something can still win on the fail this card is filled for, so that it is the fail's card.</summary>
        public bool HasRescues => _picture.HasValue;

        /// <summary>How many choices it has, the free retry among them.</summary>
        public int Choices => _picture.TryGet(out FailCardPicture? picture) ? picture.Rescues.Count + 1 : 0;

        /// <summary>Fills the card for a fail that something can still save; it is printed once it has its place (<see cref="Stand"/>).</summary>
        /// <param name="title">Why the level is lost.</param>
        public void Fill(string title, FailCardPicture picture)
        {
            _title = title;
            _picture = Option.Some(picture);
            _place = Option.None<FailCardPlace>();
        }

        /// <summary>The fail is over, or nothing can save it.</summary>
        public void Empty()
        {
            _picture = Option.None<FailCardPicture>();
            Face.Clear();
        }

        /// <summary>Stands the filled card on a screen of this size, and prints it when that changes how it is laid out.</summary>
        public void Stand(FailCardPlace place, PanelSize screen)
        {
            bool isAsPrinted = _place.TryGet(out FailCardPlace? before) && before.Form == place.Form && before.UnderTheWords.Value == place.UnderTheWords.Value;
            _place = Option.Some(place);
            style.left = place.Left.Value;
            style.width = place.Width.Value;
            style.top = place.Top.TryGet(out VerticalPanelUnits top) ? top.Value : StyleKeyword.Auto;
            style.bottom = place.Foot.TryGet(out VerticalPanelUnits foot) ? screen.Height.Value - foot.Value : StyleKeyword.Auto;
            if (!isAsPrinted && _picture.TryGet(out FailCardPicture? picture))
            {
                Print(picture, place);
            }
        }

        private static bool IsInOneRow(FailCardForm form) => form is FailCardForm.Upright or FailCardForm.Sideways or FailCardForm.Wide;

        private void Print(FailCardPicture picture, FailCardPlace place)
        {
            SetForm(place.Form);
            RescueMeasures measures = RescueMeasures.For(place.Form);
            var choices = new List<VisualElement> { PlayAgain(picture, measures) };
            choices.AddRange(picture.Rescues.Select(rescue => ChoiceFor(rescue, measures)));
            VisualElement head = Classed.Box(
                StyleNames.RescueHead,
                Classed.Box(StyleNames.RescueWords, PaperText.Print(StyleNames.RescueTitle, _title), PaperText.Print(StyleNames.RescueWhy, picture.Why.Or(string.Empty))));
            VisualElement end = EndOf(picture, measures);
            Face.Clear();
            Face.Add(head);
            switch (PlaceFor(choices.Count, place.Form))
            {
                case PlaceOfTheEnd.BesideTheWords:
                    end.AddToClassList(StyleNames.RescueEndAbove);
                    head.Add(end);
                    AddRows(choices, place);
                    break;
                case PlaceOfTheEnd.InTheFourthPlace:
                    end.AddToClassList(StyleNames.RescueEndBeside);
                    SetSize(end, measures);
                    choices.Add(end);
                    AddRows(choices, place);
                    break;
                case PlaceOfTheEnd.UnderTheChoices:
                    end.AddToClassList(StyleNames.RescueEndUnder);
                    AddRows(choices, place);
                    Face.Add(end);
                    break;
                default:
                    throw new InvalidOperationException("The player's gold and the way out have no such place on the card.");
            }
        }

        private void SetForm(FailCardForm form)
        {
            EnableInClassList(StyleNames.RescueAcross, IsInOneRow(form));
            EnableInClassList(StyleNames.RescueAbreast, form is FailCardForm.Split or FailCardForm.Tall);
            EnableInClassList(StyleNames.RescueSplit, form == FailCardForm.Split);
            EnableInClassList(StyleNames.RescueSideways, form == FailCardForm.Sideways);
        }

        private static PlaceOfTheEnd PlaceFor(int choices, FailCardForm form) =>
            choices == 3 ? PlaceOfTheEnd.InTheFourthPlace
            : IsInOneRow(form) ? PlaceOfTheEnd.BesideTheWords
            : PlaceOfTheEnd.UnderTheChoices;

        /// <summary>Two choices to a row, or all in one; on the open upright window the fold runs between the second and the third.</summary>
        private void AddRows(List<VisualElement> choices, FailCardPlace place)
        {
            int abreast = IsInOneRow(place.Form) ? choices.Count : 2;
            for (int first = 0; first < choices.Count; first += abreast)
            {
                VisualElement[] together = choices.Skip(first).Take(abreast).ToArray();
                for (int at = 1; at < together.Length; at++)
                {
                    together[at].AddToClassList(StyleNames.RescueNext);
                    together[at].EnableInClassList(StyleNames.RescuePastTheFold, at == 2 && place.Form == FailCardForm.Upright);
                }

                VisualElement row = Classed.Box(StyleNames.RescueRow, together);
                if (first == 0)
                {
                    row.style.marginTop = place.UnderTheWords.Value;
                }

                Face.Add(row);
            }
        }

        private VisualElement PlayAgain(FailCardPicture picture, RescueMeasures measures)
        {
            PlateButton plate = Choice(StyleNames.RescueAgain, PlateTone.Accent, measures, canTake: true, _presses.PlayAgain);
            plate.Face.Add(Classed.Box(StyleNames.RescueArt, new RetryArrowFigure(_ink, measures.ArrowScale)));
            plate.Face.Add(PaperText.Print(StyleNames.ButtonLabel, picture.Retry));
            plate.Face.Add(PaperText.Print(StyleNames.RescueCost, picture.RetryCost));

            return plate;
        }

        private VisualElement ChoiceFor(RescuePicture rescue, RescueMeasures measures) => rescue switch
        {
            RescuePicture.OneMoreBay bay => OneMoreBay(bay, measures),
            RescuePicture.Rewind rewind => Rewind(rewind, measures),
            RescuePicture.WatchAnAd ad => WatchAnAd(ad, measures),
            _ => throw new ArgumentOutOfRangeException(nameof(rescue), "The fail card has no choice for this kind of rescue."),
        };

        private VisualElement OneMoreBay(RescuePicture.OneMoreBay bay, RescueMeasures measures)
        {
            PlateButton plate = Choice(StyleNames.RescueBay, PlateTone.Raised, measures, bay.CanTake, _presses.TakeTheBay);
            plate.Face.Add(Classed.Box(StyleNames.RescueArt, new OneMoreBayFigure(_ink, bay, measures)));
            foreach (Label price in PriceOf(bay.Terms))
            {
                plate.Face.Add(price);
            }

            return plate;
        }

        private VisualElement WatchAnAd(RescuePicture.WatchAnAd ad, RescueMeasures measures)
        {
            PlateButton plate = Choice(StyleNames.RescueAd, PlateTone.Raised, measures, ad.CanTake, _presses.WatchTheAd);
            plate.Face.Add(Classed.Box(StyleNames.RescueArt, new AdBoardFigure(_ink, ad, measures.BoardScale)));
            plate.Face.Add(PaperText.Print(StyleNames.RescueCost, ad.Brings));

            return plate;
        }

        /// <summary>A flat bed with a plate for each length lying across it.</summary>
        private VisualElement Rewind(RescuePicture.Rewind rewind, RescueMeasures measures)
        {
            var bed = new PlateFace(PlateOutline.Cut(10)) { pickingMode = PickingMode.Ignore };
            bed.AddToClassList(StyleNames.RescueBed);
            VisualElement[] lengths = rewind.Lengths.Select(length => LengthPlate(length, rewind.CanTake)).ToArray();
            foreach (VisualElement next in lengths.Skip(1))
            {
                next.AddToClassList(StyleNames.RescueNext);
            }

            VisualElement choice = Classed.Box(
                StyleNames.RescueRewind,
                bed,
                Classed.Box(StyleNames.RescueArt, new BackOutFigure(_ink, rewind, measures)),
                PaperText.Print(StyleNames.RescueMovesBack, rewind.MovesBack),
                Classed.Box(StyleNames.RescueLengths, lengths),
                Classed.Box(StyleNames.RescuePrice, PriceOf(rewind.Terms)));
            choice.EnableInClassList(StyleNames.RescueDull, !rewind.CanTake);
            SetSize(choice, measures);

            return choice;
        }

        private VisualElement LengthPlate(RewindLengthPicture length, bool canTake)
        {
            PlateButton plate = Plate(chamfer: 6, depth: 5, PlateTone.Raised, canTake, () => _presses.GoBack(length.Moves));
            plate.AddToClassList(StyleNames.RescueLength);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(PaperText.Print(StyleNames.ButtonLabel, length.Label));

            return plate;
        }

        private static Label[] PriceOf(RescueTerms terms)
        {
            switch (terms)
            {
                case RescueTerms.Free free:
                    return new[] { PaperText.Print(StyleNames.RescueCost, free.Words) };
                case RescueTerms.ForGold forGold:
                    Label price = PaperText.Print(StyleNames.RescueCost, forGold.Price);

                    return forGold.Worth.TryGet(out string? worth) ? new[] { price, PaperText.Print(StyleNames.RescueWorth, worth) } : new[] { price };
                default:
                    throw new ArgumentOutOfRangeException(nameof(terms), "The fail card has no print for this kind of terms.");
            }
        }

        /// <summary>The player's gold, while something on the card costs gold, and the way out.</summary>
        private VisualElement EndOf(FailCardPicture picture, RescueMeasures measures)
        {
            PlateButton wayOut = Plate(chamfer: 7, depth: 5, PlateTone.Raised, canTake: true, _presses.LeaveTheLevel);
            wayOut.AddToClassList(StyleNames.RescueWayOut);
            wayOut.AddToClassList(StyleNames.Press4);
            wayOut.Face.Add(PaperText.Print(StyleNames.ButtonLabel, picture.WayOut));
            if (!picture.Gold.TryGet(out string? gold))
            {
                wayOut.style.flexGrow = 1f;

                return Classed.Box(StyleNames.RescueEnd, wayOut);
            }

            wayOut.style.width = measures.Choice.x;

            return Classed.Box(StyleNames.RescueEnd, new Purse(_ink) { Gold = gold }, wayOut);
        }

        private static PlateButton Choice(string className, PlateTone tone, RescueMeasures measures, bool canTake, Action pressed)
        {
            PlateButton plate = Plate(chamfer: 10, depth: 7, tone, canTake, pressed);
            plate.AddToClassList(StyleNames.RescueChoice);
            plate.AddToClassList(StyleNames.Press6);
            plate.AddToClassList(className);
            plate.EnableInClassList(StyleNames.RescueDull, !canTake);
            SetSize(plate, measures);

            return plate;
        }

        /// <summary>A plate that takes a press, or one that only stands there.</summary>
        private static PlateButton Plate(int chamfer, int depth, PlateTone tone, bool canTake, Action pressed)
        {
            var plate = new PlateButton(chamfer, depth, canTake ? pressed : null);
            plate.SetTone(tone);
            if (!canTake)
            {
                plate.pickingMode = PickingMode.Ignore;
                plate.Face.pickingMode = PickingMode.Ignore;
            }

            return plate;
        }

        private static void SetSize(VisualElement choice, RescueMeasures measures)
        {
            choice.style.width = measures.Choice.x;
            choice.style.height = measures.Choice.y;
        }
    }
}
