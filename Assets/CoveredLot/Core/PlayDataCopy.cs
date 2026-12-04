using System.Collections.Generic;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core
{
    /// <summary>
    /// The words of the play data's two screens (P12 item 8): the consent screen and Test data, in the drafts' English
    /// (docs/grilling/p12/texts/consent.md and withdrawal.md), with the developer named only in the notice (consent.md's
    /// Variant N). The user's details stay out of this public repository: each blank holds <see cref="ToBeFilled"/> until
    /// the user's value comes from outside the repository at build time (consent.md's P12-8, a step still to be built), and a
    /// bundle for Play is refused while any blank is unfilled (<see cref="UnfilledBlanks"/>). The texts are drafts: the user fills the blanks and makes the choices of
    /// blanks-tr.md, and the lead finishes the words.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>What a blank of the texts holds until the user's value comes from outside the repository at build time.</summary>
        public const string ToBeFilled = "[to be filled]";

        /// <summary>B3: the email that answers questions on privacy.</summary>
        public const string PrivacyEmail = ToBeFilled;

        /// <summary>B6: the address of the full notice.</summary>
        public const string NoticeUrl = ToBeFilled;

        /// <summary>B9: how long the developer takes to delete play data already sent.</summary>
        public const string DeletionTime = ToBeFilled;

        /// <summary>
        /// The developer's country, which the consent screen names as the one the play data leaves (consent.md, under Q91-A):
        /// a detail of the user's, which blanks-tr.md has no code for yet.
        /// </summary>
        public const string DeveloperCountry = ToBeFilled;

        /// <summary>The version of the notice the consent screen shows, under which every answer is given.</summary>
        public const string NoticeVersionName = "greybox-1";

        /// <summary>The heading of the consent screen's bar.</summary>
        public const string PlayDataHeading = "Play data";

        /// <summary>The heading of Test data's bar, and the plate that opens it on the home screen and the level list.</summary>
        public const string TestData = "Test data";

        /// <summary>The answer that starts the play data.</summary>
        public const string SendMyPlayData = "Send my play data";

        /// <summary>The answer under which nothing starts.</summary>
        public const string PlayWithoutSending = "Play without sending";

        /// <summary>Test data's withdrawal while the game sends.</summary>
        public const string StopSendingAndDelete = "Stop sending and delete my test data";

        /// <summary>The withdrawal's confirmation.</summary>
        public const string StopAndDelete = "Stop and delete";

        /// <summary>
        /// The consent screen's text, in its order: the heading, what is sent and why, where it is kept, what playing without
        /// sending means, the notice, and the line the answer agrees to (consent.md, under Q91-A).
        /// </summary>
        public static ReadOnlyArray<string> ConsentLines { get; } = ReadOnlyArray.Of(
            "Your play data in this test",
            "This is a test version of Covered Lot. If you agree, the game sends your play data to the developer named in the notice, for this test only: to see how the game plays (whether its levels work, feel fair and are not too hard) and to find bugs.",
            "It sends how you play (your moves and their timing, pauses, level results and how levels were lost, the offers you see and what you choose, test gold and pencil marks), your answers to \"Whose fault was it?\", your tester code and random IDs for this install.",
            "Unity stores it for the developer on servers outside " + DeveloperCountry + ", in the US and other countries, where courts, police and security agencies may lawfully access it. Unity also sees your IP address. The game collects no name, contacts, location, ad ID or payments.",
            "If you play without sending, nothing is sent and your play is not counted. You can stop and delete your data at any time under Test data.",
            "Read the full notice (version " + NoticeVersionName + "): " + NoticeUrl,
            "I agree that my play data is sent and used as described.");

        /// <summary>The withdrawal's confirmation (withdrawal.md): its question, what it does, and how to get a copy first.</summary>
        public static ReadOnlyArray<string> ConfirmLines { get; } = ReadOnlyArray.Of(
            "Stop sending and delete your test data?",
            "The game stops sending now and deletes the play data still waiting on this phone. The developer deletes the play data already sent within " + DeletionTime + ". You can keep playing, but your play will no longer be counted. This can't be undone.",
            "If you want a copy of your data first, write to " + PrivacyEmail + " before you delete it.");

        /// <summary>Test data once the play data is withdrawn (withdrawal.md, "After deleting").</summary>
        public static ReadOnlyArray<string> DeletedLines { get; } = ReadOnlyArray.Of(
            "Done. This phone sends nothing more. The play data already sent is deleted within " + DeletionTime + ".",
            "To leave the test altogether, write to " + PrivacyEmail + ".");

        /// <summary>
        /// The blanks still to be filled, by their names in blanks-tr.md, in their order, then the developer's country, which
        /// has no code there yet: a bundle for Play refuses any. A list the editor's release build reads, which references no
        /// engine type.
        /// </summary>
        public static IReadOnlyList<string> UnfilledBlanks =>
            Unfilled(("B3 privacy email", PrivacyEmail), ("B6 notice URL", NoticeUrl), ("B9 deletion time", DeletionTime), ("developer's country", DeveloperCountry));

        /// <summary>Test data while the game sends (withdrawal.md): what it does, whose play it is, and the notice.</summary>
        public static ReadOnlyArray<string> SendingLines(TesterId tester) => ReadOnlyArray.Of(
            "You are sending your play data for this test.",
            TesterCodeLine(tester),
            "Uninstalling the game stops it sending, but does not delete what was already sent.",
            NoticeAndQuestionsLine);

        /// <summary>Test data while the game does not send (withdrawal.md): nothing leaves the phone.</summary>
        public static ReadOnlyArray<string> NotSendingLines(TesterId tester) => ReadOnlyArray.Of(
            "You are not sending play data. Nothing from your play leaves this phone.",
            TesterCodeLine(tester),
            NoticeAndQuestionsLine);

        private const string NoticeAndQuestionsLine = "Read the privacy notice: " + NoticeUrl + ". Questions: " + PrivacyEmail + ".";

        private static string TesterCodeLine(TesterId tester) => "Your tester code: " + tester.Text;

        /// <summary>The names of the blanks that still hold <see cref="ToBeFilled"/>.</summary>
        private static ReadOnlyArray<string> Unfilled(params (string Name, string Value)[] blanks)
        {
            var unfilled = new List<string>();
            foreach ((string name, string value) in blanks)
            {
                if (value == ToBeFilled)
                {
                    unfilled.Add(name);
                }
            }

            return ReadOnlyArray.CopyOf(unfilled);
        }
    }
}
