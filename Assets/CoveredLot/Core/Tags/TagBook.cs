using System.Collections.Generic;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Tags
{
    /// <summary>The kinds of tags whose card the player has read, each once, in the order of <see cref="TagKinds.All"/>. Immutable.</summary>
    public sealed class TagBook
    {
        private TagBook(ReadOnlyArray<TagKind> explained) => Explained = explained;

        /// <summary>The book of a player who has read no card yet.</summary>
        public static TagBook Empty { get; } = new(ReadOnlyArray.Empty<TagKind>());

        public ReadOnlyArray<TagKind> Explained { get; }

        public static TagBook Of(IEnumerable<TagKind> explained) => new(ReadOnlyArray.CopyOf(TagKinds.All.Where(explained.Contains)));

        public bool Has(TagKind kind) => Explained.Contains(kind);

        public TagBook With(TagKind kind) => Of(Explained.Append(kind));
    }
}
