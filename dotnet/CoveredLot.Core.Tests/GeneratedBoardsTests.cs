using System;
using System.Collections.Generic;
using System.IO;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Pool;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The boards the engine's gen writes for a pack, as the pool tool reads them: its presentation file and one text per
    /// level, laid out here as gen lays them out, from the greybox form the game ships. Every listed level is read in slot
    /// order with its fingerprint and par; a missing or changed text, a presentation of another pack, and a presentation
    /// that does not read are refused, and no message names the pack (a pool run's pack id is its secret).
    /// </summary>
    public sealed class GeneratedBoardsTests : IDisposable
    {
        private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("covered-lot-generated-boards-");

        public GeneratedBoardsTests()
        {
            Write(Presentation(ShippedLevels.Pack), File.ReadAllBytes(ShippedLevels.PresentationPath()));
            foreach (PresentationLevel listed in ShippedLevels.Listed())
            {
                Write(TextName(listed), File.ReadAllBytes(ShippedLevels.TextPath(listed.Level.Value)));
            }
        }

        public void Dispose() => _folder.Delete(recursive: true);

        [Fact]
        public void Every_listed_level_is_read_in_slot_order_with_its_fingerprint_and_par()
        {
            IReadOnlyList<PresentationLevel> listed = ShippedLevels.Listed();

            IReadOnlyList<DailyBoard> boards = GeneratedBoards.Read(_folder.FullName, ShippedLevels.Pack);

            Assert.Equal(listed.Count, boards.Count);
            for (int index = 0; index < listed.Count; index++)
            {
                Assert.Equal(listed[index].Fingerprint, boards[index].Fingerprint);
                Assert.Equal(DailyBoards.ParOf(listed[index]).Bays, boards[index].Par.Bays);
            }
        }

        [Fact]
        public void A_missing_text_is_refused()
        {
            File.Delete(Path.Combine(_folder.FullName, TextName(ShippedLevels.Listed()[3])));

            AssertRefused(ShippedLevels.Pack);
        }

        [Fact]
        public void A_text_of_another_level_is_refused()
        {
            IReadOnlyList<PresentationLevel> listed = ShippedLevels.Listed();
            Write(TextName(listed[3]), File.ReadAllBytes(ShippedLevels.TextPath(listed[4].Level.Value)));

            AssertRefused(ShippedLevels.Pack);
        }

        [Fact]
        public void A_text_that_is_not_canonical_is_refused()
        {
            PresentationLevel third = ShippedLevels.Listed()[3];
            File.AppendAllText(Path.Combine(_folder.FullName, TextName(third)), "\n");

            AssertRefused(ShippedLevels.Pack);
        }

        [Fact]
        public void A_presentation_of_another_pack_is_refused()
        {
            PackId other = TestForms.PackOf(TestForm.B);
            Write(Presentation(other), File.ReadAllBytes(ShippedLevels.PresentationPath()));

            AssertRefused(other);
        }

        [Fact]
        public void A_presentation_that_does_not_read_is_refused()
        {
            Write(Presentation(ShippedLevels.Pack), new byte[] { (byte)'{' });

            AssertRefused(ShippedLevels.Pack);
        }

        private static string Presentation(PackId pack) => pack.Value + ".presentation.json";

        private static string TextName(PresentationLevel listed) => listed.Level.Value + ".pc-lot";

        private void Write(string name, byte[] bytes) => File.WriteAllBytes(Path.Combine(_folder.FullName, name), bytes);

        private void AssertRefused(PackId pack)
        {
            PoolException refused = Assert.Throws<PoolException>(() => GeneratedBoards.Read(_folder.FullName, pack));

            Assert.DoesNotContain(pack.Value, refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("=", refused.Message, StringComparison.Ordinal);
        }
    }
}
