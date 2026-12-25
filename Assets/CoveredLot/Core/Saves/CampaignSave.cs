using System;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using PuzzleCore.Packs;
using PuzzleCore.Play;
using PuzzleMeta;

namespace CoveredLot.Core.Saves
{
    /// <summary>
    /// What the phone keeps of a player of the campaign between launches (P15 item 9): their progress in the pack, with the
    /// version of the pack it was played on, their gold, their onboarding, their settings, and the shares of their phones in the
    /// gold. The progress goes by the slots of the pack's levels, never by the numbers the player sees: an update may drop
    /// levels, add some and change their boards (Q120), and every number after them then moves. <see cref="CampaignSaves"/> turns
    /// it into the save the navigator plays from, and <see cref="CampaignSaveJson"/> writes it.
    /// </summary>
    public sealed class CampaignSave
    {
        public CampaignSave(PackProgress progress, Gold gold, FirstGame firstGame, int freeSpares, PlaySettings settings, PhoneShares phones)
        {
            if (freeSpares < 0 || freeSpares > Onboarding.FreeSpares)
            {
                throw new ArgumentOutOfRangeException(nameof(freeSpares), freeSpares, "A player has 0 to 2 free spares.");
            }

            Progress = progress;
            Gold = gold;
            FirstGame = firstGame;
            FreeSpares = freeSpares;
            Settings = settings.WithoutThePhone();
            Phones = phones;
        }

        /// <summary>The levels the player has won with their stars, their place, and the wins an update left without a slot.</summary>
        public PackProgress Progress { get; }

        public Gold Gold { get; }

        /// <summary>Whether the player's first game is over: at their first won level (Q97).</summary>
        public FirstGame FirstGame { get; }

        /// <summary>The free spares the onboarding has given the player: 0 to 2.</summary>
        public int FreeSpares { get; }

        /// <summary>The player's settings, with nothing of what their phone is set to.</summary>
        public PlaySettings Settings { get; }

        /// <summary>
        /// The shares of the player's phones, once they are linked (docs/play-games.md): this one's as it last sent it, and the
        /// others' as it last heard of them. They lie here because the gold holds them, and both change in one write.
        /// </summary>
        public PhoneShares Phones { get; }

        /// <summary>This save with its progress carried to another version of the pack: an update moves nothing else (Q120).</summary>
        internal CampaignSave With(PackProgress progress) => new(progress, Gold, FirstGame, FreeSpares, Settings, Phones);
    }
}
