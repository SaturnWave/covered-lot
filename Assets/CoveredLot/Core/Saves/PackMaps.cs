using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Records;

namespace CoveredLot.Core.Saves
{
    /// <summary>
    /// Carries a player's progress from the version of the pack it was played on to the one the game ships (Q120). An update
    /// that changes the pack ships a map from every version to the next, and the engine applies each in turn
    /// (<see cref="PackMap.ApplyTo"/>), so a player may skip any number of updates.
    /// </summary>
    internal static class PackMaps
    {
        /// <summary>
        /// The progress on the shipped version: as it is when it was played there. Otherwise what stands in its way: the
        /// save's pack or version, or a map that is missing, does not read or refuses the progress.
        /// </summary>
        internal static FileLoadResult<PackProgress> CarriedTo(PackIndex shipped, PackProgress kept, ILevelTexts texts)
        {
            if (kept.Pack != shipped.Pack || kept.Version.Value > shipped.Version.Value)
            {
                return Stuck("$", "was played on version " + kept.Version.ToString() + " of " + kept.Pack.Value + ", which the game does not ship nor carry on from");
            }

            PackProgress progress = kept;
            while (progress.Version != shipped.Version)
            {
                FileLoadResult<PackProgress> next = Mapped(progress, new LevelTextName.Map(shipped.Pack, new PackVersion(progress.Version.Value + 1)), texts);
                if (!(next is FileLoadResult<PackProgress>.Loaded mapped))
                {
                    return next;
                }

                progress = mapped.Value;
            }

            return HoldsEveryLevelOf(progress, shipped)
                ? new FileLoadResult<PackProgress>.Loaded(progress)
                : Stuck("$", "names a slot that version " + shipped.Version.ToString() + " of the pack has no level at");
        }

        private static FileLoadResult<PackProgress> Mapped(PackProgress progress, LevelTextName.Map name, ILevelTexts texts)
        {
            if (!texts.Read(name).TryGet(out string? text) || !(PackMapJson.Read(text) is PackMapReadResult.Read read))
            {
                return Stuck(name.FileName, "is missing or does not read");
            }

            return read.Map.ApplyTo(progress) switch
            {
                PackMapResult.Applied applied => new FileLoadResult<PackProgress>.Loaded(applied.Progress),
                PackMapResult.Refused refused => Stuck(name.FileName, "refuses the save at " + refused.Level.Value),
                PackMapResult.OtherPack or PackMapResult.EarlierVersion or PackMapResult.LaterVersion => Stuck(name.FileName, "is a map from another version"),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        private static bool HoldsEveryLevelOf(PackProgress progress, PackIndex shipped)
        {
            IEnumerable<LevelId> played = progress.Won.Select(level => level.Level);
            return (progress.Place is PackPlace.At at ? played.Append(at.Level) : played).All(level => shipped.NumberOf(level).HasValue);
        }

        private static FileLoadResult<PackProgress> Stuck(string path, string message) =>
            new FileLoadResult<PackProgress>.Invalid(new[] { new FileProblem(path, message) });
    }
}
