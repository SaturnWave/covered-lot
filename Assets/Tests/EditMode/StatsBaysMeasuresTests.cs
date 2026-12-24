using System.Linq;
using CoveredLot.Client.Paper;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// How the stats' bays are laid out in their place: as the design has them in each of its windows, and with counts it does
    /// not have.
    /// </summary>
    [HostileCulture]
    public sealed class StatsBaysMeasuresTests
    {
        /// <summary>A phone's place, and the sizes of its counts and its words.</summary>
        private static readonly Vector2 PhonePlace = new(328f, 231.9f);
        private const float PhoneCounts = 30f;
        private const float PhoneWords = 11f;

        /// <summary>
        /// The design's player, with 14, 10 and 9 wins: where the rail's top and the three pieces' noses lie, as measured in the
        /// design's pages, one for each of its windows.
        /// </summary>
        [TestCase(328f, 231.9f, 30f, 11f, 72f, 29f, 68f, 78f)]
        [TestCase(328f, 221.9f, 30f, 11f, 62f, 29f, 66f, 75f)]
        [TestCase(432f, 271.8f, 33f, 12f, 67f, 32f, 78f, 89f)]
        [TestCase(354f, 536.1f, 40f, 13f, 359f, 39f, 160f, 190f)]
        [TestCase(382.5f, 536.1f, 40f, 13f, 347f, 38f, 158f, 188f)]
        [TestCase(426f, 526.6f, 48f, 15f, 315f, 46f, 158f, 186f)]
        public void The_bays_lie_as_the_design_has_them(float width, float height, float counts, float words, float rail, float first, float second, float third)
        {
            var measures = new StatsBaysMeasures(new Vector2(width, height), countSize: counts, wordSize: words, new[] { 14, 10, 9 });

            Assert.That(measures.Rail.yMin, Is.EqualTo(rail).Within(1f), "the rail's top");
            Assert.That(measures.PieceOf(0).yMin, Is.EqualTo(first).Within(1f), "the first piece's top");
            Assert.That(measures.PieceOf(1).yMin, Is.EqualTo(second).Within(1f), "the second piece's top");
            Assert.That(measures.PieceOf(2).yMin, Is.EqualTo(third).Within(1f), "the third piece's top");
        }

        [Test]
        public void A_rail_fills_its_place_from_side_to_side_and_its_words_end_at_the_foot()
        {
            StatsBaysMeasures measures = OnAPhone(14, 10, 9);

            Assert.That(measures.Rail.xMin, Is.EqualTo(0f).Within(0.01f), "the rail's left end");
            Assert.That(measures.Rail.xMax, Is.EqualTo(PhonePlace.x).Within(0.01f), "its right end");
            Assert.That(measures.WordOf(0).yMax, Is.EqualTo(PhonePlace.y).Within(0.01f), "the words' foot");
            Assert.That(measures.WellOf(2).xMax, Is.LessThan(measures.Rail.xMax), "the last well's right end");
        }

        [Test]
        public void Pieces_longer_than_the_shortest_have_their_counts_share_of_the_length()
        {
            StatsBaysMeasures measures = InATallPlace(40, 20, 30);

            Assert.That(measures.PieceOf(1).height, Is.EqualTo(measures.PieceOf(0).height / 2f).Within(0.01f), "20 beside 40");
            Assert.That(measures.PieceOf(2).height, Is.EqualTo(measures.PieceOf(0).height * 0.75f).Within(0.01f), "30 beside 40");
        }

        [Test]
        public void A_piece_is_never_shorter_than_wide_and_of_two_short_ones_the_larger_count_s_stands_higher()
        {
            StatsBaysMeasures measures = InATallPlace(90, 1, 2);

            Assert.That(measures.PieceOf(1).height, Is.EqualTo(measures.PieceOf(1).width).Within(0.01f), "the piece of a single win");
            Assert.That(measures.PieceOf(2).height, Is.GreaterThan(measures.PieceOf(1).height + 1f), "the piece of two");
        }

        [Test]
        public void Nothing_stands_over_the_counts_and_the_flag_flies_clear_of_them([ValueSource(nameof(Wins))] int[] wins)
        {
            foreach (StatsBaysMeasures measures in new[] { OnAPhone(wins), InATallPlace(wins) })
            {
                float highest = Enumerable.Range(0, wins.Length).Min(bay => measures.CountOf(bay).yMin);

                Assert.That(highest, Is.GreaterThanOrEqualTo(-0.01f), "the highest count's top");
                Assert.That(measures.Pole.yMin, Is.GreaterThanOrEqualTo(-0.01f), "the pole's top");
                Assert.That(measures.Pole.yMin, Is.LessThan(measures.CountOf(1).yMin), "the pole's top, against the count its pennant flies over");
                Assert.That(measures.Pole.yMax, Is.EqualTo(measures.Rail.yMax).Within(0.01f), "the pole's foot, at the rail's");
                for (int bay = 0; bay < wins.Length; bay++)
                {
                    Assert.That(measures.CountOf(bay).yMax, Is.LessThan(measures.PieceOf(bay).yMin), "the foot of count " + bay + ", over its piece");
                    Assert.That(measures.CountOf(bay).yMax, Is.LessThan(measures.Rail.yMin), "the foot of count " + bay + ", over the rail");
                }
            }
        }

        private static readonly int[][] Wins =
        {
            new[] { 14, 10, 9 }, new[] { 1, 0, 0 }, new[] { 0, 0, 1 }, new[] { 0, 91, 0 }, new[] { 5, 1, 2 }, new[] { 3, 400, 2 }, new[] { 700, 1, 1 },
        };

        private static StatsBaysMeasures OnAPhone(params int[] wins) => new(PhonePlace, countSize: PhoneCounts, wordSize: PhoneWords, wins);

        /// <summary>The same in the place of a square window's ticket, where the pieces have room to stand high over the rail.</summary>
        private static StatsBaysMeasures InATallPlace(params int[] wins) => new(new Vector2(354f, 536.1f), countSize: 40f, wordSize: 13f, wins);
    }
}
