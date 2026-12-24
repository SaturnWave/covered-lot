using System.Collections.Generic;
using System.Linq;
using System;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Prize;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// How large everything on a prize's card is (Q229), for each of the four totals in each window the card was drawn in: as
    /// the boxes measured in the drawing's own pages have it (docs/design-q198/pick/reward.html), and as the lot on its board
    /// asks for.
    /// </summary>
    [HostileCulture]
    public sealed class PrizeMeasuresTests
    {
        /// <summary>How far a measure may lie from the drawing's, whose boxes were read in whole units.</summary>
        private const float Rounding = 0.75f;

        private static readonly LotSkin[] Grounds = { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass };

        /// <summary>The days that give each of them (Q103).</summary>
        private static readonly int[] Days = { 7, 30, 100, 365 };

        private static readonly Dictionary<string, WindowShape> Windows = PaperWindow.All.ToDictionary(window => window.ToString(), window => window.Shape);

        /// <summary>From the middle between the eyelets to the board's left end, and down to the foot of its top.</summary>
        private static IEnumerable<TestCaseData> DrawnBoards()
        {
            yield return new TestCaseData("phone", new[] { (160f, 340f), (160f, 340f), (160f, 340f), (160f, 340f) });
            yield return new TestCaseData("split", new[] { (163f, 306f), (170f, 316f), (163f, 306f), (163f, 306f) });
            yield return new TestCaseData("tablet-up", new[] { (189f, 318f), (218f, 356f), (189f, 318f), (189f, 318f) });
            yield return new TestCaseData("inner-up", new[] { (165f, 624f), (165f, 624f), (165f, 624f), (165f, 624f) });
            yield return new TestCaseData("inner-side", new[] { (170f, 638f), (170f, 638f), (170f, 638f), (170f, 638f) });
            yield return new TestCaseData("tablet-side", new[] { (378f, 646f), (378f, 646f), (378f, 646f), (378f, 646f) });
        }

        /// <summary>The pile of coins, how wide and how high it is, and how high the tag beside it is.</summary>
        private static IEnumerable<TestCaseData> DrawnGold()
        {
            yield return new TestCaseData("phone", new[] { (31f, 44f, 34f), (58f, 56f, 34f), (76f, 62f, 30f), (68f, 66f, 28f) });
            yield return new TestCaseData("split", new[] { (30f, 43f, 34f), (56f, 55f, 34f), (73f, 60f, 30f), (65f, 63f, 28f) });
            yield return new TestCaseData("tablet-up", new[] { (34f, 48f, 38f), (63f, 62f, 38f), (84f, 69f, 34f), (73f, 71f, 34f) });
            yield return new TestCaseData("inner-up", new[] { (49f, 70f, 48f), (91f, 89f, 48f), (117f, 95f, 43f), (101f, 97f, 43f) });
            yield return new TestCaseData("inner-side", new[] { (50f, 71f, 48f), (93f, 91f, 48f), (120f, 98f, 43f), (103f, 100f, 43f) });
            yield return new TestCaseData("tablet-side", new[] { (58f, 82f, 56f), (108f, 106f, 56f), (139f, 123f, 56f), (161f, 145f, 56f) });
        }

        /// <summary>How wide and high the holes stand together; no size at all where the ticket has none.</summary>
        private static IEnumerable<TestCaseData> DrawnHoles()
        {
            yield return new TestCaseData("phone", new[] { (276f, 22f), (276f, 32f), (0f, 0f), (0f, 0f) });
            yield return new TestCaseData("split", new[] { (276f, 22f), (300f, 34f), (0f, 0f), (0f, 0f) });
            yield return new TestCaseData("tablet-up", new[] { (316f, 25f), (384f, 9f), (0f, 0f), (0f, 0f) });
            yield return new TestCaseData("inner-up", new[] { (322.5f, 36f), (322.5f, 91f), (322.5f, 77f), (322.5f, 138f) });
            yield return new TestCaseData("inner-side", new[] { (350.5f, 39f), (350.5f, 99f), (350.5f, 83f), (350.5f, 149f) });
            yield return new TestCaseData("tablet-side", new[] { (360f, 40f), (360f, 101f), (360f, 86f), (360f, 153f) });
        }

        /// <summary>The figure's height, and the height of its words together, or of the one line under it.</summary>
        private static IEnumerable<TestCaseData> DrawnTallies()
        {
            yield return new TestCaseData("phone", new[] { (80f, 80f), (69f, 69f), (85f, 24f), (83f, 24f) });
            yield return new TestCaseData("split", new[] { (80f, 80f), (69f, 69f), (85f, 24f), (83f, 24f) });
            yield return new TestCaseData("tablet-up", new[] { (92f, 92f), (78f, 78f), (98f, 27f), (95f, 27f) });
            yield return new TestCaseData("inner-up", new[] { (179f, 28f), (148f, 28f), (99f, 28f), (97f, 28f) });
            yield return new TestCaseData("inner-side", new[] { (194f, 30f), (160f, 30f), (108f, 30f), (105f, 30f) });
            yield return new TestCaseData("tablet-side", new[] { (200f, 31f), (165f, 31f), (111f, 31f), (108f, 31f) });
        }

        [TestCaseSource(nameof(DrawnBoards))]
        public void The_board_is_as_large_as_it_is_drawn(string window, (float Left, float Foot)[] drawn)
        {
            ForEachGround(drawn, (ground, days, board) =>
            {
                BoardMeasures measures = PrizeMeasures.For(Windows[window], ground, days).Board;

                Assert.That(measures.Size.x / 2f, Is.EqualTo(board.Left).Within(Rounding), "to its left end on " + ground);
                Assert.That(measures.Drop + measures.Size.y, Is.EqualTo(board.Foot).Within(Rounding), "to its top's foot on " + ground);
            });
        }

        [TestCaseSource(nameof(DrawnGold))]
        public void The_gold_is_as_large_as_it_is_drawn(string window, (float Wide, float High, float Tag)[] drawn)
        {
            ForEachGround(drawn, (ground, days, gold) =>
            {
                WindowShape shape = Windows[window];
                GoldMeasures measures = PrizeMeasures.For(shape, ground, days).Board.Gold;
                int[] stacks = StacksOn(shape, ground);

                Assert.That(CoinPainter.WidthOf(stacks.Length, measures.Coin), Is.EqualTo(gold.Wide).Within(Rounding), "the pile's width on " + ground);
                Assert.That(
                    CoinPainter.HeightOf(stacks.Max(), measures.Coin) + (2f * CoinPainter.RoomRound * measures.Coin), Is.EqualTo(gold.High).Within(Rounding), "its height on " + ground);
                Assert.That(measures.Tag, Is.EqualTo(gold.Tag), "the tag's height on " + ground);
            });
        }

        [TestCaseSource(nameof(DrawnHoles))]
        public void Every_day_has_a_hole_where_the_ticket_has_the_room(string window, (float Wide, float High)[] drawn)
        {
            ForEachGround(drawn, (ground, days, holes) =>
            {
                bool isPunched = PrizeMeasures.For(Windows[window], ground, days).Holes.TryGet(out HoleGrid grid);

                Assert.That(isPunched, Is.EqualTo(holes.Wide > 0f), "whether the ticket is punched for " + ground);
                if (isPunched)
                {
                    Assert.That(grid.Count, Is.EqualTo(days), "the holes for " + ground);
                    Assert.That(grid.Width, Is.EqualTo(holes.Wide).Within(Rounding), "how wide they stand for " + ground);
                    Assert.That(grid.Height, Is.EqualTo(holes.High).Within(Rounding), "how high they stand for " + ground);
                    Assert.That(new[] { grid.Between, grid.Height > grid.Hole ? grid.BetweenRows : 1f }, Is.All.GreaterThan(1f - Rounding), "the paper between them for " + ground);
                }
            });
        }

        [TestCaseSource(nameof(DrawnTallies))]
        public void The_figure_and_its_words_are_as_high_as_they_are_drawn(string window, (float Figure, float Words)[] drawn)
        {
            ForEachGround(drawn, (ground, days, tally) =>
            {
                PrizeMeasures measures = PrizeMeasures.For(Windows[window], ground, days);

                Assert.That(measures.Figure.Height, Is.EqualTo(tally.Figure).Within(Rounding), "the figure for " + ground);
                if (measures.WordsStandUnder)
                {
                    Assert.That(measures.BothWords.Height, Is.EqualTo(tally.Words).Within(Rounding), "the line under it for " + ground);
                }
                else
                {
                    Assert.That(tally.Words, Is.EqualTo(tally.Figure), "the premise: the drawing's words beside the figure are as high as it");
                    Assert.That(measures.FirstWord.Height + measures.SecondWord.Height, Is.LessThan(measures.Figure.Height), "its two words, with room between them, for " + ground);
                }
            });
        }

        /// <summary>A phone's figure of three digits is as wide as its ticket, and on an open ticket every line is.</summary>
        [Test]
        public void The_words_stand_under_the_figure_where_it_leaves_them_no_room_beside_it()
        {
            string[] under = Windows.SelectMany(window => Grounds.Zip(Days, (ground, days) => (Name: window.Key + " " + days, PrizeMeasures.For(window.Value, ground, days).WordsStandUnder)))
                .Where(card => !card.WordsStandUnder)
                .Select(card => card.Name)
                .ToArray();

            Assert.That(under, Is.EqualTo(new[] { "phone 7", "phone 30", "split 7", "split 30", "tablet-up 7", "tablet-up 30" }), "the cards with the words beside the figure");
        }

        [Test]
        public void The_lot_on_the_board_has_its_pieces_apart_from_each_other_and_all_on_its_cells()
        {
            foreach ((string window, LotSkin ground, PicturedLot lot) in Lots())
            {
                Vector2Int[] cells = lot.Pieces.SelectMany(CellsOf).ToArray();

                Assert.That(cells.Distinct().Count(), Is.EqualTo(cells.Length), "the cells under the pieces on " + ground + " at " + window);
                Assert.That(cells.All(cell => cell.x >= 0 && cell.x < lot.Cells.Across && cell.y >= 0 && cell.y < lot.Cells.Down), Is.True, "whether all are the lot's on " + ground + " at " + window);
            }
        }

        [Test]
        public void The_ground_shows_on_most_of_the_board_and_the_star_of_brass_lies_free()
        {
            foreach ((string window, LotSkin ground, PicturedLot lot) in Lots())
            {
                Vector2Int[] cells = lot.Pieces.SelectMany(CellsOf).ToArray();
                int all = lot.Cells.Across * lot.Cells.Down;

                Assert.That(lot.Pieces.Count, Is.EqualTo(ground == LotSkin.Brass ? 3 : window == "tablet-side" ? 5 : 4), "the pieces on " + ground + " at " + window);
                Assert.That(cells.Length, Is.LessThan(all / 2), "the covered cells on " + ground + " at " + window);
                if (ground == LotSkin.Brass)
                {
                    Assert.That(cells.Any(cell => IsInTheMiddle(cell, lot.Cells)), Is.False, "whether a piece stands on the star at " + window);
                }
            }
        }

        /// <summary>In the lot's lower left corner the gold lies.</summary>
        [Test]
        public void No_piece_stands_where_the_gold_lies()
        {
            foreach ((string window, LotSkin ground, PicturedLot lot) in Lots())
            {
                Assert.That(lot.Pieces.SelectMany(CellsOf), Has.No.Member(new Vector2Int(0, lot.Cells.Down - 1)), "the cells under the pieces on " + ground + " at " + window);
            }
        }

        private static void ForEachGround<T>(T[] drawn, Action<LotSkin, int, T> check)
        {
            Assert.That(drawn.Length, Is.EqualTo(Grounds.Length), "the premise: a drawn measure for each ground");
            for (int index = 0; index < Grounds.Length; index++)
            {
                check(Grounds[index], Days[index], drawn[index]);
            }
        }

        /// <summary>The coins of each prize as the drawing piles them.</summary>
        private static int[] StacksOn(WindowShape window, LotSkin ground) => ground switch
        {
            LotSkin.Cobble => new[] { 4 },
            LotSkin.Timber => new[] { 6, 4 },
            LotSkin.Marble => window.Ticket == TicketForm.Wide ? new[] { 9, 7, 5 } : new[] { 8, 6, 4 },
            _ => window.Ticket == TicketForm.Wide ? new[] { 13, 11, 8, 6 } : new[] { 10, 8, 6 },
        };

        private static IEnumerable<(string Window, LotSkin Ground, PicturedLot Lot)> Lots() =>
            Windows.SelectMany(window => Grounds.Select(ground => (window.Key, ground, BoardLot.Of(ground, BoardMeasures.For(window.Value, ground).Cells))));

        private static IEnumerable<Vector2Int> CellsOf(PicturedPiece piece) =>
            from row in Enumerable.Range(piece.Row, piece.Cells.Down)
            from column in Enumerable.Range(piece.Column, piece.Cells.Across)
            select new Vector2Int(column, row);

        /// <summary>Whether a cell lies in the middle third of the lot both ways.</summary>
        private static bool IsInTheMiddle(Vector2Int cell, LotCells lot) =>
            3 * cell.x >= lot.Across && 3 * (cell.x + 1) <= 2 * lot.Across && 3 * cell.y >= lot.Down && 3 * (cell.y + 1) <= 2 * lot.Down;
    }
}
