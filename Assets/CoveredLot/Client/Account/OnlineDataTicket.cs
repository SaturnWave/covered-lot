using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Account
{
    /// <summary>
    /// The ticket of the slip about the player's online data. Its head says what the slip asks or tells, and under the tear line
    /// lie two stubs: what the servers hold of the player, a league's tag, a duel and seven days, and what stays on the phone, a
    /// level and gold. While the slip asks, the first stub is torn off and leans away from the ticket; once the data is gone it
    /// is not there any more; and without an answer it is a part of the ticket as before.
    /// </summary>
    internal sealed class OnlineDataTicket : VisualElement
    {
        private const int DaysInARow = 7;

        /// <summary>The stars of the level on the phone's stub, all won, and the line round one on its square of 24 units.</summary>
        private const int Stars = 3;
        private const float StarStroke = 1.8f;

        /// <summary>The two stacks of gold beside it.</summary>
        private static readonly ReadOnlyArray<int> Gold = ReadOnlyArray.Of(5, 3);

        private readonly Ink _ink;
        private readonly TicketForm _form;

        public OnlineDataTicket(Ink ink, OnlineDataSlipPicture slip, TicketForm form)
        {
            _ink = ink;
            _form = form;
            AddToClassList(StyleNames.DataTicket);
            pickingMode = PickingMode.Ignore;
            if (slip.Servers == ServersStub.LeansAway)
            {
                Add(StubTornOff(slip));
            }

            Add(PaperOf(slip));
        }

        private bool IsLarge => _form is TicketForm.Square or TicketForm.Wide;

        private TicketPaper StubTornOff(OnlineDataSlipPicture slip)
        {
            VisualElement stub = OnlineStubOf(slip);
            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.DataAway) { IsAStubTornOff = true, Foot = PaperEdge.Square };
            paper.Add(stub);
            paper.MakeOf(stub);

            return paper;
        }

        /// <summary>The ticket itself. Where the two stubs meet under its head it has no hole.</summary>
        private TicketPaper PaperOf(OnlineDataSlipPicture slip)
        {
            bool isWhole = slip.Servers == ServersStub.IsWhole;
            VisualElement head = HeadOf(slip);
            VisualElement online = isWhole ? OnlineStubOf(slip) : Classed.Element(StyleNames.DataStub, PickingMode.Ignore);
            VisualElement onThePhone = PhoneStubOf(slip);

            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.DataPaper) { Foot = PaperEdge.Square, NotchesInside = false };
            paper.Add(head);
            paper.Add(Classed.Box(StyleNames.DataStubs, online, onThePhone));
            if (isWhole)
            {
                paper.MakeOf(head, online, onThePhone);
            }
            else
            {
                paper.MakeOf(head, onThePhone);
                paper.LeaveOut(online, MissingStub.TornOut);
            }

            return paper;
        }

        private VisualElement HeadOf(OnlineDataSlipPicture slip)
        {
            VisualElement head = Classed.Box(
                StyleNames.DataHead,
                PaperText.Print(StyleNames.SlipHeading, slip.Heading),
                PaperText.Lines(StyleNames.DataSentence, IsLarge ? ReadOnlyArray.Of(slip.WholeSentence) : slip.Sentence));
            for (int index = 0; index < slip.Lines.Count; index++)
            {
                Label line = PaperText.Print(StyleNames.DataLine, slip.Lines[index]);
                line.EnableInClassList(StyleNames.DataLineNext, index > 0);
                line.EnableInClassList(StyleNames.DataLineOn, index > 0 && slip.LinesRunOn);
                head.Add(line);
            }

            return head;
        }

        /// <summary>What the servers hold: a tag of the league, a duel, and the days of the Daily Lot.</summary>
        private VisualElement OnlineStubOf(OnlineDataSlipPicture slip)
        {
            VisualElement duel = Classed.Box(
                StyleNames.DataDuel,
                PaperText.Print(StyleNames.DataBays, slip.MyBays),
                PaperText.Print(StyleNames.DataTo, slip.To),
                PaperText.Print(StyleNames.DataBays, slip.TheirBays));
            VisualElement days = Classed.Element(StyleNames.DataDays, PickingMode.Ignore);
            for (int day = 0; day < DaysInARow; day++)
            {
                HoleFigure hole = HoleFigure.Small(_ink);
                hole.Show(DayHole.Punched);
                days.Add(hole);
            }

            var tag = new PlaceTag(slip.Tag, For(phone: 26f, tall: 30f, large: 38f));

            return StubOf(Classed.Box(StyleNames.DataThings, tag, duel, days), slip.Goes);
        }

        /// <summary>What stays: a level passed, on its plate from the list, and gold.</summary>
        private VisualElement PhoneStubOf(OnlineDataSlipPicture slip)
        {
            VisualElement stars = Classed.Element(StyleNames.DataStars, PickingMode.Ignore);
            for (int each = 0; each < Stars; each++)
            {
                var star = new StarFigure(StarStroke, LineJoin.Miter);
                star.Show(won: true);
                stars.Add(star);
            }

            var level = new PlateButton(chamfer: For(phone: 8, tall: 9, large: 12), depth: For(phone: 6, tall: 7, large: 8), clicked: null);
            level.SetTone(PlateTone.Dark);
            level.AddToClassList(StyleNames.DataLevel);
            level.Face.Add(PaperText.Print(StyleNames.DataLevelNumber, slip.Level));
            level.Face.Add(stars);

            var gold = new CoinsFigure(_ink, Gold, For(phone: 35f, tall: 41f, large: 56f));
            gold.AddToClassList(StyleNames.DataGold);

            VisualElement stub = StubOf(Classed.Box(StyleNames.DataThings, level, gold), slip.Stays);
            stub.AddToClassList(StyleNames.DataStays);

            return stub;
        }

        private static VisualElement StubOf(VisualElement things, Option<string> sentence)
        {
            VisualElement stub = Classed.Box(StyleNames.DataStub, things);
            if (sentence.TryGet(out string? words))
            {
                stub.Add(PaperText.Balanced(StyleNames.DataSay, words));
            }

            return stub;
        }

        /// <summary>The one of these that the window's ticket has: a phone's, a tall window's, or the large one of a square or a wide window.</summary>
        private T For<T>(T phone, T tall, T large) => _form switch
        {
            TicketForm.Phone or TicketForm.Split => phone,
            TicketForm.Tall => tall,
            TicketForm.Square or TicketForm.Wide => large,
            _ => throw new ArgumentOutOfRangeException(nameof(_form), _form, "The ticket has no size for this window."),
        };
    }
}
