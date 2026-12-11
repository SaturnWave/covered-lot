using System.Linq;
using CoveredLot.Core.Drawing;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Q177: the home title's two words stand where a browser sets them in the drawing Q177 chose. Each letter's origin is
    /// the advances before it, the font's kerning of each pair (COVERED's O-V -40; LOT's L-O -50 and O-T -30) and the
    /// word's tracking (-15 and -20 em units), so COVERED's letters stand where the drawing's text does and LOT's where
    /// today's plate has them.
    /// </summary>
    public sealed class TitleWordTests
    {
        [Fact]
        public void COVERED_is_25_units_high_and_its_letters_stand_where_the_drawing_sets_them()
        {
            Assert.Equal(25, TitleWord.Covered.Size);
            Assert.Equal(new[] { 939, 1008, 938, 860, 943, 860, 933 }, TitleWord.Covered.Advances);
            Assert.Equal(new[] { 0, 924, 1877, 2800, 3645, 4573, 5418 }, TitleWord.Covered.Origins);
        }

        [Fact]
        public void LOT_is_37_units_high_and_its_letters_stand_where_today_s_plate_has_them()
        {
            Assert.Equal(37, TitleWord.Lot.Size);
            Assert.Equal(new[] { 786, 1008, 877 }, TitleWord.Lot.Advances);
            Assert.Equal(new[] { 0, 716, 1674 }, TitleWord.Lot.Origins);
        }

        /// <summary>Each letter has an outline, which starts by moving to its first point; the two words share the O's.</summary>
        [Fact]
        public void Each_letter_has_an_outline_and_both_words_draw_the_same_O()
        {
            Assert.Equal(7, TitleWord.Covered.Letters.Count);
            Assert.Equal(3, TitleWord.Lot.Letters.Count);
            Assert.All(TitleWord.Covered.Letters.Concat(TitleWord.Lot.Letters), letter => Assert.IsType<PathCommand.MoveTo>(letter[0]));
            Assert.Equal(TitleWord.Covered.Letters[1], TitleWord.Lot.Letters[1]);
        }
    }
}
