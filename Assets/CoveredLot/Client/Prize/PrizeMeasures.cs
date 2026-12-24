using System;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// What differs on a prize's card from one total of days to the next, in units (docs/design-q198/pick/reward.html, "FIT", and
    /// reward.css): the figure with its words, the days punched into the ticket, and the board under it. What only the window
    /// changes is in the sheet.
    /// </summary>
    internal sealed class PrizeMeasures
    {
        /// <summary>How high digits and capitals are, for each unit of their size.</summary>
        private const float DigitHeight = 0.7f;
        private const float CapitalHeight = 0.72f;

        /// <summary>How much larger DAYS is set over SOLVED, so that it is as wide. The drawing has 1.535, as DAYS comes out narrower in its browser.</summary>
        private const float FirstWordShare = 1.505f;

        /// <summary>How far in the ink of DAYS begins, which counts where the words stand under the figure, at the ticket's left.</summary>
        private const float WordInset = 0.05f;

        private PrizeMeasures(LineMeasures figure, float words, bool wordsStandUnder, Option<HoleGrid> holes, BoardMeasures board)
        {
            Figure = figure;
            FirstWord = new LineMeasures(FirstWordShare * words, height: CapitalHeight, inset: 0f);
            SecondWord = new LineMeasures(words, height: CapitalHeight, inset: 0f);
            BothWords = new LineMeasures(words, height: CapitalHeight, inset: WordInset);
            WordsStandUnder = wordsStandUnder;
            Holes = holes;
            Board = board;
        }

        public LineMeasures Figure { get; }

        /// <summary>
        /// Whether the words stand in one line under the figure: on a ticket that lies open, and where a figure of three digits is
        /// as wide as the ticket. Else they stand beside it, the one over the other, and fill the line with it.
        /// </summary>
        public bool WordsStandUnder { get; }

        /// <summary>DAYS, beside the figure.</summary>
        public LineMeasures FirstWord { get; }

        /// <summary>SOLVED, under DAYS.</summary>
        public LineMeasures SecondWord { get; }

        /// <summary>DAYS SOLVED, under the figure.</summary>
        public LineMeasures BothWords { get; }

        /// <summary>Where the holes for the days lie; None where the figure leaves them no room.</summary>
        public Option<HoleGrid> Holes { get; }

        public BoardMeasures Board { get; }

        /// <param name="window">The window the card is printed for.</param>
        /// <param name="ground">The ground the prize gives.</param>
        /// <param name="days">How many days gave it, each a hole.</param>
        public static PrizeMeasures For(WindowShape window, LotSkin ground, int days)
        {
            bool liesOpen = window.Ticket is TicketForm.Square or TicketForm.Wide;
            bool hasThreeDigits = PrizeTotals.Pick(ground, week: false, month: false, hundred: true, year: true);
            var figure = new LineMeasures(
                FigureIn(window, ground), height: DigitHeight, inset: PrizeTotals.Pick(ground, week: 0.062f, month: 0.045f, hundred: 0.082f, year: 0.045f));
            return new PrizeMeasures(
                figure, WordsIn(window, ground), wordsStandUnder: liesOpen || hasThreeDigits, HolesIn(window, ground, days), BoardMeasures.For(window, ground));
        }

        /// <summary>The figure's size: on an open ticket as wide as the column of print, but for the 7, which is higher than the others instead.</summary>
        private static float FigureIn(WindowShape window, LotSkin ground) => window.Ticket switch
        {
            TicketForm.Phone or TicketForm.Split => PrizeTotals.Pick(ground, week: 114f, month: 98f, hundred: 121.6f, year: 118.6f),
            TicketForm.Tall => PrizeTotals.Pick(ground, week: 131f, month: 111f, hundred: 139.4f, year: 136f),
            TicketForm.Square or TicketForm.Wide => ColumnIn(window) / PrizeTotals.Pick(ground, week: 1.26f, month: 1.527f, hundred: 2.266f, year: 2.323f),
            _ => throw NotMeasured(window),
        };

        /// <summary>The size of SOLVED, or of both words in one line.</summary>
        private static float WordsIn(WindowShape window, LotSkin ground) => window.Ticket switch
        {
            TicketForm.Phone => PrizeTotals.Pick(ground, week: 36f, month: 23f, hundred: 33f, year: 33f),
            TicketForm.Split => PrizeTotals.Pick(ground, week: 36f, month: 26.5f, hundred: 33f, year: 33f),
            TicketForm.Tall => PrizeTotals.Pick(ground, week: 41.4f, month: 39f, hundred: 37.8f, year: 37.8f),
            TicketForm.Square or TicketForm.Wide => ColumnIn(window) / 8.37f,
            _ => throw NotMeasured(window),
        };

        private static Option<HoleGrid> HolesIn(WindowShape window, LotSkin ground, int days)
        {
            Option<HoleGrid> none = Option.None<HoleGrid>();
            float column = ColumnIn(window);
            return window.Ticket switch
            {
                TicketForm.Phone => PrizeTotals.Pick(ground, week: Rows(276f, 7, hole: 22f, step: 22f), month: Rows(276f, 15, hole: 13f, step: 19f), hundred: none, year: none),
                TicketForm.Split => PrizeTotals.Pick(ground, week: Rows(276f, 7, hole: 22f, step: 22f), month: Rows(300f, 15, hole: 14f, step: 19.5f), hundred: none, year: none),
                TicketForm.Tall => PrizeTotals.Pick(ground, week: Rows(316f, 7, hole: 25f, step: 25f), month: Rows(384f, 30, hole: 9f, step: 9f), hundred: none, year: none),
                TicketForm.Square when window.FoldsAcrossTheMiddle => PrizeTotals.Pick(
                    ground,
                    week: Rows(column, 7, hole: 39f, step: 39f),
                    month: Rows(column, 10, hole: 27f, step: 36f),
                    hundred: Rows(column, 20, hole: 12f, step: 17.8f),
                    year: Rows(column, 30, hole: 7.8f, step: 11.8f)),
                TicketForm.Square => PrizeTotals.Pick(
                    ground,
                    week: Rows(column, 7, hole: 36f, step: 36f),
                    month: Rows(column, 10, hole: 25f, step: 33f),
                    hundred: Rows(column, 20, hole: 11f, step: 16.4f),
                    year: Rows(column, 30, hole: 7.2f, step: 10.9f)),
                TicketForm.Wide => PrizeTotals.Pick(
                    ground,
                    week: Rows(column, 7, hole: 40f, step: 40f),
                    month: Rows(column, 10, hole: 27f, step: 37f),
                    hundred: Rows(column, 20, hole: 12.4f, step: 18.3f),
                    year: Rows(column, 30, hole: 8f, step: 12.1f)),
                _ => throw NotMeasured(window),
            };

            Option<HoleGrid> Rows(float width, int inARow, float hole, float step) => Option.Some(HoleGrid.Filling(width, days, inARow, hole, step));
        }

        /// <summary>How wide the column of print is on an open ticket.</summary>
        private static float ColumnIn(WindowShape window) => window.Ticket == TicketForm.Wide ? 360f : window.FoldsAcrossTheMiddle ? 350f : 322f;

        private static ArgumentOutOfRangeException NotMeasured(WindowShape window) =>
            new(nameof(window), window.Ticket, "No card is measured for this ticket.");
    }
}
