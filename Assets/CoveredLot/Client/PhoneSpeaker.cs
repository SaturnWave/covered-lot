using System;
using System.Collections.Generic;
using CoveredLot.Core.Sounds;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's sound on the device (P15 item 3): each effect once, over whatever still sounds, and the music in a loop,
    /// which comes to the level asked for by and by. The music is silent while another app plays, which the player chose
    /// first, and while the game is not the one in front, as under the notification shade or beside another app in a split
    /// screen; it then pauses, and goes on from where it was.
    /// </summary>
    internal sealed class PhoneSpeaker : ISpeaker
    {
        /// <summary>How much of its file's loudness the music has on the pages, and over a lot.</summary>
        private const float OnThePages = 0.5f;
        private const float OverALot = 0.16f;

        /// <summary>How long the music would take from silence to its file's whole loudness.</summary>
        private const float SecondsToWhole = 2f;

        /// <summary>How often the phone is asked whether another app plays now.</summary>
        private const float SecondsBetweenAsks = 0.5f;

        private readonly Func<bool> _noOtherAppPlays;
        private readonly Dictionary<SoundFile, AudioClip> _effects = new();
        private readonly AudioSource _effectsSource;
        private readonly AudioSource _musicSource;
        private MusicLevel _level = MusicLevel.Silent;
        private bool _hasBegun;
        private bool _hasFocus = true;
        private bool _isAway;
        private bool _isAlone;
        private float _untilAsked;

        /// <param name="game">The game's object, which gets the ears and the voices: the scene has none, as the tests and the captures are silent.</param>
        /// <param name="noOtherAppPlays">Asks the phone whether no other app plays now.</param>
        public PhoneSpeaker(GameObject game, Func<bool> noOtherAppPlays)
        {
            _noOtherAppPlays = noOtherAppPlays;
            game.AddComponent<AudioListener>();
            _effectsSource = VoiceOn(game);
            _musicSource = VoiceOn(game);
            _musicSource.clip = Load(SoundFile.MusicPath);
            _musicSource.loop = true;
            _musicSource.volume = 0f;
            foreach (SoundFile effect in SoundFile.All)
            {
                _effects.Add(effect, Load(effect.ResourcesPath));
            }
        }

        /// <summary>How much of its file's loudness the music has now.</summary>
        internal float MusicVolume => _musicSource.volume;

        /// <summary>
        /// Whether no other app plays on the phone: the game's activity finds out as the game comes to the front, and hears of
        /// one that begins later (Plugins/Android/MusicFocus.java). The activity's object is Unity's, which keeps it.
        /// </summary>
        public static bool NoOtherAppPlays()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return AndroidApplication.currentActivity.Call<bool>("mayPlayMusic");
#else
            return true;
#endif
        }

        public void Play(SoundFile sound) => _effectsSource.PlayOneShot(_effects[sound]);

        public void PlayMusic(MusicLevel level) => _level = level;

        /// <summary>Brings the music on toward the level it should have now.</summary>
        /// <param name="seconds">How long the last frame took, as Unity caps it: the first one after a pause holds all of the pause.</param>
        public void EachFrame(float seconds)
        {
            _untilAsked -= seconds;
            if (_untilAsked <= 0f)
            {
                _untilAsked = SecondsBetweenAsks;
                _isAlone = _noOtherAppPlays();
            }

            float wanted = IsInFront() && _isAlone ? ShareAt(_level) : 0f;
            _musicSource.volume = Mathf.MoveTowards(_musicSource.volume, wanted, seconds / SecondsToWhole);
            if (_musicSource.volume > 0f)
            {
                GoOn();
            }
            else
            {
                _musicSource.Pause();
            }
        }

        /// <summary>The game lost or gained the focus.</summary>
        public void Focused(bool isFocused) => _hasFocus = isFocused;

        /// <summary>
        /// The game went to the background or came back. The music comes back from silence, once the phone has been asked
        /// anew: another app may have begun to play meanwhile.
        /// </summary>
        public void Paused(bool isPaused)
        {
            _isAway = isPaused;
            _musicSource.volume = 0f;
            _musicSource.Pause();
            _untilAsked = 0f;
        }

        private static float ShareAt(MusicLevel level) => level switch
        {
            MusicLevel.Silent => 0f,
            MusicLevel.Low => OverALot,
            MusicLevel.Full => OnThePages,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "The music has no such level."),
        };

        /// <summary>A voice that sounds the same wherever the scene's objects stand.</summary>
        private static AudioSource VoiceOn(GameObject game)
        {
            AudioSource voice = game.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;

            return voice;
        }

        private static AudioClip Load(string path)
        {
            AudioClip clip = Resources.Load<AudioClip>(path);

            return clip != null ? clip : throw new InvalidOperationException("The game holds no sound at " + path + ".");
        }

        /// <summary>
        /// Whether the player has the game in front of them. Android takes the focus, too, while its keyboard is open for one
        /// of the game's own fields, over which the music plays on.
        /// </summary>
        private bool IsInFront() => !_isAway && (_hasFocus || TouchScreenKeyboard.visible);

        private void GoOn()
        {
            if (_musicSource.isPlaying)
            {
                return;
            }

            if (_hasBegun)
            {
                _musicSource.UnPause();
                return;
            }

            _musicSource.Play();
            _hasBegun = true;
        }
    }
}
