using System.Collections.Generic;
using CoveredLot.Core.Sounds;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>A speaker that writes down what it is told to play, each sound by its name, and each level of the music.</summary>
    internal sealed class RecordingSpeaker : ISpeaker
    {
        public List<string> Played { get; } = new();

        public List<MusicLevel> Music { get; } = new();

        public void Play(SoundFile sound) => Played.Add(sound.Name);

        public void PlayMusic(MusicLevel level) => Music.Add(level);
    }
}
