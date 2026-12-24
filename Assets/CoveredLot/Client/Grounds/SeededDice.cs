using System;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// A row of numbers that is the same for the same seed every time, so that a pattern is always the same drawing
    /// (docs/design-q198/pick/grounds.js, "dice").
    /// </summary>
    internal sealed class SeededDice
    {
        private const long Factor = 16_807;
        private const long Modulus = 2_147_483_647;

        private long _state;

        public SeededDice(int seed)
        {
            _state = seed;

            // The first number says little but how large the seed is.
            _ = Next();
        }

        /// <summary>The next number, from 0 to just under 1.</summary>
        public float Roll() => (float)Next();

        /// <summary>The next number as one of so many, counted from 0.</summary>
        public int Pick(int count) => (int)Math.Floor(Next() * count);

        private double Next()
        {
            _state = _state * Factor % Modulus;
            return (_state - 1) / (double)(Modulus - 1);
        }
    }
}
