using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core.Sounds;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>What a screen host sounds, written down in order: the tests' speaker, which plays nothing.</summary>
    internal sealed class HeardSounds : ISpeaker
    {
        private readonly List<string> _sounds = new();

        private HeardSounds()
        {
        }

        public MusicLevel Music { get; private set; }

        /// <summary>From now on, what this host sounds.</summary>
        public static HeardSounds From(ScreenHost host)
        {
            var heard = new HeardSounds();
            host.SoundThrough(heard);

            return heard;
        }

        public void Play(SoundFile sound) => _sounds.Add(EventOf(sound));

        public void PlayMusic(MusicLevel level) => Music = level;

        /// <summary>What has sounded since the last call, in order, each by its event: a take of several is told without its number.</summary>
        public string[] Since()
        {
            string[] since = _sounds.ToArray();
            _sounds.Clear();

            return since;
        }

        private static string EventOf(SoundFile sound) =>
            new[] { SoundFile.Clacks, SoundFile.Slides, SoundFile.Tarps, SoundFile.Knocks, SoundFile.Marks }.Any(takes => takes.Contains(sound))
                ? sound.Name.Substring(0, sound.Name.IndexOf("-", StringComparison.Ordinal))
                : sound.Name;
    }
}
