using System;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's piece that speaks with Google for the ads is Java, and the game calls it by names that no compiler compares:
    /// that the two agree on them, and on the words of the answers, is read from both sources. tools/check-android-libraries.sh
    /// plays the Java itself.
    /// </summary>
    public sealed class GoogleAdsPieceTests
    {
        private static readonly string Piece =
            JavaPieces.SourceOf("Assets/Plugins/Android/GoogleAds.androidlib/src/main/java/com/saturnwave/deduce/ads/GoogleAds.java");

        private static readonly string Game = JavaPieces.SourceOf("Assets/CoveredLot/Client/PhoneGoogleAds.cs");

        [Theory]
        [InlineData("askForConsent()", "\"askForConsent\"")]
        [InlineData("showForm()", "\"showForm\"")]
        [InlineData("showOptions()", "\"showOptions\"")]
        [InlineData("load(String kind, boolean isSilent)", "\"load\", GoogleAdsAnswerJson.NameOf(kind), _isSilent()")]
        [InlineData("show(String kind, boolean isSilent)", "\"show\", GoogleAdsAnswerJson.NameOf(kind), _isSilent()")]
        public void The_piece_has_what_the_game_calls(string method, string call)
        {
            Assert.Contains("\n    public void " + method + " {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("_piece.Call(" + call + ");\n", Game, StringComparison.Ordinal);
        }

        [Fact]
        public void The_game_makes_the_piece_and_hears_it_by_the_names_it_has()
        {
            Assert.Contains("package com.saturnwave.deduce.ads;", Piece, StringComparison.Ordinal);
            Assert.Contains("private const string JavaClass = \"com.saturnwave.deduce.ads.GoogleAds\";", Game, StringComparison.Ordinal);
            Assert.Contains(
                "    public GoogleAds(Activity activity, String betweenLevelsUnit, String rewardedUnit, boolean isForTests, Listener listener) {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("answer => Says(answer), ids.BetweenLevels, ids.Rewarded, ids.AreForTests);\n", Game, StringComparison.Ordinal);
            JavaPieces.HearTheirListener(Piece);
        }

        [Theory]
        [InlineData("says")]
        [InlineData("consent")]
        [InlineData("answered")]
        [InlineData("form")]
        [InlineData("options")]
        [InlineData("may-load")]
        [InlineData("loaded")]
        [InlineData("none")]
        [InlineData("ad")]
        [InlineData("opened")]
        [InlineData("earned")]
        [InlineData("closed")]
        public void The_piece_writes_the_words_the_game_reads(string word)
        {
            Assert.Contains("\"" + word + "\"", Piece, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(AdKind.BetweenLevels, "BETWEEN_LEVELS")]
        [InlineData(AdKind.Rewarded, "REWARDED")]
        public void Both_name_the_kinds_of_ads_alike(AdKind kind, string constant)
        {
            Assert.Contains("private static final String " + constant + " = \"" + GoogleAdsAnswerJson.NameOf(kind) + "\";\n", Piece, StringComparison.Ordinal);
        }
    }
}
