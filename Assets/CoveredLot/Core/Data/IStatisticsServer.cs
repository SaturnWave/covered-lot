using System;

namespace CoveredLot.Core.Data
{
    /// <summary>Unity's statistics as the game reaches them (Q112): an address on the web that takes events, without a sign-in.</summary>
    public interface IStatisticsServer
    {
        /// <summary>Sends them this body, {"eventList":[…]}, and says what they made of it, once, on the game's thread.</summary>
        void Post(string body, Action<StatisticsAnswer> answered);
    }
}
