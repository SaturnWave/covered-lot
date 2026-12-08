using System.Collections.Generic;
using UnityEngine;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The time of each frame since the bot's step began, as Unity measures it between frames, for the frames the report
    /// gives as levels open and at fails. It lives through the scene's loads, as the bot does, until the run ends.
    /// </summary>
    internal sealed class FrameClock : MonoBehaviour
    {
        /// <summary>The most frames a step keeps, a minute's at the game's 60 a second: no step waits that long.</summary>
        private const int MostFrames = 3600;

        private readonly List<float> _since = new();

        public static FrameClock Add()
        {
            var holder = new GameObject(nameof(FrameClock));
            DontDestroyOnLoad(holder);
            return holder.AddComponent<FrameClock>();
        }

        /// <summary>Starts the count again: the frames from here on are the next step's.</summary>
        public void Mark() => _since.Clear();

        /// <summary>The times of the frames since the last mark, in milliseconds.</summary>
        public IReadOnlyList<float> Since() => _since.ToArray();

        public void Remove() => Destroy(gameObject);

        private void Update()
        {
            if (_since.Count < MostFrames)
            {
                _since.Add(Time.unscaledDeltaTime * 1000f);
            }
        }
    }
}
