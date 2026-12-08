using System;
using PuzzleCore;

namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// The motion speed (U18's setting; the design's slider goes from 0.25× to 1.5× in steps of 0.05×): how fast the
    /// stage's motions play against the design's timing. It is a whole percent, 25% to 150% in steps of 5%, and 100% plays
    /// them as designed. The value is stored as its steps from 100%, so every value of the type is a speed the slider
    /// has, and default(MotionSpeed) is 100%.
    /// </summary>
    public readonly struct MotionSpeed : IEquatable<MotionSpeed>
    {
        public const int SlowestPercent = 25;
        public const int FastestPercent = 150;
        public const int StepPercent = 5;
        private const int NormalPercent = 100;

        private readonly int _stepsFromNormal;

        private MotionSpeed(int stepsFromNormal) => _stepsFromNormal = stepsFromNormal;

        /// <summary>The design's speed: 100%.</summary>
        public static MotionSpeed Normal => default;

        /// <summary>The speed as a whole percent of the design's: 25 to 150, a multiple of 5.</summary>
        public int Percent => NormalPercent + (_stepsFromNormal * StepPercent);

        public bool IsSlowest => Percent == SlowestPercent;

        public bool IsFastest => Percent == FastestPercent;

        /// <summary>The speed at this percent; None unless it is 25 to 150 and a multiple of 5.</summary>
        public static Option<MotionSpeed> FromPercent(int percent) =>
            percent >= SlowestPercent && percent <= FastestPercent && percent % StepPercent == 0
                ? Option.Some(new MotionSpeed((percent - NormalPercent) / StepPercent))
                : Option.None<MotionSpeed>();

        /// <summary>One step faster; the fastest stays as it is.</summary>
        public MotionSpeed Faster() => IsFastest ? this : new MotionSpeed(_stepsFromNormal + 1);

        /// <summary>One step slower; the slowest stays as it is.</summary>
        public MotionSpeed Slower() => IsSlowest ? this : new MotionSpeed(_stepsFromNormal - 1);

        public bool Equals(MotionSpeed other) => other._stepsFromNormal == _stepsFromNormal;

        public override bool Equals(object? obj) => obj is MotionSpeed other && Equals(other);

        public override int GetHashCode() => _stepsFromNormal;

        public static bool operator ==(MotionSpeed left, MotionSpeed right) => left.Equals(right);

        public static bool operator !=(MotionSpeed left, MotionSpeed right) => !left.Equals(right);
    }
}
