using System;
using System.IO;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The pieces of the game's own Java as their sources, and the client's class through which the game speaks with each (JavaPiece).</summary>
    internal static class JavaPieces
    {
        private static readonly string Caller = SourceOf("Assets/CoveredLot/Client/JavaPiece.cs");
        private static readonly string Listener = SourceOf("Assets/CoveredLot/Client/JavaListener.cs");

        public static string SourceOf(string path) => File.ReadAllText(Path.Combine(RepositoryLayout.Root, path));

        /// <summary>The piece of this source says its answers by the names the client's listener has, and takes the activity first and the listener last.</summary>
        public static void HearTheirListener(string piece)
        {
            Assert.Contains("    public interface Listener {\n        void said(String answer);\n", piece, StringComparison.Ordinal);
            Assert.Contains("(Activity activity, ", piece, StringComparison.Ordinal);
            Assert.Contains(", Listener listener) {\n", piece, StringComparison.Ordinal);
            Assert.Contains("new JavaListener(javaClass + \"$Listener\", ", Caller, StringComparison.Ordinal);
            Assert.Contains("arguments.Prepend(AndroidApplication.currentActivity).Append(listener).ToArray()", Caller, StringComparison.Ordinal);
            Assert.Contains("public void said(string answer)", Listener, StringComparison.Ordinal);
        }
    }
}
