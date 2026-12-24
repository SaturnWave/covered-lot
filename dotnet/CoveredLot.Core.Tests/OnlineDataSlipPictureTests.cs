using System.Linq;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The three slips about the player's online data (Q115, Q234): the question, whose red plate keeps the data; that it is
    /// gone; and that no answer came. One ticket tells them all, whose left stub has what the servers hold.
    /// </summary>
    public sealed class OnlineDataSlipPictureTests
    {
        private static readonly OnlineDataSlipPicture[] All = { OnlineDataSlipPicture.Asks, OnlineDataSlipPicture.Deleted, OnlineDataSlipPicture.NotDeleted };

        [Fact]
        public void The_question_says_what_goes_and_what_stays_and_its_red_plate_keeps_the_data()
        {
            OnlineDataSlipPicture slip = OnlineDataSlipPicture.Asks;

            Assert.Equal(ServersStub.LeansAway, slip.Servers);
            Assert.Equal(ReadOnlyArray.Of("Delete it", "for good?"), slip.Sentence);
            Assert.Equal("Delete it for good?", slip.WholeSentence);
            Assert.Empty(slip.Lines);
            Assert.Equal(Option.Some("Your league, duels and daily results go."), slip.Goes);
            Assert.Equal(Option.Some("Your levels and gold stay on this phone."), slip.Stays);
            Assert.Equal(
                new[] { (SlipAct.Back, SlipPlateLook.Main, "KEEP IT"), (SlipAct.DeleteOnlineData, SlipPlateLook.Plain, "DELETE IT") },
                slip.Plates.Select(plate => (plate.Act, plate.Look, plate.Text)));
        }

        [Fact]
        public void Once_it_is_gone_the_slip_says_so_and_what_begins_anew()
        {
            OnlineDataSlipPicture slip = OnlineDataSlipPicture.Deleted;

            Assert.Equal(ServersStub.IsGone, slip.Servers);
            Assert.Equal("It is deleted.", slip.WholeSentence);
            Assert.Equal(ReadOnlyArray.Of("The league and the duels start new", "if you play them again."), slip.Lines);
            Assert.True(slip.LinesRunOn);
            Assert.Equal((Option.None<string>(), Option.None<string>()), (slip.Goes, slip.Stays));
            Assert.Equal(new[] { (SlipAct.Back, SlipPlateLook.Main, "OK") }, slip.Plates.Select(plate => (plate.Act, plate.Look, plate.Text)));
        }

        [Fact]
        public void Without_an_answer_it_says_that_the_data_is_not_gone_and_asks_again_from_its_red_plate()
        {
            OnlineDataSlipPicture slip = OnlineDataSlipPicture.NotDeleted;

            Assert.Equal(ServersStub.IsWhole, slip.Servers);
            Assert.Equal("Not deleted yet.", slip.WholeSentence);
            Assert.Equal(ReadOnlyArray.Of("The server did not answer.", "Try again when you are online."), slip.Lines);
            Assert.False(slip.LinesRunOn);
            Assert.Equal(
                new[] { (SlipAct.DeleteOnlineData, SlipPlateLook.Main, "TRY AGAIN"), (SlipAct.Back, SlipPlateLook.Plain, "BACK") },
                slip.Plates.Select(plate => (plate.Act, plate.Look, plate.Text)));
        }

        [Fact]
        public void All_three_are_one_ticket_with_the_same_things_on_its_stubs()
        {
            Assert.All(All, slip =>
            {
                Assert.Equal("YOUR ONLINE DATA", slip.Heading);
                Assert.Equal("ONE MOMENT", slip.AskingPlate);
                Assert.Equal(("TOP 20", "3", "TO", "4", "33"), (slip.Tag.Text, slip.MyBays, slip.To, slip.TheirBays, slip.Level));
            });
        }

        [Fact]
        public void Their_words_keep_the_copy_rules() => Assert.All(PictureStrings.Of(All), line => Assert.Empty(CopyRules.BrokenBy(line)));
    }
}
