using System;
using System.Collections.Generic;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleMeta;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the fail card shows under its sentence (P12 item 5), from the fail's choices: a row for each choice beyond the
    /// free retry and leaving, in the screen's order (the spare and the rewind for test gold, then the rewarded ad), or the
    /// onboarding's free spare; and on a fail screen that sells something, the player's gold. A rewind's row offers its
    /// lengths, 1 to the limit, under its line. The user's design shows no such card, so it is built from the design's
    /// parts (Q128).
    /// </summary>
    public sealed class FailCardPicture
    {
        private FailCardPicture(ReadOnlyArray<OfferRowPicture> rows, Option<string> goldLine)
        {
            Rows = rows;
            GoldLine = goldLine;
        }

        /// <summary>The rows, in the order the card stacks them; none when the fail offers only the free retry.</summary>
        public ReadOnlyArray<OfferRowPicture> Rows { get; }

        /// <summary>
        /// "Your gold: 230" on a fail screen that sells something; None otherwise, and on a fail screen that sells nothing
        /// (neither a near miss nor a rewind that wins), where the gold would stand alone with nothing to spend it on.
        /// </summary>
        public Option<string> GoldLine { get; }

        /// <summary>The card of the fail the navigator shows now, with the player's gold; None while no fail shows its choices.</summary>
        public static Option<FailCardPicture> Of(Navigator navigator) =>
            navigator.FailShown.TryGet(out FailChoices? choices)
                ? Option.Some(Of(choices, navigator.Gold, navigator.CanAfford))
                : Option.None<FailCardPicture>();

        /// <summary>The card of the fail's choices, with the player's gold and whether it pays for each paid option.</summary>
        public static FailCardPicture Of(FailChoices choices, Gold balance, Func<PaidOption, bool> affordable)
        {
            switch (choices)
            {
                case FailChoices.RetryOnly:
                    return new FailCardPicture(ReadOnlyArray.Empty<OfferRowPicture>(), Option.None<string>());
                case FailChoices.FreeSpare:
                    return new FailCardPicture(ReadOnlyArray.Of(OfferRowPicture.FreeSpare()), Option.None<string>());
                case FailChoices.Screen screen:
                    var rows = new List<OfferRowPicture>();
                    foreach (PaidOption option in screen.Paid)
                    {
                        rows.Add(OfferRowPicture.Selling(option, screen.RewindLimit, affordable(option)));
                    }

                    Option<string> goldLine = rows.Count > 0 ? Option.Some(Copy.GoldLine(balance)) : Option.None<string>();
                    return new FailCardPicture(ReadOnlyArray.CopyOf(rows), goldLine);
                default:
                    throw new ArgumentOutOfRangeException(nameof(choices), "The fail card has no picture for this kind of fail choices.");
            }
        }
    }

    /// <summary>
    /// One row of the fail card: its option (None for the onboarding's free spare), its words and price, whether the player
    /// can take it, and for a rewind the lengths its picker offers, with their line.
    /// </summary>
    public sealed class OfferRowPicture
    {
        private OfferRowPicture(Option<PaidOption> paid, string label, string price, bool canTake, ReadOnlyArray<RewindLengthPicture> lengths, string lengthsLine)
        {
            Paid = paid;
            Label = label;
            Price = price;
            CanTake = canTake;
            Lengths = lengths;
            LengthsLine = lengthsLine;
        }

        /// <summary>The paid option the row sells; None for the free spare.</summary>
        public Option<PaidOption> Paid { get; }

        /// <summary>"+1 bay", "Rewind", "Watch an ad: +1 bay", "Watch an ad: rewind" or "+1 bay, free".</summary>
        public string Label { get; }

        /// <summary>"150 gold" or "50 gold" for a gold option, "Not enough gold" when the player's gold is short; empty otherwise.</summary>
        public string Price { get; }

        /// <summary>Whether the player can take the row: a gold option only when their gold covers its price.</summary>
        public bool CanTake { get; }

        /// <summary>The rewind's lengths, 1 to the limit; none for a spare.</summary>
        public ReadOnlyArray<RewindLengthPicture> Lengths { get; }

        /// <summary>"Up to 3 moves" for a rewind (Q129); empty for a spare.</summary>
        public string LengthsLine { get; }

        internal static OfferRowPicture FreeSpare() =>
            new(Option.None<PaidOption>(), Copy.FreeSpareOffer, string.Empty, canTake: true, ReadOnlyArray.Empty<RewindLengthPicture>(), string.Empty);

        internal static OfferRowPicture Selling(PaidOption option, MoveCount rewindLimit, bool affordable)
        {
            (string label, Option<Gold> price, bool rewinds) = option switch
            {
                PaidOption.SpareForGold => (Copy.SpareOffer, Option.Some(TestGold.SparePrice), false),
                PaidOption.RewindForGold => (Copy.RewindOffer, Option.Some(TestGold.RewindPrice), true),
                PaidOption.AdForSpare => (Copy.AdForSpareOffer, Option.None<Gold>(), false),
                PaidOption.AdForRewind => (Copy.AdForRewindOffer, Option.None<Gold>(), true),
                _ => throw new ArgumentOutOfRangeException(nameof(option), option, "The fail card has no row for this paid option."),
            };
            string priceText = price.TryGet(out Gold gold) ? (affordable ? Copy.GoldPrice(gold) : Copy.NotEnoughGold) : string.Empty;
            var lengths = new List<RewindLengthPicture>();
            if (rewinds)
            {
                for (int moves = 1; moves <= rewindLimit.Value; moves++)
                {
                    lengths.Add(new RewindLengthPicture(new MoveCount(moves)));
                }
            }

            return new(Option.Some(option), label, priceText, affordable, ReadOnlyArray.CopyOf(lengths), rewinds ? Copy.RewindLine(rewindLimit) : string.Empty);
        }
    }

    /// <summary>One length of the rewind's picker: the moves it goes back, and its button's words, "2".</summary>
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
