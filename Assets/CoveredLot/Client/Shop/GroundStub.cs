using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The stub of the Daily Lot's ticket that lies on one of its grounds, turned a little (docs/design-q198/pick/shop.css,
    /// ".stub"): over its tear line the days that give the ground, each a hole or the place of one, and under it how many the
    /// player has and how many are still to come, or the stamp once the ground is theirs.
    /// </summary>
    internal static class GroundStub
    {
        /// <summary>The days that stand in one row, whose holes the sheet has larger.</summary>
        private const int AWeek = 7;

        /// <param name="yard">The ground it lies on, which its holes show.</param>
        public static VisualElement On(Yard yard, Ink ink, GroundStubPicture stub)
        {
            var paper = new TicketPaper(ink, PaperCut.OnAGround, StyleNames.GroundStub);
            paper.EnableInClassList(StyleNames.GroundWeek, stub.Days == AWeek);
            paper.EnableInClassList(StyleNames.GroundEarned, stub is GroundStubPicture.Earned);
            VisualElement tells = Classed.Box(StyleNames.GroundTells, WhatItSays(stub));
            if (HolesIn(stub).TryGet(out int punched))
            {
                VisualElement days = Classed.Box(StyleNames.GroundDays, new DayHoles(ink, yard, punched, stub.Days));
                paper.Add(days);
                paper.Add(tells);
                paper.MakeOf(days, tells);
            }
            else
            {
                paper.AddToClassList(StyleNames.GroundStampedAlone);
                paper.Add(tells);
                paper.MakeOf(tells);
            }

            return paper;
        }

        /// <summary>How many holes are punched in it; None for a stub that has none: under a hundred of them, or a year's, the stamp has no room.</summary>
        private static Option<int> HolesIn(GroundStubPicture stub) => stub switch
        {
            GroundStubPicture.StillToCome toCome => Option.Some(toCome.Solved),
            GroundStubPicture.Earned => stub.Days <= DayHoles.Thirty ? Option.Some(stub.Days) : Option.None<int>(),
            _ => throw new ArgumentOutOfRangeException(nameof(stub), "The stub has no holes for these days."),
        };

        private static VisualElement WhatItSays(GroundStubPicture stub) => stub switch
        {
            GroundStubPicture.StillToCome toCome => Classed.Box(
                StyleNames.GroundHave,
                PaperText.Print(StyleNames.GroundHaveWords, toCome.Have),
                PaperText.Print(StyleNames.GroundHaveWords, toCome.ToGo)),
            GroundStubPicture.Earned earned => new FittedBox(
                StyleNames.GroundStampPlace,
                Classed.Box(StyleNames.GroundStamp, StampFigure.Saying(earned.Stamp, earned.Reach))),
            _ => throw new ArgumentOutOfRangeException(nameof(stub), "The stub has no words for these days."),
        };
    }
}
