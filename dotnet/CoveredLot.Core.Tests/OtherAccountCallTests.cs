using CoveredLot.Core.Accounts;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The calls by which the phone reaches an account of the player's beside its own (OtherAccountCall): where they go, what they
    /// send, and what is taken from an answer. An id that would lead the deletion to another address, or a key that would break a
    /// header, is not.
    /// </summary>
    public sealed class OtherAccountCallTests
    {
        /// <summary>An answer of the service's, with all its members; the id and the keys are made up.</summary>
        private const string Answer =
            "{\"userId\":\"AbC123dEf456GhI789jKl012MnO3\",\"idToken\":\"aaa.bbb-ccc_ddd.eee\",\"sessionToken\":\"fff\",\"expiresIn\":3600,"
            + "\"lastNotificationDate\":null,\"user\":{\"id\":\"AbC123dEf456GhI789jKl012MnO3\",\"disabled\":false,"
            + "\"externalIds\":[{\"providerId\":\"google-play-games\",\"externalId\":\"g123\"}]}}";

        [Fact]
        public void The_sign_in_takes_the_player_s_code_and_makes_no_account()
        {
            PlayGamesCode code = PlayGamesCode.Parse("4/0AanR\"x").TryGet(out PlayGamesCode? given) ? given : throw new XunitException("The code does not read.");

            Assert.Equal("https://player-auth.services.api.unity.com/v1/authentication/external-token/google-play-games", OtherAccountCall.SignInAddress);
            Assert.Equal("{\"signInOnly\":true,\"token\":\"4/0AanR\\\"x\"}", OtherAccountCall.SignInBody(code));
        }

        [Fact]
        public void Its_answer_names_the_account_and_the_key_to_it()
        {
            OtherAccount account = Read(Answer).TryGet(out OtherAccount? read) ? read : throw new XunitException("The answer does not read.");

            Assert.Equal(("AbC123dEf456GhI789jKl012MnO3", "aaa.bbb-ccc_ddd.eee"), (account.Id, account.Key));
            Assert.Equal(PlayerCode.Of("AbC123dEf456GhI789jKl012MnO3"), account.Code);
            Assert.Equal("https://player-auth.services.api.unity.com/v1/users/AbC123dEf456GhI789jKl012MnO3", OtherAccountCall.AddressOf(account));
        }

        [Theory]
        [InlineData("")]
        [InlineData("<html>")]
        [InlineData("[]")]
        [InlineData("{\"userId\":\"a1\"}")]
        [InlineData("{\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":7,\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a1/../b2\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a1?x\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a1.b2\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a1%2Fb2\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a\u0131\",\"idToken\":\"a.b.c\"}")]
        [InlineData("{\"userId\":\"a1\",\"idToken\":\"\"}")]
        [InlineData("{\"userId\":\"a1\",\"idToken\":\"a.b\\nX: y\"}")]
        [InlineData("{\"userId\":\"a1\",\"idToken\":\"a b\"}")]
        public void An_answer_without_an_account_that_can_be_used_names_none(string answer) => Assert.False(Read(answer).HasValue);

        [Fact]
        public void An_id_of_any_letters_and_digits_with_dashes_between_them_is_one() =>
            Assert.Equal("0aZ_9-z", Read("{\"userId\":\"0aZ_9-z\",\"idToken\":\"a.b.c\"}").TryGet(out OtherAccount? account) ? account.Id : string.Empty);

        [Fact]
        public void An_endless_id_or_key_is_none()
        {
            string Of(int idLength, int keyLength) => "{\"userId\":\"" + new string('a', idLength) + "\",\"idToken\":\"" + new string('k', keyLength) + "\"}";

            Assert.True(Read(Of(128, 8192)).HasValue);
            Assert.False(Read(Of(129, 8192)).HasValue || Read(Of(128, 8193)).HasValue);
        }

        private static Option<OtherAccount> Read(string answer) => OtherAccountCall.Read(answer);
    }
}
