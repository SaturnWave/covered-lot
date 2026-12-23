using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's own row of the league's table: a red plate laid across the sheet (docs/design-q198/pick/league.html).
    /// Beside the player's own ticket, on a square or a wide window, it says what a row says; elsewhere it is large and says
    /// everything about them. A press on it opens the choice of their sign.
    /// </summary>
    public sealed class LeagueYouPlate : PlateButton
    {
        private const float SignSize = 20f;

        private LeagueYouPlate(int chamfer, int depth, string press, Action pressed, VisualElement print)
            : base(chamfer, depth, pressed)
        {
            AddToClassList(StyleNames.LeagueYou);
            AddToClassList(press);
            SetTone(PlateTone.Accent);
            Face.Add(print);
        }

        /// <summary>The player's plate as this window has it.</summary>
        public static LeagueYouPlate In(WindowShape window, LeagueYouPicture you, Action pressed) =>
            window.Ticket is TicketForm.Square or TicketForm.Wide
                ? new LeagueYouPlate(chamfer: 8, depth: 6, StyleNames.Press5, pressed, RowOf(you))
                : new LeagueYouPlate(chamfer: 10, depth: 7, StyleNames.Press6, pressed, PrintOf(you));

        private static VisualElement RowOf(LeagueYouPicture you)
        {
            VisualElement row = Classed.Box(
                StyleNames.LeagueYouRow,
                PaperText.Print(StyleNames.LeagueRowPlace, you.Place.Number),
                LeaguePrint.Sign(you.Sign, SignSize),
                PaperText.Print(StyleNames.LeagueYouWord, you.You));
            AddTag(row, you, height: 21f);
            row.Add(PaperText.Print(StyleNames.LeagueRowPoints, you.Points));
            return row;
        }

        private static VisualElement PrintOf(LeagueYouPicture you)
        {
            VisualElement who = Classed.Box(StyleNames.LeagueYouLine, PaperText.Print(StyleNames.LeagueYouWord, you.You));
            if (you.Sign.TryGet(out Icon sign))
            {
                who.Add(LeaguePrint.SignFigure(sign, SignSize));
            }

            AddTag(who, you, height: 22f);
            VisualElement place = Classed.Box(
                StyleNames.LeagueYouStand,
                LeaguePrint.Fitted(StyleNames.LeagueYouPlace, you.Place.Whole),
                PaperText.Print(StyleNames.LeagueYouOf, you.Place.Of));
            place.EnableInClassList(StyleNames.LeagueYouLong, you.Place.Number.Length > 1);
            VisualElement points = Classed.Box(
                StyleNames.LeagueYouPoints,
                PaperText.Print(StyleNames.LeagueYouFigure, you.Points),
                PaperText.Print(StyleNames.LeagueYouCaption, you.PointsWord));
            return Classed.Box(StyleNames.LeagueYouPrint, who, place, points);
        }

        private static void AddTag(VisualElement line, LeagueYouPicture you, float height)
        {
            if (you.Tag.TryGet(out PlaceTagPicture? tag))
            {
                line.Add(new PlaceTag(tag, height));
            }
        }
    }
}
