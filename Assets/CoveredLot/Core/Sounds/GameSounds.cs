using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using PuzzleCore;

namespace CoveredLot.Core.Sounds
{
    /// <summary>
    /// What the game sounds (P15 item 3): the screens tell what happens, and this gives the speaker the sound of it, as long as
    /// the player has the effects on; and it keeps the music at the level that the page shown asks for. Each event has a
    /// sound of its own and each sound something to see on the screen, so the game plays the same without them. The notes
    /// share one scale with the music, and a higher note stands for a lighter colour. Until it is given a speaker, as in the
    /// tests, the captures runs and the home screen's demo, it is silent.
    /// </summary>
    public sealed class GameSounds
    {
        private readonly SoundTakes _clacks = new(SoundFile.Clacks);
        private readonly SoundTakes _slides = new(SoundFile.Slides);
        private readonly SoundTakes _tarps = new(SoundFile.Tarps);
        private readonly SoundTakes _knocks = new(SoundFile.Knocks);
        private readonly SoundTakes _marks = new(SoundFile.Marks);
        private Option<ISpeaker> _speaker;
        private SoundSwitch _effects = SoundSwitch.On;
        private MusicLevel _music = MusicLevel.Silent;

        /// <summary>From now on everything sounds through this speaker, the music as it should be playing now.</summary>
        public void GiveSpeaker(ISpeaker speaker)
        {
            _speaker = Option.Some(speaker);
            speaker.PlayMusic(_music);
        }

        /// <summary>
        /// Takes the player's settings and the page shown. Effects that are turned back on answer with a press, so that the
        /// player hears that they are.
        /// </summary>
        public void Follow(AppScreen screen, PlaySettings settings)
        {
            bool areTurnedOn = _effects == SoundSwitch.Off && settings.Sound == SoundSwitch.On;
            _effects = settings.Sound;
            if (areTurnedOn)
            {
                Pressed();
            }

            _music = LevelFor(screen, settings.Music);
            if (_speaker.TryGet(out ISpeaker? speaker))
            {
                speaker.PlayMusic(_music);
            }
        }

        /// <summary>A plate or a printed ticket is pressed.</summary>
        public void Pressed() => Play(SoundFile.Pressed);

        /// <summary>A slide has gone far enough to send the piece out.</summary>
        public void Armed() => Play(SoundFile.Armed);

        /// <summary>A piece runs into what stands in its way.</summary>
        public void Knocked() => Play(_knocks.Next());

        /// <summary>A piece slides out of the lot.</summary>
        public void SlidOut() => Play(_slides.Next());

        /// <summary>A tarp is pulled off the piece that leaves.</summary>
        public void TarpPulled() => Play(_tarps.Next());

        /// <summary>The colour under a tarp comes to light: the same each time, so that it promises nothing.</summary>
        public void Revealed() => Play(SoundFile.Revealed);

        /// <summary>A piece comes down in its bay, with its colour's note.</summary>
        public void Landed(Swatch swatch)
        {
            Play(_clacks.Next());
            Play(SoundFile.NoteOf(swatch));
        }

        /// <summary>Three of a colour leave the bays.</summary>
        public void Cleared(Swatch swatch) => Play(SoundFile.ClearedOf(swatch));

        /// <summary>Insight lifts a tarp to look under it.</summary>
        public void Peeked() => Play(SoundFile.Peeked);

        /// <summary>A colour is marked on a tarp, or its mark taken off.</summary>
        public void Marked() => Play(_marks.Next());

        /// <summary>The level is lost.</summary>
        public void Failed() => Play(SoundFile.Failed);

        /// <summary>The lot is empty.</summary>
        public void Won() => Play(SoundFile.Won);

        /// <summary>A star of the win card comes in.</summary>
        public void StarCame(StarRating star) => Play(SoundFile.StarOf(star));

        /// <summary>The music steps back while a lot is on the screen, to play or to watch.</summary>
        private static MusicLevel LevelFor(AppScreen screen, MusicSwitch music) =>
            music == MusicSwitch.Off ? MusicLevel.Silent
            : screen.SessionInPlay.HasValue || screen is AppScreen.Replay ? MusicLevel.Low
            : MusicLevel.Full;

        private void Play(SoundFile sound)
        {
            if (_effects == SoundSwitch.On && _speaker.TryGet(out ISpeaker? speaker))
            {
                speaker.Play(sound);
            }
        }
    }
}
