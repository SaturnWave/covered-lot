using System;
using System.Linq;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The levels of form A on which the card for a new kind of tag comes as the picked design draws it
    /// (docs/design-q198/pick/tag.html, Q234), and with the other counts it can have, for the captures run and the screens' tests.
    /// </summary>
    public static class NewTagSamples
    {
        /// <summary>The save of an owner whose next level is the sample's.</summary>
        public static TestSave SaveOf(NewTagSample sample) => DailySamples.SaveUpTo(LevelOf(sample) - 1);

        /// <summary>The desk of a player who knows every other kind of tag, with its book in memory.</summary>
        public static TagDesk DeskOf(NewTagSample sample) => new(new Books(BookOf(sample)));

        /// <summary>The book of that player.</summary>
        public static TagBook BookOf(NewTagSample sample) => TagBook.Of(TagKinds.All.Where(kind => kind != KindOf(sample)));

        public static TagKind KindOf(NewTagSample sample) => sample switch
        {
            NewTagSample.NotAColour => TagKind.NotAColour,
            NewTagSample.SameAsAhead => TagKind.SameAsAhead,
            NewTagSample.DiffersFromAhead => TagKind.DiffersFromAhead,
            NewTagSample.TouchesNone or NewTagSample.TouchesOne or NewTagSample.TouchesTwo or NewTagSample.TouchesThree => TagKind.TouchesAColour,
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "This sample explains no kind of tag."),
        };

        private static int LevelOf(NewTagSample sample) => sample switch
        {
            NewTagSample.NotAColour => 12,
            NewTagSample.SameAsAhead => 16,
            NewTagSample.DiffersFromAhead => 20,
            NewTagSample.TouchesOne => 30,
            NewTagSample.TouchesThree => 34,
            NewTagSample.TouchesNone => 40,
            NewTagSample.TouchesTwo => 44,
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "This sample has no level."),
        };

        private sealed class Books : ITagBooks
        {
            private TagBook _book;

            public Books(TagBook book) => _book = book;

            public Option<TagBook> Read() => Option.Some(_book);

            public void Write(TagBook book) => _book = book;
        }
    }
}
