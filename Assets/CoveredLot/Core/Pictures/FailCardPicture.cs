using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleMeta;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The fail card with its rescues, as drawn (Q234; docs/design-q198/pick/notes-fail.md): the free retry first, then what can
    /// still win, one more bay, a rewind and an ad, each beside the others and none larger than the retry; why they stand there;
    /// the player's gold while something on the card costs gold; and the way out. A fail that nothing can save has no rescue: it
    /// keeps the plain card with its own sentence.
    /// </summary>
    public sealed class FailCardPicture
    {
        private FailCardPicture(ReadOnlyArray<RescuePicture> rescues, Option<string> why, Option<string> gold, string wayOut)
        {
            Rescues = rescues;
            Why = why;
            Gold = gold;
            WayOut = wayOut;
        }

        public string Retry { get; } = Copy.RetryWord;

        public string RetryCost { get; } = Copy.FreeWord;

        /// <summary>The rescues in the card's order; none when the fail leaves only the free retry.</summary>
        public ReadOnlyArray<RescuePicture> Rescues { get; }

        /// <summary>"One more bay or a rewind can still win."; None without a rescue.</summary>
        public Option<string> Why { get; }

        /// <summary>"230", the player's gold; None while nothing on the card costs gold, where it would have nothing to stand for.</summary>
        public Option<string> Gold { get; }

        /// <summary>"HOME", or "LEVELS" for the owner who came from the level list.</summary>
        public string WayOut { get; }

        /// <summary>The card of the fail on screen; None while no fail shows its choices.</summary>
        public static Option<FailCardPicture> Of(Navigator navigator) =>
            navigator.Screen is AppScreen.Playing playing && navigator.FailShown.TryGet(out FailChoices? choices)
                ? Option.Some(Of(choices, playing.Session, navigator.Gold, navigator.WorthOf, navigator.LeavesHome))
                : Option.None<FailCardPicture>();

        /// <param name="choices">The fail's choices.</param>
        /// <param name="session">The attempt that failed.</param>
        /// <param name="gold">The player's gold.</param>
        /// <param name="worthOf">What a price in gold is in money, as the player's store writes it.</param>
        /// <param name="leavesHome">Whether the way out goes to the home screen, not to the level list.</param>
        public static FailCardPicture Of(FailChoices choices, GameSession session, Gold gold, Func<Gold, Option<string>> worthOf, bool leavesHome)
        {
            string wayOut = Copy.Caps(leavesHome ? Copy.Home : Copy.Levels);
            switch (choices)
            {
                case FailChoices.RetryOnly:
                    return Plain(wayOut);
                case FailChoices.FreeSpare:
                    return new FailCardPicture(
                        ReadOnlyArray.Of<RescuePicture>(new RescuePicture.OneMoreBay(LastParked(session), new RescueTerms.Free())),
                        Option.Some(Copy.BayWins), Option.None<string>(), wayOut);
                case FailChoices.EarnedRewind earned:
                    return new FailCardPicture(
                        ReadOnlyArray.Of<RescuePicture>(new RescuePicture.Rewind(LastToLeave(session), earned.Offer.RewindLimit, new RescueTerms.Free())),
                        Option.Some(Copy.RewindWins(earned.Offer.RewindLimit)), Option.None<string>(), wayOut);
                case FailChoices.Screen { Paid: { Count: 0 } }:
                    return Plain(wayOut);
                case FailChoices.Screen screen:
                    return new FailCardPicture(
                        ReadOnlyArray.CopyOf(screen.Paid.Select(option => RescueFor(option, screen.RewindLimit, session, price => TermsOf(price, gold, worthOf))).ToList()),
                        Option.Some(WhyOf(screen)), Option.Some(Copy.GoldFigure(gold)), wayOut);
                default:
                    throw new ArgumentOutOfRangeException(nameof(choices), "The fail card has no picture for this kind of fail choices.");
            }
        }

        private static FailCardPicture Plain(string wayOut) =>
            new(ReadOnlyArray.Empty<RescuePicture>(), Option.None<string>(), Option.None<string>(), wayOut);

        private static RescuePicture RescueFor(PaidOption option, MoveCount rewindLimit, GameSession session, Func<Gold, RescueTerms> termsOf) => option switch
        {
            PaidOption.SpareForGold => new RescuePicture.OneMoreBay(LastParked(session), termsOf(TestGold.SparePrice)),
            PaidOption.RewindForGold => new RescuePicture.Rewind(LastToLeave(session), rewindLimit, termsOf(TestGold.RewindPrice)),
            PaidOption.AdForSpare => new RescuePicture.WatchAnAd(Copy.OneMoreBay),
            PaidOption.AdForRewind => new RescuePicture.WatchAnAd(Copy.RewindWord),
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, "The fail card has no rescue for this paid option."),
        };

        private static RescueTerms TermsOf(Gold price, Gold gold, Func<Gold, Option<string>> worthOf)
        {
            Option<string> worth = worthOf(price).TryGet(out string? money) ? Option.Some(Copy.Worth(money)) : Option.None<string>();

            return new RescueTerms.ForGold(Copy.GoldPriceTag(price), worth, reaches: price.Value <= gold.Value);
        }

        /// <summary>The engine offers the ad only beside what it brings, so the options for gold say it all.</summary>
        private static string WhyOf(FailChoices.Screen screen) =>
            !screen.Paid.Contains(PaidOption.SpareForGold) ? Copy.RewindWins(screen.RewindLimit)
            : screen.Paid.Contains(PaidOption.RewindForGold) ? Copy.BayOrRewindWins
            : Copy.BayWins;

        /// <summary>The colours that wait in the last bays of the strip, the last parked first, as many as its drawn end shows.</summary>
        private static ReadOnlyArray<Swatch> LastParked(GameSession session)
        {
            var parked = new List<Swatch>();
            ReadOnlyArray<BayPicture> bays = HudPicture.Of(session).Bays;
            for (int place = bays.Count - 1; place >= 0 && parked.Count < RescuePicture.OneMoreBay.MostParked; place--)
            {
                if (bays[place] is BayPicture.Filled filled)
                {
                    parked.Add(filled.Swatch);
                }
            }

            return ReadOnlyArray.CopyOf(parked);
        }

        /// <summary>The colour of the vehicle whose leaving lost the level: a rewind takes it back first.</summary>
        private static Swatch LastToLeave(GameSession session) => session.LastTap is TapFeedback.Moved moved
            ? Palette.SwatchOf(session.Entry.Level.Vehicles[moved.Piece.Value].Colour)
            : throw new InvalidOperationException("A level is lost by a vehicle that left.");
    }

    /// <summary>One rescue of the fail card. Closed set.</summary>
    public abstract class RescuePicture
    {
        private RescuePicture()
        {
        }

        /// <summary>Whether the player can take it now: what their gold does not reach stands there dull.</summary>
        public abstract bool CanTake { get; }

        /// <summary>One more bay, held over the end of the full strip.</summary>
        public sealed class OneMoreBay : RescuePicture
        {
            /// <summary>How many of the strip's last vehicles the drawing has room for.</summary>
            public const int MostParked = 3;

            internal OneMoreBay(ReadOnlyArray<Swatch> lastParked, RescueTerms terms)
            {
                LastParked = lastParked;
                Terms = terms;
            }

            public string OneMore { get; } = Copy.OneMore;

            public string Bay { get; } = Copy.BayWord;

            /// <summary>The colours that wait in the strip's last bays, the last parked first.</summary>
            public ReadOnlyArray<Swatch> LastParked { get; }

            public RescueTerms Terms { get; }

            public override bool CanTake => Terms.CanTake;
        }

        /// <summary>A rewind, a plate for each length.</summary>
        public sealed class Rewind : RescuePicture
        {
            /// <summary>The card has room for so many lengths.</summary>
            private const int MostLengths = 3;

            internal Rewind(Swatch lastIn, MoveCount limit, RescueTerms terms)
            {
                LastIn = lastIn;
                Lengths = LengthsUpTo(limit);
                Terms = terms;
            }

            public string Word { get; } = Copy.RewindWord;

            public string MovesBack { get; } = Copy.MovesBack;

            /// <summary>The colour of the vehicle that comes back first.</summary>
            public Swatch LastIn { get; }

            public ReadOnlyArray<RewindLengthPicture> Lengths { get; }

            public RescueTerms Terms { get; }

            public override bool CanTake => Terms.CanTake;

            /// <summary>
            /// The lengths the card offers: every one up to three; past that the shortest, the longest and one between them, 1 2 4
            /// and 1 3 5. A longer rewind wins wherever a shorter one does, so the longest is always there.
            /// </summary>
            private static ReadOnlyArray<RewindLengthPicture> LengthsUpTo(MoveCount limit)
            {
                int longest = limit.Value;
                int[] moves = longest <= MostLengths ? Enumerable.Range(1, longest).ToArray() : new[] { 1, (longest + 1) / 2, longest };

                return ReadOnlyArray.CopyOf(moves.Select(length => new RewindLengthPicture(new MoveCount(length))).ToList());
            }
        }

        /// <summary>An advertisement on its board, and what it brings.</summary>
        public sealed class WatchAnAd : RescuePicture
        {
            internal WatchAnAd(string brings) => Brings = brings;

            public string Watch { get; } = Copy.WatchAnAdLines[0];

            public string AnAd { get; } = Copy.WatchAnAdLines[1];

            /// <summary>"+1 BAY" or "REWIND"</summary>
            public string Brings { get; }

            public override bool CanTake => true;
        }
    }

    /// <summary>What a rescue costs. Closed set.</summary>
    public abstract class RescueTerms
    {
        private RescueTerms()
        {
        }

        internal abstract bool CanTake { get; }

        /// <summary>The onboarding's spare bay (P10), and a rewind that an ad has brought.</summary>
        public sealed class Free : RescueTerms
        {
            internal Free()
            {
            }

            public string Words { get; } = Copy.FreeWord;

            internal override bool CanTake => true;
        }

        public sealed class ForGold : RescueTerms
        {
            internal ForGold(string price, Option<string> worth, bool reaches)
            {
                Price = price;
                Worth = worth;
                CanTake = reaches;
            }

            /// <summary>"150 GOLD"</summary>
            public string Price { get; }

            /// <summary>"WORTH $0.50" (K24); None while no gold is sold to the player, or the store has not said for how much.</summary>
            public Option<string> Worth { get; }

            internal override bool CanTake { get; }
        }
    }

    /// <summary>One length of a rewind: the moves it goes back, and its plate's words, "2".</summary>
    public sealed class RewindLengthPicture
    {
        internal RewindLengthPicture(MoveCount moves)
        {
            Moves = moves;
            Label = Copy.RewindLength(moves);
        }

        public MoveCount Moves { get; }

        public string Label { get; }
    }
}
