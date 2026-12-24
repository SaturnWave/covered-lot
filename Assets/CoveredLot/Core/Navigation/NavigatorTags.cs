using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's cards for new kinds of tags (Q230, Q234): the first lot with a tag of a kind the player does not know, a
    /// level's, the Daily Lot's or a duel's, explains it before their first move, as the rest of the lot is read by it. The desk
    /// keeps the kinds they know (<see cref="TagDesk"/>); without it no card comes, and a tester has none, whose levels are the
    /// same with every version of the game.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The kinds of tags the player knows; None for a navigator made without them.</summary>
        private readonly Option<TagDesk> _tags;

        private Option<TagDesk> OpenTags => HasMoreThanLevels ? _tags : Option.None<TagDesk>();

        /// <summary>
        /// The card for the first kind of tag on the lot in play that the player does not know; None once they know them all, or
        /// have made a move. The Client asks when the lot lies still, shows it, and tells when it has been read
        /// (<see cref="TagExplained"/>); then the lot may have another.
        /// </summary>
        public Option<NewTagPicture> NewTag =>
            OpenTags.TryGet(out TagDesk? desk)
            && Screen.SessionInPlay.TryGet(out GameSession? session)
            && session is { Outcome: Outcome.InPlay, MovesMade: { Value: 0 } }
            && desk.NewOn(session.Entry.Level).TryGet(out LotClue? tag)
                ? Option.Some(NewTagPicture.Of(session.Entry.Level, tag))
                : Option.None<NewTagPicture>();

        /// <summary>The player has read the card of this kind of tag.</summary>
        public void TagExplained(TagKind kind)
        {
            if (OpenTags.TryGet(out TagDesk? desk))
            {
                desk.Explained(kind);
            }
        }
    }
}
