using System;
using System.Security.Cryptography;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// New friend duels' codes: characters of the code's alphabet from the system's cryptographic generator, so that nobody
    /// can work a code out from another (docs/duel-server.md section 5).
    /// </summary>
    public static class FriendCodes
    {
        public static FriendCode New() =>
            FriendCode.Parse(RandomNumberGenerator.GetString(FriendCode.Alphabet, FriendCode.Length)).TryGet(out FriendCode? code)
                ? code
                : throw new InvalidOperationException("The generator gave no friend duel's code: 8 characters of the code's alphabet.");
    }
}
