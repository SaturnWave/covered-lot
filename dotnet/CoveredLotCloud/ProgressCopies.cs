using System;
using System.Threading.Tasks;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The one copy of a caller's progress that their linked phones share (Q114, docs/play-games.md): what a phone sends is
    /// joined with what is kept, so that no phone can take away what another one brought, in whatever order they send, and each
    /// gets back what all of them come to.
    /// </summary>
    public sealed class ProgressCopies
    {
        /// <summary>How many times a call writes the copy when other calls keep changing it between read and write.</summary>
        public const int WriteAttempts = 3;

        private readonly IProgressCopyStore _store;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        public ProgressCopies(IProgressCopyStore store, string player)
        {
            _store = store;
            _player = player;
        }

        /// <summary>GetProgress: the copy kept, if any, and the player's name and sign, if they have them.</summary>
        public async Task<ProgressCopyAnswer> GetAsync()
        {
            CopiedPlayer player = await _store.PlayerAsync(_player);
            return ProgressCopyAnswer.Of(player.Copy.Value, player.Badge);
        }

        /// <summary>
        /// KeepProgress: joins the copy sent, in its own text, with the one kept, and answers what they come to; a copy that brings
        /// nothing new writes nothing. Throws for a text that is no copy and for one that would make the kept copy tell of more
        /// than <see cref="PhoneShares.Most"/> phones, and leaves what is kept as it was.
        /// </summary>
        public async Task<ProgressCopyAnswer> KeepAsync(string copy)
        {
            ProgressCopy sent = StoredCopy.Read(copy, "The copy sent");
            for (int attempt = 1; attempt <= WriteAttempts; attempt++)
            {
                CopiedPlayer player = await _store.PlayerAsync(_player);
                ProgressCopy joined = Joined(player.Copy.Value, sent);
                bool bringsNothing = player.Copy.Value.TryGet(out ProgressCopy? kept) && kept.SaysTheSameAs(joined);
                if (bringsNothing || await _store.TryWriteAsync(_player, player.Copy, joined))
                {
                    return ProgressCopyAnswer.Of(Option.Some(joined), player.Badge);
                }
            }

            throw new InvalidOperationException("Other calls changed the player's copy before every write of it.");
        }

        /// <summary>The copy kept joined with the one sent, which stands alone while none is kept.</summary>
        private static ProgressCopy Joined(Option<ProgressCopy> kept, ProgressCopy sent)
        {
            ProgressCopy joined = kept.TryGet(out ProgressCopy? before) ? before.JoinedWith(sent) : sent;
            return joined.Phones.All.Count <= PhoneShares.Most
                ? joined
                : throw new InvalidOperationException("The player's copy would tell of more phones than one copy is kept for.");
        }
    }
}
