using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The league's sheet while there is no table on it (docs/design-q198/pick/league.html, "waiting"). Before the player's
    /// first Daily Lot of a period it says what the period starts with, the day's lot lying on it under its tarp, over the
    /// plate that leads there. While the table is still to come it is blank, and runs off the window's foot as the table's
    /// own does.
    /// </summary>
    public sealed class LeagueStart : VisualElement
    {
        private readonly Ink _ink;
        private readonly LeaguePicture _league;
        private readonly WindowShape _window;

        /// <summary>The large words at the head of the sheet's open part.</summary>
        private readonly VisualElement _words = Classed.Element(StyleNames.LeagueStartWords, PickingMode.Ignore);

        private LeagueStart(Ink ink, LeaguePicture league, WindowShape window)
        {
            _ink = ink;
            _league = league;
            _window = window;
            AddToClassList(StyleNames.LeagueStart);
            pickingMode = PickingMode.Ignore;
        }

        private bool StandsBesideATicket => _window.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>The sheet that waits for the player's first Daily Lot of the period.</summary>
        /// <param name="play">What its plate does.</param>
        public static LeagueStart Waiting(Ink ink, LeaguePicture league, LeagueStartPicture start, WindowShape window, Action play)
        {
            var waiting = new LeagueStart(ink, league, window);
            foreach (string line in start.LinesOn(window.Ticket))
            {
                waiting.AddWord(line);
            }

            VisualElement group = PaperText.Sentence(StyleNames.LeagueStartGroup, start.Group);
            VisualElement ticket = Classed.Box(
                StyleNames.LeagueStartTicket,
                waiting.PaperWith(Classed.Box(StyleNames.LeagueStartPart, waiting._words, group), PaperEdge.Cut),
                new CoveredLotFigure(ink));
            WordPlate plate = WordPlate.High(play);
            plate.SetTone(PlateTone.Accent);
            plate.Word = start.Plate;
            waiting.Add(ticket);
            waiting.Add(plate);
            return waiting;
        }

        /// <summary>The sheet that waits for the table.</summary>
        public static LeagueStart Blank(Ink ink, LeaguePicture league, WindowShape window)
        {
            var blank = new LeagueStart(ink, league, window);
            blank.AddToClassList(StyleNames.LeagueStartBlank);
            blank.Add(Classed.Box(
                StyleNames.LeagueStartTicket,
                blank.PaperWith(Classed.Box(StyleNames.LeagueStartPart, blank._words), PaperEdge.Square)));
            return blank;
        }

        /// <summary>Adds a line in large print at the head of the sheet's open part.</summary>
        public void AddWord(string line) => _words.Add(LeaguePrint.Fitted(StyleNames.LeagueStartWord, line));

        /// <summary>
        /// The sheet with this open part: alone on it beside the player's own ticket, and between the period's days and the
        /// tags to win where they have none. A sheet that runs on shows no tags: they are under the window's foot.
        /// </summary>
        private TicketPaper PaperWith(VisualElement open, PaperEdge foot)
        {
            var parts = new List<VisualElement>();
            if (!StandsBesideATicket)
            {
                parts.Add(Classed.Box(StyleNames.LeagueHead, LeaguePrint.HeadOfASheet(_ink, _league)));
            }

            parts.Add(open);
            if (!StandsBesideATicket && foot == PaperEdge.Cut)
            {
                parts.Add(Classed.Box(StyleNames.LeagueFoot, LeaguePrint.TagsToWin(_league, _window)));
            }

            var paper = new TicketPaper(_ink, PaperCut.Sheet, StyleNames.LeaguePaper) { Foot = foot };
            foreach (VisualElement part in parts)
            {
                SprocketHoles.Punch(_ink, part);
                paper.Add(part);
            }

            paper.MakeOf(parts.ToArray());
            return paper;
        }
    }
}
