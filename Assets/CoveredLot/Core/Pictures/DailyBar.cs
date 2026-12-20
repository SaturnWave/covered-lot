using CoveredLot.Core.Layout;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A bar of everyone's first tries at the day's lot: how many players' tries came to the same end, against the fullest bar.</summary>
    public sealed class DailyBar
    {
        /// <summary>The height a bar keeps however few players it counts, so that it is still seen.</summary>
        private const int LeastHeight = 6;

        private readonly int _players;
        private readonly int _mostPlayers;

        /// <param name="players">The players the bar counts.</param>
        /// <param name="mostPlayers">The players the fullest bar counts.</param>
        /// <param name="label">The word under the bar.</param>
        /// <param name="isYours">Whether the player's own first try is in the bar.</param>
        /// <param name="isPar">Whether the bar counts the wins at par.</param>
        internal DailyBar(int players, int mostPlayers, string label, bool isYours, bool isPar)
        {
            _players = players;
            _mostPlayers = mostPlayers;
            Players = Copy.PlayerCount(players);
            Label = label;
            IsYours = isYours;
            IsPar = isPar;
        }

        /// <summary>The count over the bar: "391".</summary>
        public string Players { get; }

        /// <summary>What the bar counts, under it: the most bays its wins had in use, "4"; or "NOT SOLVED".</summary>
        public string Label { get; }

        /// <summary>Whether the player's own first try is in the bar, which then is a piece of the game with "YOU" at it.</summary>
        public bool IsYours { get; }

        /// <summary>Whether the bar counts the wins at par, after which the flag stands.</summary>
        public bool IsPar { get; }

        /// <summary>The bar's height where the fullest one is this high.</summary>
        public VerticalPanelUnits HeightIn(VerticalPanelUnits fullest)
        {
            long height = _mostPlayers == 0 ? 0 : (((long)fullest.Value * _players * 2) + _mostPlayers) / (2L * _mostPlayers);
            return new VerticalPanelUnits(height < LeastHeight ? LeastHeight : (int)height);
        }
    }
}
