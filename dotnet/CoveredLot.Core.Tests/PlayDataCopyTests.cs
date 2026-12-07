using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The words of the play data's screens (P12 item 8): each blank of the user's details holds "[to be filled]" until a
    /// release build fills it from outside the repository, and the blanks still unfilled are named in blanks-tr.md's order,
    /// the developer's country last, which a bundle for Play refuses; the notice's address opens from the lines that show it
    /// once it is an https address, and nothing opens while it is a blank; every line keeps the text rules; every answer is
    /// given under the notice the consent screen names, greybox-1; and Test data names the tester's code, the owner's as
    /// "owner".
    /// </summary>
    public sealed class PlayDataCopyTests
    {
        private const string Address = "https://example.org/covered-lot/notice";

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
            List<string> broken = AllLines().SelectMany(line => CopyRules.BrokenBy(line).Select(rule => "'" + line + "' " + rule)).ToList();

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

        [Fact]
        public void An_https_address_opens_from_the_lines_that_show_it_and_from_no_other()
        {
            Option<string> link = Copy.NoticeLinkOf(Address);

            Assert.Equal(Option.Some(Address), link);
            Assert.Equal(link, Copy.LinkOf("Read the full notice (version greybox-1): " + Address, link));
            Assert.Equal(link, Copy.LinkOf("Read the privacy notice: " + Address + ". Questions: privacy desk.", link));
            Assert.Equal(Nothing, Copy.LinkOf("I agree that my play data is sent and used as described.", link));
            Assert.Equal(Nothing, Copy.LinkOf("Read the full notice (version greybox-1): " + Address, Nothing));
        }

        [Theory]
        [InlineData("[to be filled]")]
        [InlineData("")]
        [InlineData("https://")]
        [InlineData("http://example.org/covered-lot/notice")]
        [InlineData("HTTPS://example.org/covered-lot/notice")]
        [InlineData(" https://example.org/covered-lot/notice")]
        [InlineData("https://example.org/covered-lot/the notice")]
        [InlineData("https://example.org/covered-lot/notice\t")]
        [InlineData("example.org/covered-lot/notice")]
        public void A_blank_or_any_text_but_an_https_address_opens_nothing(string noticeUrl)
        {
            Assert.Equal(Nothing, Copy.NoticeLinkOf(noticeUrl));
        }

        [Fact]
        public void An_address_with_a_letter_beyond_ASCII_opens_nothing()
        {
            Assert.Equal(Nothing, Copy.NoticeLinkOf(Address + (char)0xE9));
        }

        [Fact]
        public void Nothing_opens_while_the_notice_s_address_is_a_blank()
        {
            Assert.Equal(Nothing, Copy.NoticeLink);
            Assert.All(AllLines(), line => Assert.Equal(Nothing, Copy.LinkOf(line)));
        }

        /// <summary>Every line of the play data's screens, Test data's for a tester who sends and one who does not.</summary>
        private static IEnumerable<string> AllLines() => Copy.ConsentLines
            .Concat(Copy.ConfirmLines)
            .Concat(Copy.DeletedLines)
            .Concat(Copy.SendingLines(Tester))
            .Concat(Copy.NotSendingLines(Tester));

        /// <summary>No link: what a line opens when it opens nothing.</summary>
        private static Option<string> Nothing => Option.None<string>();
    }
}
