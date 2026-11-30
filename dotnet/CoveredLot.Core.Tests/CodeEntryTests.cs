using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The code typed at first launch (P12): the owner's code when it matches the owner's SHA-256 (typed in any case, with
    /// spaces and dashes), a tester's code when it parses as one, and NotACode otherwise. The tests use an owner code of
    /// their own, as the game's is kept off the repository.
    /// </summary>
    public sealed class CodeEntryTests
    {
        private const string TestOwnersCode = "TESTOWNER2345678";

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of(TestOwnersCode));

        [Fact]
        public void The_owner_s_code_reads_as_the_owner_in_any_case_with_spaces_and_hyphens()
        {
            Assert.IsType<CodeEntry.Owner>(CodeEntry.Read(TestOwnersCode, TestOwner));
            Assert.IsType<CodeEntry.Owner>(CodeEntry.Read("testowner-2345 678", TestOwner));
        }

        [Fact]
        public void A_tester_s_code_reads_as_the_tester_with_the_code()
        {
            var entry = Assert.IsType<CodeEntry.Tester>(CodeEntry.Read("k7q2-mu", TestOwner));

            Assert.Equal("K7Q2MU", entry.Code.Text);
            Assert.Equal(TestForm.B, entry.Code.Form);
        }

        [Theory]
        [InlineData("")]
        [InlineData("K7Q2MV")]
        [InlineData("TESTOWNER234567")]
        public void Anything_else_is_not_a_code(string typed)
        {
            Assert.IsType<CodeEntry.NotACode>(CodeEntry.Read(typed, TestOwner));
        }

        [Fact]
        public void The_shipped_owner_code_is_not_a_tester_s_code_or_the_test_s()
        {
            Assert.IsType<CodeEntry.Tester>(CodeEntry.Read("K7Q2MU", OwnerCode.Shipped));
            Assert.IsType<CodeEntry.NotACode>(CodeEntry.Read(TestOwnersCode, OwnerCode.Shipped));
        }

        [Fact]
        public void The_SHA_256_is_the_known_digest_and_an_owner_code_takes_64_lower_case_hex_digits()
        {
            Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", OwnerCode.Sha256Of(string.Empty));
            Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", OwnerCode.Sha256Of("abc"));
            Assert.Throws<ArgumentException>("sha256", () => new OwnerCode("ABC"));
            Assert.Throws<ArgumentException>("sha256", () => new OwnerCode("abc"));
            Assert.Throws<ArgumentException>("sha256", () => new OwnerCode(new string('g', 64)));
            Assert.Throws<ArgumentException>("sha256", () => new OwnerCode(OwnerCode.Sha256Of("abc").ToUpperInvariant()));
        }

        [Fact]
        public void The_owner_s_code_pasted_with_other_spaces_and_dashes_reads_as_the_owner()
        {
            Assert.IsType<CodeEntry.Owner>(CodeEntry.Read("TESTOWNER\u20132345\u00A0678\n", TestOwner));
        }
    }
}
