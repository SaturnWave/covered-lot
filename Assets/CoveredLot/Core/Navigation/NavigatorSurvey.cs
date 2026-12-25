using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Surveys;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The question whose fault a fail was (P12 item 8, Q98), which the play screen asks as the player chooses on the fail's
    /// card. The greybox test asks it after every fail; a player of the store's version is asked after the few that
    /// <see cref="SurveyDesk"/> draws (Q121). Nobody is asked whose play is not logged, as only the log keeps the answer.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The greybox test's rate: every fail is asked about.</summary>
        private static readonly PerMille EveryFail = new(1000);

        /// <summary>Which fails of a player of the store's version ask; None for a navigator made without it, which asks them nothing.</summary>
        private readonly Option<SurveyDesk> _survey;

        /// <summary>The survey's rate for this player, which self_blame carries: how many fails in a thousand are asked whose fault they were.</summary>
        public PerMille SurveyRate => PlaysTheStoresVersion ? SurveyDesk.Rate : EveryFail;

        /// <summary>
        /// Whether the play screen asks whose fault the fail on screen was, as the player chooses on its card: a fail that was to
        /// be asked about as its card showed (<see cref="IsToBeAsked"/>), until the player answers or skips the question; a fail is
        /// asked once.
        /// </summary>
        public bool AsksWhoseFault => _fail.TryGet(out FailInPlay? fail) && fail.IsAsked && !fail.Reply.HasValue;

        /// <summary>
        /// The player's answer to whose fault the fail on screen was: kept with the fail, which the book hears after the
        /// choice the player made, so that self_blame follows the fail's own events. Unless <see cref="AsksWhoseFault"/>, it
        /// changes nothing.
        /// </summary>
        public void FaultTold(SelfBlameAnswer answer) => Replied(new SurveyReply.Told(answer));

        /// <summary>
        /// The player skips the question of whose fault the fail on screen was (Q98): the fail is asked no more, and the
        /// book hears nothing of it, so that P13 counts it among the fails with no answer. Unless
        /// <see cref="AsksWhoseFault"/>, it changes nothing.
        /// </summary>
        public void SurveySkipped() => Replied(new SurveyReply.Skipped());

        /// <summary>
        /// Whether the game asks about the fail, whose card shows now: never at the Example, nor a player whose play is not
        /// logged. The draw for a player of the store's version comes last, as a yes of the desk's spends the day's question.
        /// </summary>
        private bool IsToBeAsked(FailInPlay fail) =>
            fail.Level.TryGet(out LevelNumber level)
            && _book.LogsPlay
            && (!PlaysTheStoresVersion || (_survey.TryGet(out SurveyDesk? survey) && survey.AsksAfterAFailOf(level)));

        /// <summary>The survey's reply is kept with the fail on screen, while the survey asks.</summary>
        private void Replied(SurveyReply reply)
        {
            if (AsksWhoseFault && _fail.TryGet(out FailInPlay? fail))
            {
                fail.Reply = Option.Some(reply);
            }
        }

        /// <summary>
        /// The book hears whose fault the player said the fail was, when they said, at the survey's rate; a skip tells it
        /// nothing (Q98).
        /// </summary>
        private void TellTheFault(FailInPlay fail)
        {
            if (fail.Reply.TryGet(out SurveyReply? reply) && reply is SurveyReply.Told told)
            {
                _book.FaultTold(told.Answer, SurveyRate);
            }
        }

        /// <summary>
        /// A player's reply to the fail survey (Q98): whose fault they said the fail was, or a skip, which tells nothing. Either
        /// ends the survey of its fail, which is asked once.
        /// </summary>
        private abstract class SurveyReply
        {
            private SurveyReply()
            {
            }

            /// <summary>The player skipped the question: P13 counts the fail among those with no answer.</summary>
            public sealed class Skipped : SurveyReply
            {
            }

            /// <summary>The player said whose fault the fail was.</summary>
            public sealed class Told : SurveyReply
            {
                public Told(SelfBlameAnswer answer) => Answer = answer;

                public SelfBlameAnswer Answer { get; }
            }
        }
    }
}
