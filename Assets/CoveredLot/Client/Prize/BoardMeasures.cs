using System;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Shop;
using UnityEngine;

namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// The measures of the board that hangs from a prize's ticket, in units (docs/design-q198/pick/reward.html, "FIT"): a slab
    /// with a head for the ground's name over a small lot, which has the more cells the larger the window is.
    /// </summary>
    internal sealed class BoardMeasures
    {
        /// <summary>
        /// How far the board's hard shadow falls to the right and down, in the ropes' units: on the paper it hangs before, and
        /// on the ground, which is further back.
        /// </summary>
        private static readonly Vector2 ShadowOnPaper = new(8f, 10f);
        private static readonly Vector2 ShadowOnTheGround = new(5f, 13f);

        private BoardMeasures()
        {
        }

        /// <summary>The cells of the lot on the board.</summary>
        public LotCells Cells { get; private set; }

        /// <summary>The side of one of them.</summary>
        public float Cell { get; private set; }

        /// <summary>How high the head over the lot is.</summary>
        public float Head { get; private set; }

        /// <summary>How far under the board's upper edge the middles of the two holes for its ropes lie.</summary>
        public float Holes { get; private set; }

        /// <summary>How far under it the middle of the ground's name lies.</summary>
        public float Name { get; private set; }

        /// <summary>The size the name is set in.</summary>
        public float NameSize { get; private set; }

        /// <summary>How thick the board is, seen under it.</summary>
        public float Thickness { get; private set; }

        /// <summary>The size of a unit of the drawing that the ropes, the eyelets and the holes have in common with the league's tags.</summary>
        public float Unit { get; private set; }

        /// <summary>How far each of the two eyelets in the paper is from the middle between them, from which every place is told.</summary>
        public float Eyelet { get; private set; }

        /// <summary>From the eyelets down to the board's upper edge.</summary>
        public float Drop { get; private set; }

        /// <summary>How far the board swings about the middle between the eyelets, in degrees clockwise.</summary>
        public float Turn { get; private set; }

        /// <summary>What the board hangs before: the ground under a phone's ticket, or the free half of a larger one.</summary>
        public TagBehind Behind { get; private set; }

        public GoldMeasures Gold { get; private set; }

        /// <summary>The board's top.</summary>
        public Vector2 Size => LotOn(Vector2.zero).SizeFor(Cells) + new Vector2(0f, Head);

        public Vector2 Shadow => (Behind == TagBehind.Paper ? ShadowOnPaper : ShadowOnTheGround) * Unit;

        /// <summary>From the eyelets down to the foot of the board's shadow.</summary>
        public float Reach => Drop + Size.y + Thickness + Shadow.y;

        /// <summary>The place of the lot on a board with this upper left corner: under the head, with the rim of a lot on a ticket.</summary>
        public LotPlace LotOn(Vector2 board) => LotPlace.OnPaper(board + new Vector2(0f, Head), Cell);

        public static BoardMeasures For(WindowShape window, LotSkin ground) => window.Ticket switch
        {
            TicketForm.Phone => OnAPhone(ground),
            TicketForm.Split => OnASplitScreen(ground),
            TicketForm.Tall => OnATallWindow(ground),
            TicketForm.Square => window.FoldsAcrossTheMiddle ? OnASquareWindowHeldSideways(ground) : OnASquareWindow(ground),
            TicketForm.Wide => OnAWideWindow(ground),
            _ => throw new ArgumentOutOfRangeException(nameof(window), window.Ticket, "No board is measured for this ticket."),
        };

        private static BoardMeasures OnAPhone(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 6, down: 5),
            Cell = 50f,
            Head = 46f,
            Holes = 24f,
            Name = 24f,
            NameSize = SizeOfTheName(ground, 44f),
            Thickness = 15f,
            Unit = 0.6f,
            Eyelet = 139f,
            Drop = 24f,
            Turn = 1.6f,
            Behind = TagBehind.Ground,
            Gold = GoldUnderAPhonesTicket(ground, coin: PrizeTotals.Pick(ground, week: 31f, month: 31f, hundred: 28f, year: 25f)),
        };

        /// <summary>The ticket of thirty days is wider here than the others, and its board with it.</summary>
        private static BoardMeasures OnASplitScreen(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 7, down: 5),
            Cell = PrizeTotals.Pick(ground, week: 44f, month: 46f, hundred: 44f, year: 44f),
            Head = 45f,
            Holes = 23.5f,
            Name = 23.5f,
            NameSize = SizeOfTheName(ground, 43f),
            Thickness = 14f,
            Unit = 0.6f,
            Eyelet = PrizeTotals.Pick(ground, week: 139f, month: 150f, hundred: 139f, year: 139f),
            Drop = 23f,
            Turn = 1.6f,
            Behind = TagBehind.Ground,
            Gold = GoldUnderAPhonesTicket(ground, coin: PrizeTotals.Pick(ground, week: 30f, month: 30f, hundred: 27f, year: 24f)),
        };

        /// <summary>The same here.</summary>
        private static BoardMeasures OnATallWindow(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 8, down: 5),
            Cell = PrizeTotals.Pick(ground, week: 45f, month: 52f, hundred: 45f, year: 45f),
            Head = 49f,
            Holes = 25.5f,
            Name = 25.5f,
            NameSize = SizeOfTheName(ground, 47f),
            Thickness = 16f,
            Unit = 0.64f,
            Eyelet = PrizeTotals.Pick(ground, week: 158f, month: 192f, hundred: 158f, year: 158f),
            Drop = 26f,
            Turn = 1.4f,
            Behind = TagBehind.Ground,
            Gold = GoldOnATallWindow(ground),
        };

        private static BoardMeasures OnASquareWindow(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 6, down: 9),
            Cell = 51.5f,
            Head = 98f,
            Holes = 23f,
            Name = 63.5f,
            NameSize = SizeOfTheName(ground, 53f),
            Thickness = 20f,
            Unit = 0.8f,
            Eyelet = 135f,
            Drop = 42f,
            Turn = 0.7f,
            Behind = TagBehind.Paper,
            Gold = GoldOnASquareWindow(ground, coin: PrizeTotals.Pick(ground, week: 49f, month: 49f, hundred: 43f, year: 37f)),
        };

        private static BoardMeasures OnASquareWindowHeldSideways(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 6, down: 9),
            Cell = 53f,
            Head = 98f,
            Holes = 23f,
            Name = 63.5f,
            NameSize = SizeOfTheName(ground, 54f),
            Thickness = 20f,
            Unit = 0.8f,
            Eyelet = 140f,
            Drop = 42f,
            Turn = 0.7f,
            Behind = TagBehind.Paper,
            Gold = GoldOnASquareWindow(ground, coin: PrizeTotals.Pick(ground, week: 50f, month: 50f, hundred: 44f, year: 38f)),
        };

        private static BoardMeasures OnAWideWindow(LotSkin ground) => new()
        {
            Cells = new LotCells(across: 12, down: 8),
            Cell = 61f,
            Head = 90f,
            Holes = 46f,
            Name = 46f,
            NameSize = SizeOfTheName(ground, 74f),
            Thickness = 24f,
            Unit = 1f,
            Eyelet = 344f,
            Drop = 44f,
            Turn = 0.6f,
            Behind = TagBehind.Paper,
            Gold = new GoldMeasures(
                coin: PrizeTotals.Pick(ground, week: 58f, month: 58f, hundred: 51f, year: 45f), coinsAt: new Vector2(24f, 70f), tag: 56f, tagAt: new Vector2(-9f, 14f)),
        };

        /// <summary>The names are about as wide as each other: COBBLE and MARBLE are wider words than the others, and set smaller.</summary>
        private static float SizeOfTheName(LotSkin ground, float usual) => usual * PrizeTotals.Pick(ground, week: 0.95f, month: 1f, hundred: 0.92f, year: 1f);

        /// <summary>On a phone and a split screen the larger a sum is, the lower its tag.</summary>
        private static GoldMeasures GoldUnderAPhonesTicket(LotSkin ground, float coin)
        {
            var usual = new GoldMeasures(coin, coinsAt: new Vector2(13f, 45f), tag: 34f, tagAt: new Vector2(-8f, 8f));
            return PrizeTotals.Pick(
                ground,
                week: usual,
                month: usual,
                hundred: new GoldMeasures(coin, coinsAt: new Vector2(13f, 39f), tag: 30f, tagAt: new Vector2(-11f, 8f)),
                year: new GoldMeasures(coin, coinsAt: new Vector2(13f, 37f), tag: 28f, tagAt: new Vector2(-11f, 8f)));
        }

        private static GoldMeasures GoldOnATallWindow(LotSkin ground)
        {
            var usual = new GoldMeasures(coin: 34f, coinsAt: new Vector2(13f, 50f), tag: 38f, tagAt: new Vector2(-8f, 8f));
            return PrizeTotals.Pick(ground, week: usual, month: usual, hundred: Large(coin: 31f), year: Large(coin: 27f));

            GoldMeasures Large(float coin) => new(coin, coinsAt: new Vector2(13f, 45f), tag: 34f, tagAt: new Vector2(-11f, 8f));
        }

        private static GoldMeasures GoldOnASquareWindow(LotSkin ground, float coin)
        {
            var usual = new GoldMeasures(coin, coinsAt: new Vector2(22f, 60f), tag: 48f, tagAt: new Vector2(-8f, 7f));
            var large = new GoldMeasures(coin, coinsAt: new Vector2(22f, 52f), tag: 43f, tagAt: new Vector2(-8f, 4f));
            return PrizeTotals.Pick(ground, week: usual, month: usual, hundred: large, year: large);
        }
    }
}
