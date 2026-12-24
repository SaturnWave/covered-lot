using System;
using System.IO;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's piece that speaks with Google Play is Java, and the game calls it by names that no compiler compares: that
    /// the two agree on them, and on the words of the answers, is read from both sources. tools/check-google-play.sh plays the
    /// Java itself.
    /// </summary>
    public sealed class GooglePlayPieceTests
    {
        private static readonly string Piece =
            SourceOf("Assets/Plugins/Android/GooglePlayBilling.androidlib/src/main/java/com/saturnwave/deduce/billing/GooglePlay.java");

        private static readonly string Game = SourceOf("Assets/CoveredLot/Client/PhoneGooglePlay.cs");

        [Theory]
        [InlineData("askForPrices(int question, String[] products)", "\"askForPrices\", question, products.Select(StoreProducts.NameOf).ToArray()")]
        [InlineData("askForPurchases(int question)", "\"askForPurchases\", question")]
        [InlineData("openWindow(String product)", "\"openWindow\", StoreProducts.NameOf(product)")]
        [InlineData("useUp(String purchase)", "\"useUp\", purchase.Text")]
        [InlineData("acknowledge(String purchase)", "\"acknowledge\", purchase.Text")]
        public void The_piece_has_what_the_game_calls(string method, string call)
        {
            Assert.Contains("\n    public void " + method + " {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("_piece.Call(" + call + ");\n", Game, StringComparison.Ordinal);
        }

        [Fact]
        public void The_game_makes_the_piece_and_hears_it_by_the_names_it_has()
        {
            Assert.Contains("package com.saturnwave.deduce.billing;", Piece, StringComparison.Ordinal);
            Assert.Contains("private const string JavaClass = \"com.saturnwave.deduce.billing.GooglePlay\";", Game, StringComparison.Ordinal);
            Assert.Contains("    public GooglePlay(Activity activity, String publicKey, Listener listener) {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("new AndroidJavaObject(JavaClass, AndroidApplication.currentActivity, key, new Listener(", Game, StringComparison.Ordinal);
            Assert.Contains("    public interface Listener {\n        void said(String answer);\n", Piece, StringComparison.Ordinal);
            Assert.Contains("base(JavaClass + \"$Listener\")", Game, StringComparison.Ordinal);
            Assert.Contains("public void said(string answer)", Game, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("says")]
        [InlineData("question")]
        [InlineData("prices")]
        [InlineData("product")]
        [InlineData("text")]
        [InlineData("millionths")]
        [InlineData("currency")]
        [InlineData("decimals")]
        [InlineData("purchases")]
        [InlineData("id")]
        [InlineData("state")]
        [InlineData("pending")]
        [InlineData("purchased")]
        [InlineData("acknowledged")]
        [InlineData("silence")]
        [InlineData("news")]
        [InlineData("theirs-already")]
        [InlineData("closed")]
        public void The_piece_writes_the_words_the_game_reads(string word)
        {
            Assert.Contains("\"" + word + "\"", Piece, StringComparison.Ordinal);
        }

        private static string SourceOf(string path) => File.ReadAllText(Path.Combine(RepositoryLayout.Root, path));
    }
}
