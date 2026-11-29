using System.Collections.Immutable;
using System.IO;
using CoveredLot.Core.Development;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The engine's golden records as Assets/Generated/Resources/Golden holds them, a test-only host: each record is read
    /// when the smoke test asks for it, by its file name, with strict UTF-8; a test may replace a record's text or take it
    /// out, through a copy. A record with no text gives None.
    /// </summary>
    internal sealed record GoldenTexts : IGoldenTexts
    {
        public const string Folder = "Assets/Generated/Resources/Golden";

        private GoldenTexts()
        {
        }

        /// <summary>The records the game ships, read from disk.</summary>
        public static GoldenTexts Shipped { get; } = new GoldenTexts();

        private ImmutableDictionary<GoldenRecord, Option<string>> Replaced { get; init; } = ImmutableDictionary<GoldenRecord, Option<string>>.Empty;

        /// <summary>The shipped text of a record.</summary>
        public static string ShippedText(GoldenRecord record) =>
            ShippedLevels.StrictUtf8.GetString(File.ReadAllBytes(RepositoryLayout.FullPath(Folder + "/" + record.FileName)));

        public GoldenTexts With(GoldenRecord record, string text) => this with { Replaced = Replaced.SetItem(record, Option.Some(text)) };

        public GoldenTexts Without(GoldenRecord record) => this with { Replaced = Replaced.SetItem(record, Option.None<string>()) };

        public Option<string> Read(GoldenRecord record)
        {
            if (Replaced.TryGetValue(record, out Option<string> replaced))
            {
                return replaced;
            }

            string path = RepositoryLayout.FullPath(Folder + "/" + record.FileName);
            return File.Exists(path) ? Option.Some(ShippedLevels.StrictUtf8.GetString(File.ReadAllBytes(path))) : Option.None<string>();
        }
    }
}
