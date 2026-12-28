using System;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's piece that asks Google Play Games who plays is Java, and the game calls it by names that no compiler compares:
    /// that the two agree on them, and on the words of the answers, is read from both sources. tools/check-android-libraries.sh
    /// plays the Java itself.
    /// </summary>
    public sealed class PlayGamesPieceTests
    {
        private const string Library = "Assets/Plugins/Android/GooglePlayGames.androidlib/src/main/";

        private static readonly string Piece = JavaPieces.SourceOf(Library + "java/com/saturnwave/deduce/games/GooglePlayGames.java");
        private static readonly string Game = JavaPieces.SourceOf("Assets/CoveredLot/Client/PhonePlayGames.cs");

        [Fact]
        public void The_game_makes_the_piece_asks_it_and_hears_it_by_the_names_it_has()
        {
            Assert.Contains("package com.saturnwave.deduce.games;", Piece, StringComparison.Ordinal);
            Assert.Contains("private const string JavaClass = \"com.saturnwave.deduce.games.GooglePlayGames\";", Game, StringComparison.Ordinal);
            Assert.Contains("    public GooglePlayGames(Activity activity, String server, Listener listener) {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("answer => _answered(answer.Code), ids.Server);\n", Game, StringComparison.Ordinal);
            Assert.Contains("\n    public void signIn() {\n", Piece, StringComparison.Ordinal);
            Assert.Contains("_piece.Call(\"signIn\");\n", Game, StringComparison.Ordinal);
            JavaPieces.HearTheirListener(Piece);
        }

        [Theory]
        [InlineData("says")]
        [InlineData("code")]
        [InlineData("none")]
        public void The_piece_writes_the_words_the_game_reads(string word)
        {
            Assert.Contains("\"" + word + "\"", Piece, StringComparison.Ordinal);
        }

        /// <summary>
        /// Google's library starts with the app, and signs the player in, unless the manifest takes what starts it out. That it
        /// is out of what the phone gets, tools/check-play-games.sh reads from each APK.
        /// </summary>
        [Fact]
        public void Google_s_library_starts_when_the_game_asks_and_not_with_the_app()
        {
            string manifest = JavaPieces.SourceOf(Library + "AndroidManifest.xml").ReplaceLineEndings(" ");

            Assert.Matches("<provider +android:name=\"com\\.google\\.android\\.gms\\.games\\.provider\\.PlayGamesInitProvider\" +tools:node=\"remove\" />", manifest);
            Assert.Matches("<meta-data +android:name=\"com\\.google\\.android\\.gms\\.games\\.SUPPRESS_GAME_PROFILE_CREATION\" +android:value=\"true\" />", manifest);
            Assert.Contains("PlayGamesSdk.initialize(", Piece, StringComparison.Ordinal);
        }
    }
}
