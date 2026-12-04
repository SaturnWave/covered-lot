using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Tests.Support;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The words of the play data's screens (P12 item 8): each blank of the user's details holds "[to be filled]" until a
    /// user's value comes from outside the repository at build time, and the blanks still unfilled are named in
    /// blanks-tr.md's order, the developer's country last, which a bundle for Play refuses; every line keeps the text rules; every answer is given under the notice the consent screen
    /// names, greybox-1; and Test data names the tester's code, the owner's as "owner".
    /// </summary>
    public sealed class PlayDataCopyTests
    {
        [Fact]
        public void The_blanks_hold_the_mark_until_a_build_fills_them_and_are_named_in_blanks_tr_s_order()
        {
            Assert.Equal("[to be filled]", Copy.ToBeFilled);
            Assert.Equal(new[] { Copy.ToBeFilled, Copy.ToBeFilled, Copy.ToBeFilled, Copy.ToBeFilled }, new[] { Copy.PrivacyEmail, Copy.NoticeUrl, Copy.DeletionTime, Copy.DeveloperCountry });
            Assert.Equal(new[] { "B3 privacy email", "B6 notice URL", "B9 deletion time", "developer's country" }, Copy.UnfilledBlanks);
            Assert.StartsWith("Unity stores it for the developer on servers outside [to be filled], in the US", Copy.ConsentLines[3], StringComparison.Ordinal);
        }

        [Fact]
        public void Every_line_of_the_play_data_s_screens_keeps_the_text_rules()
        {
            IEnumerable<string> lines = Copy.ConsentLines
                .Concat(Copy.ConfirmLines)
                .Concat(Copy.DeletedLines)
                .Concat(Copy.SendingLines(Tester))
                .Concat(Copy.NotSendingLines(Tester));

            List<string> broken = lines.SelectMany(line => CopyRules.BrokenBy(line).Select(rule => "'" + line + "' " + rule)).ToList();

            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        [Fact]
        public void Every_answer_is_given_under_the_notice_the_consent_screen_names()
        {
            Assert.Equal(Parsed(NoticeVersion.Parse("greybox-1")), PlayDataConsent.CurrentNotice);
            Assert.Equal("Read the full notice (version greybox-1): [to be filled]", Copy.ConsentLines[5]);
        }

        [Fact]
        public void Test_data_names_the_tester_s_code_and_the_owner_as_owner()
        {
            Assert.Equal("Your tester code: K7Q2MU", Copy.SendingLines(Tester)[1]);
            Assert.Equal("Your tester code: owner", Copy.NotSendingLines(Parsed(TesterId.Parse(PlayData.OwnerTesterId)))[1]);
        }
    }
}
