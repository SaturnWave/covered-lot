using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Players' badges as the tests write them: a name's two numbers, alone or with a sign beside it.</summary>
    internal static class Badges
    {
        public static PlayerBadge Of(int first, int second) => PlayerBadge.Plain(new LeagueName(first, second));

        public static PlayerBadge Of(int first, int second, PlayerSign sign) => new(new LeagueName(first, second), Option.Some(sign));
    }
}
