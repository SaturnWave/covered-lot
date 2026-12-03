using System;
using System.IO;
using System.Linq;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The licence of the fonts the game ships (the review before the design's merge, finding 3): every font the screens use
    /// is a cut of Archivo, under the SIL Open Font License 1.1, which asks each copy of the fonts to carry their copyright
    /// notice and the licence's text. The repository keeps the text beside the fonts (UI/Fonts/OFL.txt), and every build
    /// carries the same text as a file of its own, from StreamingAssets, which Unity copies into the player as it is. A font
    /// of another family would need its own licence, so none may join the folder without this test changing.
    /// </summary>
    public sealed class FontLicenceTests
    {
        private const string FontsFolder = "Assets/CoveredLot/UI/Fonts";
        private const string LicenceBesideTheFonts = FontsFolder + "/OFL.txt";
        private const string LicenceInTheBuild = "Assets/StreamingAssets/Licences/Archivo-OFL.txt";

        [Fact]
        public void Every_build_carries_the_fonts_licence_as_a_file_the_same_as_the_one_beside_the_fonts()
        {
            byte[] beside = File.ReadAllBytes(RepositoryLayout.FullPath(LicenceBesideTheFonts));
            byte[] shipped = File.ReadAllBytes(RepositoryLayout.FullPath(LicenceInTheBuild));

            Assert.Equal(beside, shipped);
            Assert.Contains(LicenceInTheBuild, RepositoryLayout.Files());
            Assert.Contains(LicenceInTheBuild + ".meta", RepositoryLayout.Files());
        }

        [Fact]
        public void The_licence_names_Archivo_s_authors_and_is_the_Open_Font_License_1_1()
        {
            string[] lines = File.ReadAllLines(RepositoryLayout.FullPath(LicenceInTheBuild));

            Assert.Equal("Copyright 2020 The Archivo Project Authors (https://github.com/Omnibus-Type/Archivo)", lines[0]);
            Assert.Contains("SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007", lines);
        }

        [Fact]
        public void Every_font_the_game_ships_is_a_cut_of_Archivo_which_the_one_licence_covers()
        {
            string[] fonts = RepositoryLayout.Files()
                .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
                    && (path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            Assert.NotEmpty(fonts);
            Assert.All(fonts, path => Assert.StartsWith(FontsFolder + "/Archivo-", path, StringComparison.Ordinal));
        }
    }
}
