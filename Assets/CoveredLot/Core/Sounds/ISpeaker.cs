namespace CoveredLot.Core.Sounds
{
    /// <summary>What the game sounds through.</summary>
    public interface ISpeaker
    {
        /// <summary>Plays the sound once, over whatever still sounds.</summary>
        void Play(SoundFile sound);

        /// <summary>Brings the music to this level by and by. Told the level it has, it changes nothing.</summary>
        void PlayMusic(MusicLevel level);
    }
}
