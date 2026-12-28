using CoveredLot.Core.Accounts;
using CoveredLot.Core.Languages;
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

        private static SettingsFootPicture WithAnAccount { get; } = SettingsFootPicture.Of("1.0.0", Option.Some(Code), Option.None<LanguagesPicture>(), hasAdOptions: true);

        private static SettingsFootPicture WithoutOne { get; } = SettingsFootPicture.Of("0.2.0", Option.None<PlayerCode>(), Option.None<LanguagesPicture>(), hasAdOptions: false);

        [Fact]
        public void Its_headings_and_plates_say_what_they_open()
        {
            SettingsFootPicture foot = WithAnAccount;

            Assert.Equal(("PRIVACY", "PRIVACY OPTIONS", "PRIVACY POLICY"), (foot.PrivacyHead, foot.OptionsPlate, foot.PolicyPlate));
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
        public void Once_the_game_speaks_more_than_one_language_it_has_their_page_s_heading_and_the_one_spoken()
        {
            LanguagesPicture languages = LanguagesPicture.Of(LanguageRules.All, Language.Spanish);
            SettingsFootPicture foot = SettingsFootPicture.Of("1.0.0", Option.None<PlayerCode>(), Option.Some(languages), hasAdOptions: false);

            Assert.Equal(Option.Some(languages), foot.Languages);
            Assert.Equal(("LANGUAGE", "ESPA\u00D1OL"), (languages.Heading, languages.Spoken));
            Assert.False(WithAnAccount.Languages.HasValue);
        }

        [Fact]
        public void It_has_the_ad_network_s_options_only_where_there_are_some() =>
            Assert.Equal((true, false), (WithAnAccount.HasAdOptions, WithoutOne.HasAdOptions));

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
