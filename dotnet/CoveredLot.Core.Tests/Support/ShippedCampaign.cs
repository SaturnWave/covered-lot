using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Records;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The campaign the game ships in parts (P15 item 9), read from the pack's folder in Assets/Generated/Resources/Levels
    /// with the engine's strict readers, and put together again: every part's levels in one pack, and every part's grades in
    /// one presentation file.
    /// </summary>
    internal static class ShippedCampaign
    {
        public const string PackName = "campaign-jam";

        private static readonly Lazy<IReadOnlyDictionary<string, string>> TextsOnce = new(ReadTexts);

        private static readonly Lazy<PackFile> PackOnce = new(ReadPack);

        private static readonly Lazy<PresentationFile> GradesOnce = new(ReadGrades);

        /// <summary>Each text of the folder, by its path in the Levels folder: "campaign-jam/levels-00.json".</summary>
        public static IReadOnlyDictionary<string, string> Texts => TextsOnce.Value;

        public static PackIndex Index =>
            PackIndexJson.Read(Texts[PackName + "/index.json"]) is FileLoadResult<PackIndex>.Loaded loaded
                ? loaded.Value
                : throw new XunitException("The campaign's index does not read.");

        /// <summary>Every part's levels in the parts' order, as one pack.</summary>
        public static PackFile Pack => PackOnce.Value;

        /// <summary>Every part's grades in the parts' order, as one presentation file.</summary>
        public static PresentationFile Grades => GradesOnce.Value;

        /// <summary>The texts of the maps to each version of the pack after the first: none while it is on that one.</summary>
        public static IEnumerable<string> Maps => Parts("map-").Select(path => Texts[path]);

        /// <summary>The paths of the folder's texts that begin so, in the order of the parts: "levels-", "grades-" or "map-".</summary>
        public static IReadOnlyList<string> Parts(string kind) => Texts.Keys
            .Where(path => path.StartsWith(PackName + "/" + kind, StringComparison.Ordinal))
            .OrderBy(path => path.Length)
            .ThenBy(path => path, StringComparer.Ordinal)
            .ToList();

        public static PackFile PackAt(string path) => PackJson.Read(Texts[path]) is PackReadResult.Read read
            ? read.File
            : throw new XunitException(path + " does not read.");

        public static PresentationFile GradesAt(string path) => PresentationJson.Read(Texts[path]) is PresentationReadResult.Read read
            ? read.File
            : throw new XunitException(path + " does not read.");

        private static IReadOnlyDictionary<string, string> ReadTexts()
        {
            string levels = RepositoryLayout.FullPath(ShippedLevels.Folder);
            return Directory.EnumerateFiles(Path.Combine(levels, PackName))
                .Where(path => !path.EndsWith(".meta", StringComparison.Ordinal))
                .ToDictionary(path => PackName + "/" + Path.GetFileName(path), path => ShippedLevels.StrictUtf8.GetString(File.ReadAllBytes(path)), StringComparer.Ordinal);
        }

        private static PackFile ReadPack()
        {
            List<PackFile> parts = Parts("levels-").Select(PackAt).ToList();
            PackFile first = parts[0];
            return new PackFile(first.Game, first.Pack, first.PackVersion, first.RulesVersion, first.GeneratorVersion,
                levels: ReadOnlyArray.CopyOf(parts.SelectMany(part => part.Levels)), retired: ReadOnlyArray.Empty<PackLevel>());
        }

        private static PresentationFile ReadGrades()
        {
            List<PresentationFile> parts = Parts("grades-").Select(GradesAt).ToList();
            return new PresentationFile(parts[0].Game, parts[0].Pack, ReadOnlyArray.CopyOf(parts.SelectMany(part => part.Levels)));
        }
    }
}
