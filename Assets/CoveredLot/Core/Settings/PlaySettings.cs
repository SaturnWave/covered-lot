using System;

namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// The player's settings (P12 item 11, U18): how a piece is sent out, the motion speed and reduce motion. The save keeps
    /// them (Q169). A new player, and a save kept before they existed, has the defaults: Drag, 100% and full motion.
    /// </summary>
    public sealed class PlaySettings : IEquatable<PlaySettings>
    {
        public PlaySettings(SlideBy slideBy, MotionSpeed speed, Motion motion)
        {
            SlideBy = slideBy;
            Speed = speed;
            Motion = motion;
        }

        /// <summary>The defaults: Drag, 100% and full motion.</summary>
        public static PlaySettings Default { get; } = new(SlideBy.Drag, MotionSpeed.Normal, Motion.Full);

        public SlideBy SlideBy { get; }

        public MotionSpeed Speed { get; }

        public Motion Motion { get; }

        public PlaySettings WithSlideBy(SlideBy slideBy) => new(slideBy, Speed, Motion);

        public PlaySettings WithSpeed(MotionSpeed speed) => new(SlideBy, speed, Motion);

        public PlaySettings WithMotion(Motion motion) => new(SlideBy, Speed, motion);

        public bool Equals(PlaySettings? other) =>
            other is not null && other.SlideBy == SlideBy && other.Speed == Speed && other.Motion == Motion;

        public override bool Equals(object? obj) => Equals(obj as PlaySettings);

        public override int GetHashCode() => ((int)SlideBy << 16) ^ (Speed.GetHashCode() << 4) ^ (int)Motion;
    }
}
