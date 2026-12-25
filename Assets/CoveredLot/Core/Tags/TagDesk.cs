using System.Linq;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Tags
{
    /// <summary>
    /// Which kinds of tags the player knows (Q230, Q234): each kind has a card that explains it on the first lot that has a tag of
    /// it, and never again. The navigator says which lot is in play, and tells when a card has been read.
    /// </summary>
    public sealed class TagDesk
    {
        private readonly ITagBooks _books;

        private TagBook _book;

        /// <param name="books">Where the book is kept.</param>
        public TagDesk(ITagBooks books)
        {
            _books = books;
            _book = books.Read().TryGet(out TagBook? kept) ? kept : TagBook.Empty;
        }

        /// <summary>The kinds the player knows.</summary>
        internal TagBook Known => _book;

        /// <summary>
        /// The tag of the level that its next card explains: the first one of a kind the player does not know. Of the tags that
        /// count touching pieces it is one with a piece to count, where the level has such a one. None once the player knows
        /// every kind on it.
        /// </summary>
        public Option<LotClue> NewOn(LotLevel level)
        {
            LotClue[] unknown = level.Clues.Where(tag => !_book.Has(TagKinds.Of(tag)) && NewTagLot.HasRoomFor(tag)).ToArray();

            return unknown.Length == 0
                ? Option.None<LotClue>()
                : Option.Some(unknown.Where(tag => TagKinds.Of(tag) == TagKinds.Of(unknown[0])).OrderBy(CountsNothing).First());
        }

        /// <summary>The player has read the kind's card. Told again, it changes nothing.</summary>
        public void Explained(TagKind kind) => TakeIn(_book.With(kind));

        /// <summary>The player has read these kinds' cards, here or on another phone of theirs.</summary>
        internal void TakeIn(TagBook read)
        {
            TagBook known = TagBook.Of(_book.Explained.Concat(read.Explained));
            if (known.Explained.Count > _book.Explained.Count)
            {
                _book = known;
                _books.Write(_book);
            }
        }

        private static bool CountsNothing(LotClue tag) => tag is LotClue.Touch { Count: 0 };
    }
}
