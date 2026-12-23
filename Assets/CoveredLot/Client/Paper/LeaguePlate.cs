using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The plate on the Daily Lot's page that opens the league (docs/design-q198/pick/daily.html): the player's place in the
    /// week, their points and what the day's lot brought them. To a player who does not know the league yet it gives its name
    /// alone, with a badge.
    /// </summary>
    public sealed class LeaguePlate : PlateButton
    {
        private LeaguePlate(int chamfer, int depth, string press, Action pressed)
            : base(chamfer, depth, pressed)
        {
            AddToClassList(StyleNames.LeaguePlate);
            AddToClassList(press);
            SetTone(PlateTone.Dark);
        }

        /// <summary>The plate as this window has it: beside PLAY on a square or a wide window and as high, and else lower, over it.</summary>
        public static LeaguePlate In(WindowShape window, LeaguePlatePicture picture, Action pressed)
        {
            bool isBesidePlay = window.Ticket is TicketForm.Square or TicketForm.Wide;
            LeaguePlate plate = isBesidePlay
                ? new LeaguePlate(chamfer: 10, depth: 7, StyleNames.Press6, pressed)
                : new LeaguePlate(chamfer: 8, depth: 5, StyleNames.Press5, pressed);
            plate.Print(picture, chevronSize: isBesidePlay ? 20f : 18f);
            return plate;
        }

        private void Print(LeaguePlatePicture picture, float chevronSize)
        {
            Face.Add(picture.Place.TryGet(out PlacePicture? place) ? StandingOf(picture, place) : PaperText.Print(StyleNames.LeaguePlateName, picture.Title));
            Face.Add(Classed.Element(StyleNames.Spacer, PickingMode.Ignore));
            if (picture.Gained.TryGet(out string? gained))
            {
                Face.Add(PaperText.Print(StyleNames.LeaguePlateGained, gained));
            }

            if (picture.Place.HasValue)
            {
                Face.Add(PaperText.Print(StyleNames.LeaguePlatePoints, picture.Points));
            }

            Face.Add(new IconFigure(Icon.Chevron, chevronSize, 2.3f, IconStroke.Round));
            if (picture.Badge.TryGet(out string? badge))
            {
                Add(PaperText.Print(StyleNames.LeaguePlateBadge, badge));
            }
        }

        /// <summary>The league's name in small print over the player's place, "4TH" "OF 30".</summary>
        private static VisualElement StandingOf(LeaguePlatePicture picture, PlacePicture place) => Classed.Box(
            StyleNames.LeaguePlateStanding,
            PaperText.Print(StyleNames.LeaguePlateTitle, picture.Title),
            Classed.Box(
                StyleNames.LeaguePlatePlace,
                PaperText.Print(StyleNames.LeaguePlateNumber, place.Whole),
                PaperText.Print(StyleNames.LeaguePlateOf, place.Of)));
    }
}
