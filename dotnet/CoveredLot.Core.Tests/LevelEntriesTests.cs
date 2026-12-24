using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Records;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What a level list knows of its entries without asking for one: the title at each place, each level's id and whether it
    /// is covered, all of them as the entry at that place has it, in each pack the game ships.
    /// </summary>
    public sealed class LevelEntriesTests
    {
        [Theory]
        [InlineData(ShippedPack.FormA, 91)]
        [InlineData(ShippedPack.FormB, 91)]
        [InlineData(ShippedPack.Campaign, 1083)]
        public void A_pack_s_list_tells_each_level_s_title_id_and_covers_as_its_entry_has_them(ShippedPack pack, int levels)
        {
            LevelEntries entries = Assert.IsType<AppScreen.LevelList>(new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), pack)).Screen).Entries;

            var wrong = new List<string>();
            for (int place = 1; place < entries.Count; place++)
            {
                CatalogueEntry entry = entries[place];
                var level = new LevelNumber(place);
                string id = entry.Reference.TryGet(out LevelRef? reference) ? reference.Level.Value : "no reference";
                if (CatalogueDescriptions.Title(entry.Title) != CatalogueDescriptions.Title(LevelEntries.TitleAt(place))
                    || entries.IdOf(level).Value != id
                    || entries.HasCovers(level) != entry.HasCovers)
                {
                    wrong.Add(CatalogueDescriptions.Entry(entry));
                }
            }

            Assert.Equal(levels + 1, entries.Count);
            Assert.IsType<EntryTitle.Example>(entries[0].Title);
            Assert.IsType<EntryTitle.Example>(LevelEntries.TitleAt(0));
            Assert.Empty(wrong);
            Assert.Contains(Enumerable.Range(1, entries.Count - 1), place => entries.HasCovers(new LevelNumber(place)));
            Assert.Contains(Enumerable.Range(1, entries.Count - 1), place => !entries.HasCovers(new LevelNumber(place)));
        }
    }
}
