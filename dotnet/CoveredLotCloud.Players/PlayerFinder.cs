using System.IO;
using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLotCloud.Players
{
    /// <summary>Finds whose code a code is among players' ids (<see cref="PlayerCode"/>).</summary>
    public static class PlayerFinder
    {
        /// <summary>The first of the ids, a line each, that has the code; None when none of them has.</summary>
        public static Option<string> Find(PlayerCode code, TextReader ids)
        {
            while (ids.ReadLine() is string id)
            {
                if (PlayerCode.Of(id).Equals(code))
                {
                    return Option.Some(id);
                }
            }

            return Option.None<string>();
        }
    }
}
