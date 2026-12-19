using System;
using System.Security.Cryptography;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// New duels' ids: 32 hex digits from the system's cryptographic generator, so that two new duels never share an item
    /// (docs/duel-server.md section 1), since Cloud Save has no "create if absent".
    /// </summary>
    public static class DuelIds
    {
        public static DuelId New() =>
            DuelId.Parse(RandomNumberGenerator.GetHexString(DuelId.Length, lowercase: true)).TryGet(out DuelId? duel)
                ? duel
                : throw new InvalidOperationException("The generator gave no duel's id: 32 digits of 0-9 and a-f.");
    }
}
