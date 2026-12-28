using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's words for every language (Q117, docs/localisation.md): each text a player can meet says its English under a
    /// key of its own, keeps the text rules, and stands in a language's table by that key; what is not translated is a list of
    /// its own here, so that no new text stays English unnoticed. A language that is spoken orders its sentences, counts,
    /// ends its places and sets its numbers its own way, and what its table lacks reads English.
    /// </summary>
    [Collection(SpokenWords.Name)]
    public sealed class WordsTests
    {
        /// <summary>How many texts the game has: a counted text has one for each of its forms, and a sentence about a colour one for each colour.</summary>
        private const int Texts = 513;

        /// <summary>
        /// The copy's constants, which stay as they are in every language: the game's name and logo, glyphs, marks and the
        /// separators round them, the names and licences of the credits, the words of the testers' own cards, the pretend ads'
        /// and the test store's, and the lines of the play data's screens and of the development builds.
        /// </summary>
        private static readonly string[] NotTranslated =
        {
            "BuyWord",
            "CloseWord",
            "DailyLabel",
            "DevLineSeparator",
            "DuelLabel",
            "EngineSmokeStarting",
            "ExampleLabel",
            "GameTitle",
            "GiveUpLastLine",
            "GiveUpLine",
            "HiddenColourGlyph",
            "IconsLicence",
            "IconsName",
            "IndexLabel",
            "Maker",
            "NoRatingYet",
            "NotATesterCode",
            "NoticeVersionName",
            "OneMore",
            "ParPathStarting",
            "PillarGlyph",
            "PlaceOfTheColour",
            "PlayDataHeading",
            "PlayWithoutSending",
            "PresentationLabel",
            "RatingUnsettledMark",
            "RulesArtTag",
            "SendMyPlayData",
            "SharpS",
            "SmokeSeparator",
            "Start",
            "StopAndDelete",
            "StopSendingAndDelete",
            "TagSeparator",
            "TagSeparatorText",
            "TestAdBeforeTheReward",
            "TestAdEnd",
            "TestAdHeading",
            "TestAdReward",
            "TestAdStart",
            "TestAdWhy",
            "TestData",
            "TestDone",
            "TestStoreHeading",
            "TestStoreTakesNothing",
            "TesterCodePrompt",
            "TicketHeading",
            "TicketNumber",
            "TitleCovered",
            "TitleLot",
            "ToBeFilled",
            "TypeAuthors",
            "TypeLicence",
            "WebScheme",
        };

        [Fact]
        public void Every_text_keeps_the_text_rules_on_each_of_its_lines()
        {
            IReadOnlyDictionary<string, string> entries = SpokenWords.Entries();

            IReadOnlyList<string> broken = entries
                .SelectMany(entry => entry.Value.Split('\n').SelectMany(line => CopyRules.BrokenBy(line).Select(rule => entry.Key + " '" + line + "' " + rule)))
                .ToList();

            Assert.Equal(Texts, entries.Count);
            Assert.Empty(broken);
            Assert.DoesNotContain(entries, entry => string.IsNullOrWhiteSpace(entry.Value));
        }

        [Fact]
        public void What_is_not_translated_is_exactly_this()
        {
            IEnumerable<string> constants = typeof(Copy)
                .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(field => field.FieldType == typeof(string) && field.IsLiteral)
                .Select(field => field.Name)
                .Order(StringComparer.Ordinal);

            Assert.Equal(NotTranslated.Order(StringComparer.Ordinal), constants);
        }

        [Fact]
        public void A_language_orders_a_sentence_its_own_way()
        {
            WordTable german = SpokenWords.TableOf(Language.German, ("LevelOfAll", "{1} Level, das {0}."));

            SpokenWords.Speaking(german, () => Assert.Equal("91 Level, das 12.", Copy.HomeLine(new LevelNumber(12), 91)));
        }

        [Theory]
        [InlineData(Language.German, "0 viele", "1 eins", "2 viele")]
        [InlineData(Language.French, "0 eins", "1 eins", "2 viele")]
        [InlineData(Language.BrazilianPortuguese, "0 eins", "1 eins", "2 viele")]
        [InlineData(Language.Korean, "0 viele", "1 viele", "2 viele")]
        public void A_language_counts_its_own_way(Language language, string none, string one, string two)
        {
            WordTable table = SpokenWords.TableOf(language, ("BaysFree.one", "{0} eins"), ("BaysFree.other", "{0} viele"));

            SpokenWords.Speaking(table, () => Assert.Equal(new[] { none, one, two }, new[] { 0, 1, 2 }.Select(Copy.BaysFreeLine)));
        }

        [Fact]
        public void What_a_table_lacks_reads_English()
        {
            SpokenWords.Speaking(SpokenWords.TableOf(Language.Italian, ("Home", "Inizio")), () =>
            {
                Assert.Equal("Inizio", Copy.Home);
                Assert.Equal("Levels", Copy.Levels);
            });
        }

        [Fact]
        public void A_text_whose_English_has_changed_since_reads_English()
        {
            var table = new WordTable(Language.Italian, ReadOnlyArray.Of(new TranslatedText("Home", "Main page", "Pagina principale")));

            SpokenWords.Speaking(table, () => Assert.Equal("Home", Copy.Home));
        }

        [Fact]
        public void After_another_language_the_copy_speaks_English_again()
        {
            SpokenWords.Speaking(SpokenWords.TableOf(Language.Spanish), () => Assert.Equal(Language.Spanish, Copy.Language));

            Assert.Equal(Language.English, Copy.Language);
        }

        [Fact]
        public void A_sharp_s_stands_as_two_letters_in_capitals()
        {
            Assert.Equal("GROSSE STRASSE", Copy.Caps("Gro\u00DFe Stra\u00DFe"));
        }
    }
}
