using System;
using System.IO;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The credits (Q234): who made the game, and whose type and icons it has, by which licence. What they say of a licence is
    /// what the licence's own text says, which every build carries.
    /// </summary>
    public sealed class CreditsPictureTests
    {
        private static CreditsPicture Credits => CreditsPicture.OfTheGame;

        [Fact]
        public void They_name_the_game_and_its_maker()
        {
            Assert.Equal(("CREDITS", "COVERED"), (Credits.Title, Credits.Name));
            Assert.Equal(("A GAME BY", "SATURNWAVE", "MADE WITH UNITY"), (Credits.MakerHead, Credits.Maker, Credits.Engine));
            Assert.Equal(ReadOnlyArray.Of("1", "2"), Credits.CoverNumbers);
        }

        [Fact]
        public void They_name_the_type_s_authors_and_licence_as_the_licence_does()
        {
            string licence = LicenceNamed("Archivo-OFL.txt");

            Assert.Equal("TYPE", Credits.Type.Heading);
            Assert.Equal(ReadOnlyArray.Of("Archivo, by the", "Archivo Project Authors", "SIL Open Font License 1.1"), Credits.Type.Lines);
            Assert.Contains("The Archivo Project Authors", licence, StringComparison.Ordinal);
            Assert.Contains("SIL Open Font License, Version 1.1", licence, StringComparison.Ordinal);
        }

        [Fact]
        public void They_name_the_icons_and_their_licence_as_the_licence_does()
        {
            string licence = LicenceNamed("Lucide-ISC.txt");

            Assert.Equal("ICONS", Credits.Icons.Heading);
            Assert.Equal(ReadOnlyArray.Of("Lucide", "ISC License"), Credits.Icons.Lines);
            Assert.StartsWith("ISC License\n\nCopyright (c) 2026 Lucide Icons and Contributors\n", licence, StringComparison.Ordinal);
            Assert.Contains("The MIT License (MIT) (for the icons listed above)", licence, StringComparison.Ordinal);
        }

        [Fact]
        public void Every_build_carries_the_icons_licence_as_a_file()
        {
            Assert.Contains("Assets/StreamingAssets/Licences/Lucide-ISC.txt", RepositoryLayout.Files());
            Assert.Contains("Assets/StreamingAssets/Licences/Lucide-ISC.txt.meta", RepositoryLayout.Files());
        }

        [Fact]
        public void Their_words_keep_the_copy_rules() => Assert.All(PictureStrings.Of(Credits), line => Assert.Empty(CopyRules.BrokenBy(line)));

        private static string LicenceNamed(string name) => File.ReadAllText(RepositoryLayout.FullPath("Assets/StreamingAssets/Licences/" + name));
    }
}
