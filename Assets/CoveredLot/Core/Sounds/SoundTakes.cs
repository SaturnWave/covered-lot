using System;
using PuzzleCore;

namespace CoveredLot.Core.Sounds
{
    /// <summary>
    /// The takes of one event, taken so that no two running are the same: the ear soon knows a sound that repeats. The order
    /// is a fixed xorshift sequence, as the lot's scatter is, so the same play sounds the same each time.
    /// </summary>
    internal sealed class SoundTakes
    {
        private readonly ReadOnlyArray<SoundFile> _takes;
        private uint _state = 0x9E3779B9u;
        private int _last;

        /// <param name="takes">Two at least.</param>
        public SoundTakes(ReadOnlyArray<SoundFile> takes)
        {
            if (takes.Count < 2)
            {
                throw new ArgumentException("An event with one take has nothing to choose from.", nameof(takes));
            }

            _takes = takes;
        }

        public SoundFile Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;

            // On by one to all but one, and so never back to the last.
            int on = 1 + (int)(_state % (uint)(_takes.Count - 1));
            _last = (_last + on) % _takes.Count;

            return _takes[_last];
        }
    }
}
