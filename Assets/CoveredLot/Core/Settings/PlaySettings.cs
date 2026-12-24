using System;
using PuzzleCore;

namespace CoveredLot.Core.Settings
{
    /// <summary>
    /// The player's settings: how a piece is sent out, the motion speed and reduce motion (P12 item 11, U18), and whether the
    /// effects sound and the music plays (P15 item 3). The save keeps them (Q169). A new player, and a save kept before one of
    /// them existed, has the defaults: Drag, 100%, no choice of motion, and both the effects and the music on. Until the
    /// player chooses their motion, it is as their phone is set (Android's Remove animations), which the game says anew at
    /// each start (<see cref="OnAPhoneSetTo"/>) and no save keeps (<see cref="WithoutThePhone"/>).
    /// </summary>
    public sealed class PlaySettings : IEquatable<PlaySettings>
    {
        /// <summary>The settings of a player who has chosen each of them.</summary>
        public PlaySettings(SlideBy slideBy, MotionSpeed speed, Motion motion, SoundSwitch sound, MusicSwitch music)
            : this(slideBy, speed, Option.Some(motion), Motion.Full, sound, music)
        {
        }

        private PlaySettings(SlideBy slideBy, MotionSpeed speed, Option<Motion> chosenMotion, Motion phoneMotion, SoundSwitch sound, MusicSwitch music)
        {
            SlideBy = slideBy;
            Speed = speed;
            ChosenMotion = chosenMotion;
            PhoneMotion = phoneMotion;
            Sound = sound;
            Music = music;
        }

        /// <summary>The defaults: Drag, 100%, no choice of motion, the effects on and the music on.</summary>
        public static PlaySettings Default { get; } =
            new(SlideBy.Drag, MotionSpeed.Normal, Option.None<Motion>(), Motion.Full, SoundSwitch.On, MusicSwitch.On);

        public SlideBy SlideBy { get; }

        public MotionSpeed Speed { get; }

        /// <summary>How the motions play: as the player chose, or else as the phone is set.</summary>
        public Motion Motion => ChosenMotion.Or(PhoneMotion);

        /// <summary>The motion the player chose in the game's settings; None until they do.</summary>
        public Option<Motion> ChosenMotion { get; }

        /// <summary>The motion the phone is set to: reduced where Android's animations are removed, and full until the game says.</summary>
        public Motion PhoneMotion { get; }

        public SoundSwitch Sound { get; }

        public MusicSwitch Music { get; }

        public PlaySettings WithSlideBy(SlideBy slideBy) => new(slideBy, Speed, ChosenMotion, PhoneMotion, Sound, Music);

        public PlaySettings WithSpeed(MotionSpeed speed) => new(SlideBy, speed, ChosenMotion, PhoneMotion, Sound, Music);

        /// <summary>These settings once the player has chosen this motion, whatever the phone is set to.</summary>
        public PlaySettings WithMotion(Motion motion) => new(SlideBy, Speed, Option.Some(motion), PhoneMotion, Sound, Music);

        public PlaySettings WithSound(SoundSwitch sound) => new(SlideBy, Speed, ChosenMotion, PhoneMotion, sound, Music);

        public PlaySettings WithMusic(MusicSwitch music) => new(SlideBy, Speed, ChosenMotion, PhoneMotion, Sound, music);

        /// <summary>These settings on a phone that is set to this motion.</summary>
        public PlaySettings OnAPhoneSetTo(Motion motion) => new(SlideBy, Speed, ChosenMotion, motion, Sound, Music);

        /// <summary>These settings as a save keeps them: with the player's choices, and nothing of what their phone is set to.</summary>
        public PlaySettings WithoutThePhone() => OnAPhoneSetTo(Motion.Full);

        public bool Equals(PlaySettings? other) =>
            other is not null && other.SlideBy == SlideBy && other.Speed == Speed && other.ChosenMotion == ChosenMotion && other.PhoneMotion == PhoneMotion
            && other.Sound == Sound && other.Music == Music;

        public override bool Equals(object? obj) => Equals(obj as PlaySettings);

        public override int GetHashCode() =>
            ((int)SlideBy << 16) ^ (Speed.GetHashCode() << 6) ^ (ChosenMotion.GetHashCode() << 4) ^ ((int)PhoneMotion << 3) ^ ((int)Sound << 2)
            ^ ((int)Music << 1) ^ (ChosenMotion.HasValue ? 1 : 0);
    }
}
