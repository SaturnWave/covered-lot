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
    /// the ground the game's colours were picked on. The contrast is WCAG's.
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

        private static readonly Regex Colour = new(@"--cl-([a-z-]+): #([0-9a-f]{6});", RegexOptions.CultureInvariant);

        private static readonly IReadOnlyDictionary<string, string> Colours = ColoursOfTheSheet();

        public static TheoryData<LotSkin> Skins { get; } = new(Enum.GetValues<LotSkin>());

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

        [Fact]
        public void No_two_skins_have_the_same_ground()
        {
            Assert.Equal(Skins.Count, Enum.GetValues<LotSkin>().Select(skin => Colours[GroundOf(skin) + "-top"]).Distinct().Count());
        }

        private static string GroundOf(LotSkin skin) => skin.ToString().ToLowerInvariant();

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
            string root = Root.Match(File.ReadAllText(RepositoryLayout.FullPath(StyleSheet), Encoding.UTF8)).Groups[1].Value;
            return Colour.Matches(root).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value, StringComparer.Ordinal);
        }
    }
}
