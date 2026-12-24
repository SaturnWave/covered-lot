using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the card for a new kind of tag says (NewTagPicture), word for word as drawn (docs/design-q198/STATES-Q230.md, 2.2),
    /// about the level's own tag: on the levels the captures and the screens' tests show, and with every colour and count.
    /// </summary>
    public sealed class NewTagPictureTests
    {
        [Theory]
        [InlineData(NewTagSample.NotAColour, "1", "UNDER A TARP / Read its tag. / Its colour is hidden. | This tag says it is not red. / GOT IT")]
        [InlineData(NewTagSample.SameAsAhead, "1", "A NEW TAG / Same as ahead. / At the start, the first piece in its way has the same colour. / GOT IT")]
        [InlineData(NewTagSample.DiffersFromAhead, "2", "A NEW TAG / Differs from ahead. / At the start, the first piece in its way has another colour. / GOT IT")]
        [InlineData(NewTagSample.TouchesTwo, "1", "A NEW TAG / Touches 2 green. / At the start, exactly 2 green pieces touch it. / GOT IT")]
        [InlineData(NewTagSample.TouchesOne, "2", "A NEW TAG / Touches 1 pink. / At the start, exactly 1 pink piece touches it. / GOT IT")]
        [InlineData(NewTagSample.TouchesNone, "1", "A NEW TAG / Touches no blue. / At the start, no blue piece touches it. / GOT IT")]
        [InlineData(NewTagSample.TouchesThree, "2", "A NEW TAG / Touches 3 pink. / At the start, exactly 3 pink pieces touch it. / GOT IT")]
        public void The_sample_s_card_names_its_level_s_own_tag(NewTagSample sample, string number, string says)
        {
            NewTagPicture card = CardOf(sample);

            Assert.Equal((NewTagSamples.KindOf(sample), number, says), (card.Kind, card.Number, Words(card)));
        }

        [Fact]
        public void The_card_has_the_tag_as_the_list_prints_it_and_the_list_s_own_row()
        {
            Assert.All(Enum.GetValues<NewTagSample>(), sample =>
            {
                Navigator navigator = SamplePlayers.BeforeANewTag(sample);
                navigator.Play();
                NewTagPicture card = CardIn(navigator);
                ClueRow row = CluePicture.Of(Assert.IsType<AppScreen.Playing>(navigator.Screen).Session.Entry.Level).Rows.Single(listed => listed.Badge.Text == card.Number);

                Assert.Equal(row.Piece, card.Row.Piece);
                Assert.Contains(Reading(card.Clue), row.Tags);
            });
        }

        [Fact]
        public void Every_colour_and_count_has_its_words_and_they_follow_the_copy_s_rules()
        {
            CatalogueEntry level = ShippedCatalogue.Entries(TestForm.A)[10];
            PieceId tagged = level.Level.Clues[0].On;
            ColourId[] colours = Enumerable.Range(1, 6).Select(id => new ColourId((byte)id)).ToArray();
            LotClue[] tags = colours.Select(colour => (LotClue)new LotClue.Not(tagged, colour))
                .Append(new LotClue.Ahead(tagged, AheadRelation.Same))
                .Append(new LotClue.Ahead(tagged, AheadRelation.Differs))
                .Concat(colours.SelectMany(colour => Enumerable.Range(0, 6).Select(count => new LotClue.Touch(tagged, colour, (byte)count))))
                .ToArray();

            string[] said = tags.Select(tag => Words(NewTagPicture.Of(level.Level, tag))).ToArray();

            Assert.Equal(said.Length, said.Distinct().Count());
            Assert.All(tags, tag => Assert.All(PictureStrings.Of(NewTagPicture.Of(level.Level, tag)), text => Assert.Empty(CopyRules.BrokenBy(text))));
        }

        /// <summary>The card's words, its broken lines joined; a second sentence after a bar.</summary>
        private static string Words(NewTagPicture card) => string.Join(" / ", new[]
        {
            card.Heading,
            string.Join(" ", card.Title),
            string.Join(card.MeaningIsInTwo ? " | " : " ", card.Meaning),
            card.Plate,
        });

        /// <summary>The words and the letters of the tag's runs, in order.</summary>
        private static string Reading(ReadOnlyArray<TagPart> clue) => string.Concat(clue.Select(part => part switch
        {
            TagPart.Words words => words.Text,
            TagPart.Colour colour => colour.Letter,
            _ => throw new XunitException("The tests have no reading for this kind of part."),
        }));

        private static NewTagPicture CardOf(NewTagSample sample)
        {
            Navigator navigator = SamplePlayers.BeforeANewTag(sample);
            navigator.Play();

            return CardIn(navigator);
        }

        private static NewTagPicture CardIn(Navigator navigator) =>
            navigator.NewTag.TryGet(out NewTagPicture? card) ? card : throw new XunitException("The sample's level brings no card.");
    }
}
