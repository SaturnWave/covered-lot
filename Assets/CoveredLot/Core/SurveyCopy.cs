using System;
using System.Collections.Generic;
using SharedClient.Analytics;

namespace CoveredLot.Core
{
    /// <summary>
    /// The fail survey's words (P12 item 8, Q98): its question, its three answers, which the schema's self_blame answers
    /// name, and its Skip. The user's design shows no such card, so these are plain words for the greybox; the user decides
    /// the final ones in P15, item 0 (Q128).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The survey's heading, which comes once the player has chosen on a fail's card.</summary>
        public static string WhoseFault => Say("Whose fault was it?");

        /// <summary>The answer that the fail was the player's own mistake: my_mistake.</summary>
        public static string MyMistake => Say("My mistake");

        /// <summary>The answer that the level was unfair: unfair.</summary>
        public static string Unfair => Say("Unfair");

        /// <summary>The answer that the player did not know what would happen: didnt_know.</summary>
        public static string DidntKnow => Say("I didn't know");

        /// <summary>The survey's way out with no answer (Q98): the choice is made, and nothing is told.</summary>
        public static string Skip => Say("Skip");

        /// <summary>
        /// The survey's answers in the order its card shows them: each answer self_blame names, once.
        /// </summary>
        public static IReadOnlyList<SelfBlameAnswer> SurveyAnswers { get; } =
            Array.AsReadOnly(new[] { SelfBlameAnswer.MyMistake, SelfBlameAnswer.Unfair, SelfBlameAnswer.DidntKnow });

        /// <summary>The words on a survey answer's plate.</summary>
        public static string SurveyAnswer(SelfBlameAnswer answer) => answer switch
        {
            SelfBlameAnswer.MyMistake => MyMistake,
            SelfBlameAnswer.Unfair => Unfair,
            SelfBlameAnswer.DidntKnow => DidntKnow,
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "The survey has no words for this answer."),
        };
    }
}
