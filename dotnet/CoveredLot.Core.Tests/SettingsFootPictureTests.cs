using CoveredLot.Core.Accounts;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The foot of the settings (Q234): the words over and on its plates, the version, and the code of the player's account
    /// online, by which the website finds what is to be deleted (Q115). Without an account there is nothing to delete, and no code.
    /// </summary>
    public sealed class SettingsFootPictureTests
    {
        private static readonly PlayerCode Code = PlayerCode.Of("player-of-the-test");

        private static SettingsFootPicture WithAnAccount { get; } = SettingsFootPicture.Of("1.0.0", Option.Some(Code));

        private static SettingsFootPicture WithoutOne { get; } = SettingsFootPicture.Of("0.2.0", Option.None<PlayerCode>());

        [Fact]
        public void Its_headings_and_plates_say_what_they_open()
        {
            SettingsFootPicture foot = WithAnAccount;

            Assert.Equal(("PRIVACY", "PRIVACY POLICY"), (foot.PrivacyHead, foot.PolicyPlate));
            Assert.Equal(("YOUR ONLINE DATA", "DELETE IT"), (foot.OnlineDataHead, foot.DeletePlate));
            Assert.Equal(("ABOUT", "HELP", "CREDITS"), (foot.AboutHead, foot.HelpPlate, foot.CreditsPlate));
        }

        [Fact]
        public void Its_last_line_has_the_version_and_the_code_as_the_website_asks_for_it()
        {
            Assert.Equal(("VERSION 1.0.0", "PLAYER CODE"), (WithAnAccount.Version, WithAnAccount.CodeHead));
            Assert.Equal(Option.Some(Code.Shown), WithAnAccount.Code);
            Assert.True(WithAnAccount.Code.TryGet(out string? shown));
            Assert.Equal(Option.Some(Code), PlayerCode.Typed(shown));
        }

        [Fact]
        public void Without_an_account_online_it_has_no_code()
        {
            Assert.Equal("VERSION 0.2.0", WithoutOne.Version);
            Assert.False(WithoutOne.Code.HasValue);
        }

        [Fact]
        public void Its_words_keep_the_copy_rules() =>
            Assert.All(PictureStrings.Of(WithAnAccount, WithoutOne), line => Assert.Empty(CopyRules.BrokenBy(line)));
    }
}
