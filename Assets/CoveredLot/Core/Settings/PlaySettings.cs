using System;

namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// The player's settings: how a piece is sent out, the motion speed and reduce motion (P12 item 11, U18), and whether the
    /// effects sound and the music plays (P15 item 3). The save keeps them (Q169). A new player, and a save kept before one of
    /// them existed, has the defaults: Drag, 100%, full motion, and both the effects and the music on.
    /// </summary>
    public sealed class PlaySettings : IEquatable<PlaySettings>
    {
        public PlaySettings(SlideBy slideBy, MotionSpeed speed, Motion motion, SoundSwitch sound, MusicSwitch music)
        {
            SlideBy = slideBy;
            Speed = speed;
            Motion = motion;
            Sound = sound;
            Music = music;
        }

        /// <summary>The defaults: Drag, 100%, full motion, the effects on and the music on.</summary>
        public static PlaySettings Default { get; } = new(SlideBy.Drag, MotionSpeed.Normal, Motion.Full, SoundSwitch.On, MusicSwitch.On);

        public SlideBy SlideBy { get; }

        public MotionSpeed Speed { get; }

        public Motion Motion { get; }

        public SoundSwitch Sound { get; }

        public MusicSwitch Music { get; }

        public PlaySettings WithSlideBy(SlideBy slideBy) => new(slideBy, Speed, Motion, Sound, Music);

        public PlaySettings WithSpeed(MotionSpeed speed) => new(SlideBy, speed, Motion, Sound, Music);

        public PlaySettings WithMotion(Motion motion) => new(SlideBy, Speed, motion, Sound, Music);

        public PlaySettings WithSound(SoundSwitch sound) => new(SlideBy, Speed, Motion, sound, Music);

        public PlaySettings WithMusic(MusicSwitch music) => new(SlideBy, Speed, Motion, Sound, music);

        public bool Equals(PlaySettings? other) =>
            other is not null && other.SlideBy == SlideBy && other.Speed == Speed && other.Motion == Motion && other.Sound == Sound && other.Music == Music;

        public override bool Equals(object? obj) => Equals(obj as PlaySettings);

        public override int GetHashCode() =>
            ((int)SlideBy << 16) ^ (Speed.GetHashCode() << 4) ^ ((int)Sound << 2) ^ ((int)Music << 1) ^ (int)Motion;
    }
}
