using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A skin changes how the lot looks and never how it reads (docs/grilling/p14/design.md, "Skins"): on every skin's ground,
    /// as the style sheet has it, the six piece colours, the tarps and the pillars stand out at least as much as on concrete,
    /// the ground the game's colours were picked on. That holds on every tone of a pattern a piece can stand on (Q222) as
    /// well; its thin lines, veins and edges may be lighter. The contrast is WCAG's.
    /// </summary>
    public sealed class SkinGroundTests
    {
        private const string StyleSheet = "Assets/CoveredLot/UI/CoveredLot.uss";

        /// <summary>What stands on the lot's ground, by the names the sheet gives its colours.</summary>
        private static readonly string[] OnTheGround = { "red", "blue", "yellow", "green", "pink", "orange", "tarp", "pillar-top" };

        /// <summary>The colours each skin's ground is drawn with.</summary>
        private static readonly string[] PartsOfAGround = { "top", "face", "rim", "lip", "line", "dash" };

        /// <summary>The rule of the screens' root, which holds the game's colours.</summary>
        private static readonly Regex Root = new(@"^\.cl-screen \{(.*?)^\}", RegexOptions.CultureInvariant | RegexOptions.Multiline | RegexOptions.Singleline);

        private static readonly Regex Colour = new(@"--cl-([a-z0-9-]+): #([0-9a-f]{6});", RegexOptions.CultureInvariant);

        private static readonly IReadOnlyDictionary<string, string> Colours = ColoursOfTheSheet();

        public static TheoryData<LotSkin> Skins { get; } = new(Enum.GetValues<LotSkin>());

        /// <summary>
        /// The patterned grounds, how many tones each is drawn with, and how many of them, the first ones, lie under whole
        /// cells: the stones, the boards, the clouds, the slabs.
        /// </summary>
        public static TheoryData<LotSkin, int, int> Patterned { get; } = new()
        {
            { LotSkin.Cobble, 7, 5 },
            { LotSkin.Timber, 11, 5 },
            { LotSkin.Marble, 6, 4 },
            { LotSkin.Brass, 7, 1 },
        };

        [Theory]
        [MemberData(nameof(Skins))]
        public void The_style_sheet_has_every_colour_of_the_skin_s_ground(LotSkin skin)
        {
            Assert.All(PartsOfAGround, part => Assert.Contains(GroundOf(skin) + "-" + part, Colours));
        }

        [Theory]
        [MemberData(nameof(Skins))]
        public void What_stands_on_the_skin_s_ground_stands_out_as_much_as_on_concrete(LotSkin skin)
        {
            Assert.All(OnTheGround, standing => Assert.True(
                Contrast(standing, GroundOf(skin) + "-top") >= Contrast(standing, GroundOf(LotSkin.Concrete) + "-top"),
                standing + " stands out less on " + skin + " than on concrete."));
        }

        [Theory]
        [MemberData(nameof(Patterned))]
        public void What_stands_on_a_pattern_stands_out_as_much_as_on_concrete(LotSkin skin, int tones, int underCells)
        {
            string ground = GroundOf(skin);
            Assert.All(TonesOf(ground, tones), tone => Assert.Contains(tone, Colours));
            Assert.DoesNotContain(TonesOf(ground, tones + 1)[tones], Colours);

            Assert.All(TonesOf(ground, underCells).Append(ground + "-flat"), tone =>
                Assert.All(OnTheGround, standing => Assert.True(
                    Contrast(standing, tone) >= Contrast(standing, GroundOf(LotSkin.Concrete) + "-top"),
                    standing + " stands out less on " + tone + " than on concrete.")));
        }

        /// <summary>The letters of its name on the prize's board are cut out of the ground: their sides have the colour of the slab's under its edge.</summary>
        [Theory]
        [InlineData(LotSkin.Cobble)]
        [InlineData(LotSkin.Timber)]
        [InlineData(LotSkin.Marble)]
        [InlineData(LotSkin.Brass)]
        public void The_raised_name_of_a_ground_has_the_ground_s_own_side(LotSkin skin)
        {
            string lip = "#" + Colours[GroundOf(skin) + "-lip"];

            Assert.Contains(
                ".cl-prize-" + GroundOf(skin) + " .cl-hanging-raised {\n    color: " + lip + ";\n    -unity-text-outline-color: " + lip + ";\n}",
                SheetText(),
                StringComparison.Ordinal);
        }

        [Fact]
        public void No_two_skins_have_the_same_ground()
        {
            Assert.Equal(Skins.Count, Enum.GetValues<LotSkin>().Select(skin => Colours[GroundOf(skin) + "-top"]).Distinct().Count());
        }

        private static string GroundOf(LotSkin skin) => skin.ToString().ToLowerInvariant();

        /// <summary>The names the sheet gives a pattern's first tones: "cobble-tone-1".</summary>
        private static string[] TonesOf(string ground, int count) =>
            Enumerable.Range(1, count).Select(tone => ground + "-tone-" + tone.ToString(CultureInfo.InvariantCulture)).ToArray();

        private static double Contrast(string one, string other)
        {
            double first = Luminance(Colours[one]);
            double second = Luminance(Colours[other]);
            return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
        }

        /// <summary>The relative luminance of a colour written "ec3013" (WCAG 2.2).</summary>
        private static double Luminance(string colour) =>
            (0.2126 * Channel(colour, 0)) + (0.7152 * Channel(colour, 2)) + (0.0722 * Channel(colour, 4));

        private static double Channel(string colour, int from)
        {
            double share = int.Parse(colour.AsSpan(from, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
        }

        private static Dictionary<string, string> ColoursOfTheSheet()
        {
            string root = Root.Match(SheetText()).Groups[1].Value;
            return Colour.Matches(root).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value, StringComparer.Ordinal);
        }

        private static string SheetText() => File.ReadAllText(RepositoryLayout.FullPath(StyleSheet), Encoding.UTF8);
    }
}
