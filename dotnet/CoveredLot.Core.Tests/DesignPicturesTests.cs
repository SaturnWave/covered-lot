using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What Core adds for the user's design (Covered Lot v2; unity-plan.md section 5): the code ticket's six cells, which show
    /// the code as the game reads it and, past six characters, the last six, so no character typed hides; the shape each
    /// colour wears; the tag rows as the design's runs, each kind of tag's runs pinned, whose words and letters read as the
    /// row's line on every shipped level; and the sign on each Ahead tag's link, which says what its tag says. The levels
    /// named are form A's: Level 16 has an Ahead tag that says the same, Level 20 one that says the colours differ, and
    /// Level 30 a row of two Touch tags.
    /// </summary>
    public sealed class DesignPicturesTests
    {
        [Fact]
        public void The_code_ticket_shows_the_code_as_the_game_reads_it_one_character_a_cell_with_the_caret_under_the_next()
        {
            Assert.Equal(new[] { string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty }, Copy.CodeCells(string.Empty));
            Assert.Equal(0, Copy.CodeCaret(string.Empty));
            Assert.Equal(new[] { "K", "7", "Q", "2", string.Empty, string.Empty }, Copy.CodeCells("k7-q2"));
            Assert.Equal(4, Copy.CodeCaret("k7-q2"));
            Assert.Equal(new[] { "K", "7", "Q", "2", "M", "U" }, Copy.CodeCells(" K7Q2-MU "));
            Assert.Equal(-1, Copy.CodeCaret(" K7Q2-MU "));
        }

        /// <summary>
        /// A key pressed twice, or a full stop pasted with the code, is a seventh character the game reads; the owner's code
        /// has sixteen. Past six the cells show the last six, as a one-line field scrolls, so the slip shows and the caret
        /// stands under no cell.
        /// </summary>
        [Fact]
        public void Past_six_characters_the_cells_show_the_last_six()
        {
            Assert.Equal(new[] { "7", "Q", "2", "M", "U", "U" }, Copy.CodeCells("K7Q2MUU"));
            Assert.Equal(-1, Copy.CodeCaret("K7Q2MUU"));
            Assert.Equal(new[] { "7", "Q", "2", "M", "U", "." }, Copy.CodeCells("K7Q2MU."));
            Assert.Equal(new[] { "M", "N", "2", "3", "4", "5" }, Copy.CodeCells("ABCD-EFGH-JKMN-2345"));
            Assert.Equal(-1, Copy.CodeCaret("ABCD-EFGH-JKMN-2345"));
        }

        [Fact]
        public void Each_swatch_wears_a_shape_of_its_own_red_a_disc_blue_a_bar_yellow_a_ring_green_a_diamond_pink_a_square_orange_a_plus()
        {
            Swatch[] swatches = Enum.GetValues<Swatch>();
            List<MarkShape> shapes = swatches.Select(Palette.MarkOf).ToList();

            Assert.Equal(new[] { Swatch.Red, Swatch.Blue, Swatch.Yellow, Swatch.Green, Swatch.Pink, Swatch.Orange }, swatches);
            Assert.Equal(new[] { MarkShape.Disc, MarkShape.Bar, MarkShape.Ring, MarkShape.Diamond, MarkShape.Square, MarkShape.Plus }, shapes);
            Assert.Equal(Enum.GetValues<MarkShape>().OrderBy(shape => shape), shapes.OrderBy(shape => shape));
            Assert.Throws<ArgumentOutOfRangeException>(() => Palette.MarkOf((Swatch)99));
        }

        [Fact]
        public void A_Not_tag_is_the_words_not_and_its_colour()
        {
            ClueRow row = Assert.Single(CluePicture.Of(ShippedCatalogue.Example().Level).Rows);

            Assert.Equal(new[] { "words 'not '", "colour R" }, Runs(row));
            Assert.Equal(Swatch.Red, Assert.IsType<TagPart.Colour>(row.Parts[1]).Swatch);
            Assert.Equal("not R", row.Line);
        }

        [Fact]
        public void An_Ahead_tag_is_its_words_same_as_ahead_or_differs_from_ahead()
        {
            ClueRow same = RowOf(FormALevel(16), new PieceId(2));
            ClueRow differs = RowOf(FormALevel(20), new PieceId(10));

            Assert.Equal(new[] { "words 'same as ahead'" }, Runs(same));
            Assert.Equal(new[] { "words 'differs from ahead'" }, Runs(differs));
        }

        /// <summary>Level 30's vehicle 18 carries two Touch tags, which share its row, parted by the separator's words.</summary>
        [Fact]
        public void A_Touch_tag_is_the_words_touches_and_its_count_then_its_colour_and_two_tags_on_a_row_are_parted_by_a_comma()
        {
            ClueRow row = RowOf(FormALevel(30), new PieceId(18));

            Assert.Equal(new[] { "words 'touches 0 '", "colour B", "words ', '", "words 'touches 1 '", "colour P" }, Runs(row));
            Assert.Equal(new[] { Swatch.Blue, Swatch.Pink }, row.Parts.OfType<TagPart.Colour>().Select(colour => colour.Swatch));
            Assert.Equal("touches 0 B, touches 1 P", row.Line);
        }

        /// <summary>The tag rows draw their parts in place of the line the simple look showed: on every shipped level they read the same.</summary>
        [Fact]
        public void On_every_shipped_level_each_tag_row_s_parts_read_as_its_line_and_each_colour_s_swatch_is_its_letter_s()
        {
            IReadOnlyList<CatalogueEntry> entries = ShippedCatalogue.EntriesInEveryForm();
            var wrong = new List<string>();
            var kinds = new HashSet<string>(StringComparer.Ordinal);
            int rows = 0;
            foreach (CatalogueEntry entry in entries.Where(entry => entry.Level.IsCoveredLevel))
            {
                foreach (ClueRow row in CluePicture.Of(entry.Level).Rows)
                {
                    rows++;
                    string read = string.Concat(row.Parts.Select(part => part switch
                    {
                        TagPart.Words words => words.Text,
                        TagPart.Colour colour => colour.Letter,
                        _ => throw new ArgumentOutOfRangeException(nameof(part), "The test reads no other kind of part."),
                    }));
                    if (read != row.Line || row.Parts.OfType<TagPart.Colour>().Any(colour => Palette.SwatchOf(ColourOfLetter(colour.Letter)) != colour.Swatch))
                    {
                        wrong.Add(CatalogueDescriptions.Entry(entry) + ": the parts read '" + read + "', the line is '" + row.Line + "'");
                    }
                }

                foreach (LotClue clue in entry.Level.Clues)
                {
                    kinds.Add(clue switch
                    {
                        LotClue.Not => "not",
                        LotClue.Ahead => "ahead",
                        LotClue.Touch => "touch",
                        _ => "other",
                    });
                }
            }

            Assert.True(rows > 0, "The shipped levels gave no tag row.");
            Assert.Equal(new[] { "ahead", "not", "touch" }, kinds.OrderBy(kind => kind, StringComparer.Ordinal));
            Assert.True(wrong.Count == 0, "These rows' parts do not read as their lines:\n" + string.Join("\n", wrong));
        }

        [Fact]
        public void Form_A_s_Level_16_links_its_Ahead_tag_with_the_sign_for_the_same_colour_and_Level_20_with_it_struck_through()
        {
            AheadLinkPicture same = Assert.Single(BoardPicture.Of(new GameSession(FormALevel(16))).AheadLinks);
            AheadLinkPicture differs = Assert.Single(BoardPicture.Of(new GameSession(FormALevel(20))).AheadLinks);

            Assert.True(same.Same, "whether Level 16's link says the same colour");
            Assert.False(differs.Same, "whether Level 20's link says the same colour");
        }

        [Fact]
        public void Each_Ahead_link_of_the_shipped_levels_carries_the_sign_its_tag_says()
        {
            IReadOnlyList<CatalogueEntry> entries = ShippedCatalogue.EntriesInEveryForm();
            var wrong = new List<string>();
            int same = 0;
            int differs = 0;
            foreach (CatalogueEntry entry in entries)
            {
                List<bool> told = entry.Level.Clues.OfType<LotClue.Ahead>().Select(ahead => ahead.Relation == AheadRelation.Same).ToList();
                List<bool> drawn = BoardPicture.Of(new GameSession(entry)).AheadLinks.Select(link => link.Same).ToList();
                same += told.Count(says => says);
                differs += told.Count(says => !says);
                if (!told.SequenceEqual(drawn))
                {
                    wrong.Add(CatalogueDescriptions.Entry(entry));
                }
            }

            Assert.True(same > 0 && differs > 0, "The shipped levels' Ahead tags: " + CatalogueDescriptions.Number(same) + " say the same, " + CatalogueDescriptions.Number(differs) + " differ.");
            Assert.True(wrong.Count == 0, "These levels' links carry other signs than their tags say: " + string.Join(", ", wrong));
        }

        /// <summary>Form A's entry for the level of this number, its title checked.</summary>
        private static CatalogueEntry FormALevel(int number)
        {
            CatalogueEntry entry = ShippedCatalogue.Entries(TestForm.A)[number];
            Assert.True(entry.Title is EntryTitle.Numbered numbered && numbered.Number.Value == number, "the premise: form A's entry " + CatalogueDescriptions.Number(number) + " is its Level " + CatalogueDescriptions.Number(number));
            return entry;
        }

        private static ClueRow RowOf(CatalogueEntry entry, PieceId piece) => Assert.Single(CluePicture.Of(entry.Level).Rows, row => row.Piece == piece);

        /// <summary>Each part of the row in the tests' words: "words 'not '", "colour R".</summary>
        private static List<string> Runs(ClueRow row) => row.Parts.Select(part => part switch
        {
            TagPart.Words words => "words '" + words.Text + "'",
            TagPart.Colour colour => "colour " + colour.Letter,
            _ => throw new ArgumentOutOfRangeException(nameof(part), "The test describes no other kind of part."),
        }).ToList();

        private static ColourId ColourOfLetter(string letter) => new((byte)(LotText.ColourLetters.IndexOf(letter, StringComparison.Ordinal) + 1));
    }
}
