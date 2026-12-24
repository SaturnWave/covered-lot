using System;
using System.Collections.Generic;
using System.Text;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// A pack's index (<see cref="PackIndex"/>) as the file beside the pack's parts, in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-pack-index", "formatVersion": 1, "pack": "campaign-jam", "packVersion": 1, "slots": "PPCP-P" }
    /// </code>
    /// "slots" has a letter for each slot from slot 0: P for a level whose vehicles all start uncovered, C for a covered one,
    /// and - for no level; the last is a level's. dotnet/CoveredLot.PackParts writes it for the engine sync. Reading is
    /// strict: a text that holds anything else is no index.
    /// </summary>
    public static class PackIndexJson
    {
        public const string Format = "covered-lot-pack-index";
        public const int FormatVersion = 1;

        private const string PackMember = "pack";
        private const string PackVersionMember = "packVersion";
        private const string SlotsMember = "slots";

        public static string Write(PackIndex index)
        {
            var slots = new StringBuilder(index.Slots.Count);
            foreach (SlotKind slot in index.Slots)
            {
                slots.Append(LetterOf(slot));
            }

            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(PackMember, new JsonString(index.Pack.Value)));
            members.Add(new JsonMember(PackVersionMember, new JsonInteger(index.Version.Value)));
            members.Add(new JsonMember(SlotsMember, new JsonString(slots.ToString())));
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The index the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<PackIndex> Read(string text) => BookJson.Read<PackIndex>(text, Format, FormatVersion, IndexOf);

        private static PackIndex? IndexOf(JsonFields root, List<FileProblem> problems)
        {
            string? id = root.RequiredString(PackMember);
            long? version = root.RequiredInteger(PackVersionMember, 1, int.MaxValue);
            string? letters = root.RequiredString(SlotsMember);
            if (id == null || version == null || letters == null)
            {
                return null;
            }

            if (!PackId.Parse(id).TryGet(out PackId pack))
            {
                root.Report(PackMember, "is no pack's id");
                return null;
            }

            if (!SlotsOf(letters).TryGet(out ReadOnlyArray<SlotKind> slots))
            {
                root.Report(SlotsMember, "is not a letter P, C or - for each slot, the last a level's");
                return null;
            }

            return new PackIndex(pack, new PackVersion((int)version.Value), slots);
        }

        private static Option<ReadOnlyArray<SlotKind>> SlotsOf(string letters)
        {
            var slots = new List<SlotKind>(letters.Length);
            foreach (char letter in letters)
            {
                if (!KindOf(letter).TryGet(out SlotKind kind))
                {
                    return Option.None<ReadOnlyArray<SlotKind>>();
                }

                slots.Add(kind);
            }

            return slots.Count > 0 && slots[slots.Count - 1] != SlotKind.Empty
                ? Option.Some(ReadOnlyArray.CopyOf(slots))
                : Option.None<ReadOnlyArray<SlotKind>>();
        }

        private static char LetterOf(SlotKind kind) => kind switch
        {
            SlotKind.Empty => '-',
            SlotKind.Plain => 'P',
            SlotKind.Covered => 'C',
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "An index has no letter for this kind of slot."),
        };

        private static Option<SlotKind> KindOf(char letter) => letter switch
        {
            '-' => Option.Some(SlotKind.Empty),
            'P' => Option.Some(SlotKind.Plain),
            'C' => Option.Some(SlotKind.Covered),
            _ => Option.None<SlotKind>(),
        };
    }
}
