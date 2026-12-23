using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// A try of a duel while the player watches it (Q199): how many pieces have left, the lot as it stands there, and whether
    /// the next one leaves by itself, at the usual speed or at twice that. It plays from the start as soon as it is made. The
    /// view keeps the time and asks for each piece when it is due (<see cref="PlayOn"/>).
    /// </summary>
    public sealed class Watching
    {
        internal Watching(WatchedTry watched)
        {
            Try = watched;
            Session = watched.After(0);
            IsPlaying = !IsOver;
        }

        public WatchedTry Try { get; }

        /// <summary>The lot as it stands now. A step back makes another session.</summary>
        public GameSession Session { get; private set; }

        /// <summary>How many pieces have left.</summary>
        public int Step { get; private set; }

        /// <summary>Whether the next piece leaves by itself.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Whether it plays at twice the usual speed.</summary>
        public bool IsFast { get; private set; }

        public bool IsAtTheStart => Step == 0;

        /// <summary>Whether the last piece of the try has left.</summary>
        public bool IsOver => Step == Try.Order.Count;

        /// <summary>Stops the play, or lets it go on from here; once the try is over, it plays from the start again.</summary>
        public void PlayOrStop()
        {
            if (IsOver)
            {
                GoTo(0);
            }

            IsPlaying = !IsPlaying && !IsOver;
        }

        public void ChangeSpeed() => IsFast = !IsFast;

        /// <summary>The next piece leaves by itself, and the play stops after the last. None while the play is stopped.</summary>
        public Option<TapFeedback.Moved> PlayOn()
        {
            if (!IsPlaying)
            {
                return Option.None<TapFeedback.Moved>();
            }

            Option<TapFeedback.Moved> moved = Next();
            IsPlaying = moved.HasValue && !IsOver;
            return moved;
        }

        /// <summary>The play stops, and the next piece leaves. None once the try is over.</summary>
        public Option<TapFeedback.Moved> StepOn()
        {
            IsPlaying = false;
            return Next();
        }

        /// <summary>The play stops, and the piece that left last is back in the lot. At the start there is none.</summary>
        public void StepBack()
        {
            IsPlaying = false;
            if (!IsAtTheStart)
            {
                GoTo(Step - 1);
            }
        }

        private Option<TapFeedback.Moved> Next()
        {
            if (IsOver || !(Session.Tap(Try.Order[Step]) is TapFeedback.Moved moved))
            {
                return Option.None<TapFeedback.Moved>();
            }

            Step++;
            return Option.Some(moved);
        }

        private void GoTo(int step)
        {
            Session = Try.After(step);
            Step = step;
        }
    }
}
