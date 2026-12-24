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
    /// is covered, all of them as the entry at that place has it, in each form the game ships.
    /// </summary>
    public sealed class LevelEntriesTests
    {
        [Theory]
        [InlineData(TestForm.A)]
        [InlineData(TestForm.B)]
        public void A_form_s_list_tells_each_level_s_title_id_and_covers_as_its_entry_has_them(TestForm form)
        {
            LevelEntries entries = Assert.IsType<AppScreen.LevelList>(new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), form)).Screen).Entries;

            var wrong = new List<string>();
            for (int place = 1; place < entries.Count; place++)
            {
                CatalogueEntry entry = entries[place];
                var level = new LevelNumber(place);
                string id = entry.Reference.TryGet(out LevelRef? reference) ? reference.Level.Value : "no reference";
                if (entries.IdOf(level).Value != id || entries.HasCovers(level) != entry.HasCovers)
                {
                    wrong.Add(CatalogueDescriptions.Entry(entry));
                }
            }

            Assert.Equal(
                Enumerable.Range(0, entries.Count).Select(place => CatalogueDescriptions.Title(entries[place].Title)),
                Enumerable.Range(0, entries.Count).Select(place => CatalogueDescriptions.Title(LevelEntries.TitleAt(place))));
            Assert.Empty(wrong);
            Assert.Contains(Enumerable.Range(1, entries.Count - 1), place => entries.HasCovers(new LevelNumber(place)));
            Assert.Contains(Enumerable.Range(1, entries.Count - 1), place => !entries.HasCovers(new LevelNumber(place)));
        }
    }
}
