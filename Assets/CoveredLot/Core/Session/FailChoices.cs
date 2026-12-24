using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// P10's onboarding of the fail screen (docs/grilling/p14/economy-sim.md, its onboarding row): no fail screen before
    /// Level 12, where the fail offer first appears; on Levels 5 to 11 the first two near-miss fails each show the spare bay
    /// for free instead, a sample of what the offer sells. The numbers are the forms' level numbers (the warm-up, Levels 1
    /// to 11, is the same in both forms). The Example, which is no level of a form, shows no screen.
    /// </summary>
    public static class Onboarding
    {
        /// <summary>The first level whose fails may show the fail offer.</summary>
        public static LevelNumber FirstOfferLevel => new(12);

        /// <summary>The first level whose near-miss fails may show the free spare.</summary>
        public static LevelNumber FirstFreeSpareLevel => new(5);

        /// <summary>How many free spares a player has, at most.</summary>
        public const int FreeSpares = 2;
    }

    /// <summary>
    /// What a fail shows beside the free retry and leaving (P12 item 5): nothing more; P10's onboarding sample, the spare
    /// bay for free; the fail screen with the paid options of the one fail offer (FailOffer.Eligible, shared §7); or, once the
    /// screen's ad has brought a rewind, that rewind. Closed set.
    /// </summary>
    public abstract class FailChoices
    {
        private FailChoices()
        {
        }

        /// <summary>No fail screen: only the free retry and leaving.</summary>
        public sealed class RetryOnly : FailChoices
        {
            internal RetryOnly()
            {
            }
        }

        /// <summary>P10's onboarding sample: the spare bay for free.</summary>
        public sealed class FreeSpare : FailChoices
        {
            internal FreeSpare()
            {
            }
        }

        /// <summary>
        /// The fail screen, which counts toward the game session's four (FailOffer.ScreensPerSession) even with no paid
        /// option: its paid options, in the engine's order, and the longest rewind its picker offers.
        /// </summary>
        public sealed class Screen : FailChoices
        {
            internal Screen(ReadOnlyArray<PaidOption> paid, MoveCount rewindLimit)
            {
                Paid = paid;
                RewindLimit = rewindLimit;
            }

            public ReadOnlyArray<PaidOption> Paid { get; }

            /// <summary>The longest rewind the attempt allows at the fail: no length on the card goes past it, and its sentence names it.</summary>
            public MoveCount RewindLimit { get; }
        }

        /// <summary>
        /// The player has watched the fail screen's ad for a rewind: the rewind is theirs, and how far back is still theirs to
        /// say.
        /// </summary>
        public sealed class EarnedRewind : FailChoices
        {
            internal EarnedRewind(Screen offer) => Offer = offer;

            /// <summary>The fail screen whose ad they watched.</summary>
            public Screen Offer { get; }
        }

        /// <summary>
        /// The choices of a fail at <paramref name="level"/> (None for the Example), with the facts of the fail, the free
        /// spares the player has had, whether the attempt's spare is taken, the fail screens of this game session and the
        /// rewarded ads' caps: before Level 5 none; on Levels 5 to 11 the free spare, on a near miss while the attempt's
        /// spare is unused, until the player has had two; from Level 12 the fail offer, in Campaign, for a fail that has
        /// shown no screen yet (the caller decides each fail once), with no rewarded ad where <paramref name="ads"/> is
        /// None (Q200).
        /// </summary>
        public static FailChoices For(
            Option<LevelNumber> level,
            OfferFacts facts,
            int freeSparesHad,
            bool spareUsed,
            OfferCount screensThisSession,
            RewardedAdCapState adCap,
            RewardedAds ads)
        {
            if (!level.TryGet(out LevelNumber number) || number.Value < Onboarding.FirstFreeSpareLevel.Value)
            {
                return new RetryOnly();
            }

            if (number.Value < Onboarding.FirstOfferLevel.Value)
            {
                bool givesSample = facts.NearMiss is NearMiss.Yes && !spareUsed && freeSparesHad < Onboarding.FreeSpares;
                return givesSample ? new FreeSpare() : new RetryOnly();
            }

            var context = new OfferContext(
                PlayMode.Campaign,
                facts.NearMiss,
                facts.RewindReach,
                screensThisSession,
                FailScreen.NotYetShown,
                spareUsed ? SpareUse.Used : SpareUse.Unused,
                adCap);
            return FailOffer.Eligible(context) switch
            {
                OfferSet.RetryOnly => new RetryOnly(),
                OfferSet.Screen screen => new Screen(Offered(screen.Paid, ads), facts.RewindLimit),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        /// <summary>The engine's paid options, in its order, less the rewarded ads where the build offers none.</summary>
        private static ReadOnlyArray<PaidOption> Offered(ReadOnlyArray<PaidOption> paid, RewardedAds ads) => ads switch
        {
            RewardedAds.Simulated => paid,
            RewardedAds.None => WithoutAds(paid),
            _ => throw new ArgumentOutOfRangeException(nameof(ads), ads, "The fail offer knows no such kind of rewarded ads."),
        };

        private static ReadOnlyArray<PaidOption> WithoutAds(ReadOnlyArray<PaidOption> paid)
        {
            var offered = new List<PaidOption>();
            foreach (PaidOption option in paid)
            {
                if (option is not (PaidOption.AdForSpare or PaidOption.AdForRewind))
                {
                    offered.Add(option);
                }
            }

            return ReadOnlyArray.CopyOf(offered);
        }
    }
}
