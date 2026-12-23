using CoveredLot.Client;
using CoveredLot.Core.Sounds;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The game's speaker on the device (P15 item 3), with its ears shut, so that nothing is heard: the sounds are there and lie
    /// ready, and the music comes by and by to the level that is asked for, is silent under another app's and out of the
    /// player's sight, and comes back from silence.
    /// </summary>
    [HostileCulture]
    public sealed class PhoneSpeakerTests
    {
        /// <summary>Long enough for the music to come to any level.</summary>
        private const float AWhile = 3f;

        private float _ears;
        private bool _isAlone;
        private GameObject _game = null!;
        private PhoneSpeaker _speaker = null!;

        [SetUp]
        public void MakeASpeakerThatNobodyHears()
        {
            _ears = AudioListener.volume;
            AudioListener.volume = 0f;
            _isAlone = true;
            _game = new GameObject("Speaker");
            _speaker = new PhoneSpeaker(_game, () => _isAlone);
        }

        [TearDown]
        public void OpenTheEars()
        {
            Object.DestroyImmediate(_game);
            AudioListener.volume = _ears;
        }

        [Test]
        public void Every_effect_lies_ready_in_memory_and_the_music_is_read_as_it_plays()
        {
            foreach (SoundFile effect in SoundFile.All)
            {
                AudioClip clip = Resources.Load<AudioClip>(effect.ResourcesPath);

                Assert.That((clip.channels, clip.frequency, clip.loadType), Is.EqualTo((1, 48_000, AudioClipLoadType.DecompressOnLoad)), effect.Name);
            }

            AudioClip music = Resources.Load<AudioClip>(SoundFile.MusicPath);

            Assert.That((music.channels, music.frequency, music.loadType), Is.EqualTo((2, 48_000, AudioClipLoadType.Streaming)), "the music");
            Assert.That(music.length, Is.EqualTo(84f).Within(0.01f), "the length of the music's loop in seconds: 24 bars");
        }

        [Test]
        public void The_music_comes_up_by_and_by_steps_back_over_a_lot_and_falls_silent()
        {
            _speaker.PlayMusic(MusicLevel.Full);
            _speaker.EachFrame(0.1f);
            float first = _speaker.MusicVolume;
            float page = VolumeAfterAWhile();
            _speaker.PlayMusic(MusicLevel.Low);
            float lot = VolumeAfterAWhile();
            _speaker.PlayMusic(MusicLevel.Silent);

            Assert.That(first, Is.GreaterThan(0f).And.LessThan(page / 2f), "the music in its first frames");
            Assert.That(page, Is.EqualTo(0.5f).Within(0.001f), "the music on a page");
            Assert.That(lot, Is.GreaterThan(0f).And.LessThan(page / 2f), "the music over a lot");
            Assert.That(VolumeAfterAWhile(), Is.Zero, "the music switched off");
        }

        [Test]
        public void Under_another_app_s_music_the_game_s_is_silent_and_comes_back_after_it()
        {
            _isAlone = false;
            _speaker.PlayMusic(MusicLevel.Full);
            float under = VolumeAfterAWhile();
            _isAlone = true;

            Assert.That(under, Is.Zero, "the music while another app plays");
            Assert.That(VolumeAfterAWhile(), Is.GreaterThan(0f), "the music once it has stopped");
        }

        [Test]
        public void Without_the_focus_the_music_fades_and_in_the_background_it_stops_at_once_and_comes_back_from_silence()
        {
            _speaker.PlayMusic(MusicLevel.Full);
            float page = VolumeAfterAWhile();
            _speaker.Focused(false);
            float unseen = VolumeAfterAWhile();
            _speaker.Focused(true);
            float seen = VolumeAfterAWhile();
            _speaker.Paused(true);
            float left = _speaker.MusicVolume;
            _speaker.Paused(false);
            _speaker.EachFrame(0.1f);

            Assert.That(unseen, Is.Zero, "the music under the notification shade");
            Assert.That(seen, Is.EqualTo(page), "the music once the shade is gone");
            Assert.That(left, Is.Zero, "the music as the game goes to the background");
            Assert.That(_speaker.MusicVolume, Is.GreaterThan(0f).And.LessThan(page / 2f), "the music as the game comes back");
            Assert.That(VolumeAfterAWhile(), Is.EqualTo(page), "the music a while later");
        }

        private float VolumeAfterAWhile()
        {
            for (float passed = 0f; passed < AWhile; passed += 0.1f)
            {
                _speaker.EachFrame(0.1f);
            }

            return _speaker.MusicVolume;
        }
    }
}
