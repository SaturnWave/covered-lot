using CoveredLot.Core.Duels;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The duels' ticket on the home screen (Q168), as the design the user picked draws it (docs/design-q198/pick/home.html):
    /// what a duel is until the player has been on the duels' page, and then their rating and what is up with their duels.
    /// </summary>
    public sealed class DuelTicketPicture
    {
        private DuelTicketPicture(DuelsPage page)
        {
            Badge = page.IsNew ? Option.Some(Copy.NewBadge) : Option.None<string>();
            Rule = page.IsNew ? ReadOnlyArray.Of(Copy.SameLotTop, Copy.SameLotBottom) : ReadOnlyArray.Empty<string>();
            Rating = page.Rating.TryGet(out ShownRating rating) ? Copy.RatingOf(rating) : Copy.NoRatingYet;
            AsksForThePlayer = page.Open.HasValue || page.Unsent.HasValue || page.NewResults > 0;
            State = page.IsNew ? Option.None<string>() : Option.Some(StateOf(page));
        }

        public string Name { get; } = Copy.DuelTitle;

        /// <summary>"NEW", until the player has been on the duels' page; None after.</summary>
        public Option<string> Badge { get; }

        /// <summary>What a duel is, on two lines, in place of the rating while the ticket is new; none after.</summary>
        public ReadOnlyArray<string> Rule { get; }

        /// <summary>"1,586"</summary>
        public string Rating { get; }

        /// <summary>"RATING", beside it.</summary>
        public string RatingWord { get; } = Copy.DuelRating;

        /// <summary>What is up with the player's duels, "1 NEW RESULT"; None while the ticket is new.</summary>
        public Option<string> State { get; }

        /// <summary>Whether the state is one the player should see to, which prints it red.</summary>
        public bool AsksForThePlayer { get; }

        public static DuelTicketPicture Of(DuelsPage page) => new(page);

        /// <summary>The one thing the ticket has room for: a try that is not in comes first, then what is new, then what waits.</summary>
        private static string StateOf(DuelsPage page) =>
            page.Open.HasValue ? Copy.TicketTryOpen
            : page.Unsent.HasValue ? Copy.NotSentStart + " " + Copy.NotSentEnd
            : page.NewResults > 0 ? Copy.NewResults(page.NewResults)
            : page.Waiting.Count > 0 ? Copy.WaitingInShort(page.Waiting.Count)
            : Copy.DuelStart;
    }
}
