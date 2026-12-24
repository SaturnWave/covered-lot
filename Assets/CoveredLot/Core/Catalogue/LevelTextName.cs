using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// A text about the levels that the game asks the host for (design section 5): a form's presentation file or a level it
    /// lists, both in the form's folder, named by its pack id (P12); the index of a pack in parts, the levels or the grades of
    /// one part, or the map to one of its versions, in that pack's folder (P15 item 9); or the Example. Each carries both names
    /// a host may need: its path for Resources.Load, which takes no extension
    /// ("Levels/greybox-jam-1-a/greybox-jam-1-a-0000"), and its path in Assets/Generated/Resources/Levels, where
    /// tools/sync-engine.sh writes it ("greybox-jam-1-a/greybox-jam-1-a-0000.txt"). Closed: only Core names texts.
    /// </summary>
    public abstract class LevelTextName
    {
        private const string ResourcesFolder = "Levels/";
        private const string TextExtension = ".txt";
        private const string JsonExtension = ".json";

        /// <summary>
        /// The text's path in the Levels folder, without its extension: a pack's folder and the text's name in it, or
        /// "six-by-six".
        /// </summary>
        private readonly string _assetName;

        private LevelTextName(string assetName) => _assetName = assetName;

        /// <summary>The path Resources.Load takes for the text: the Levels folder and the text's path in it, without an extension.</summary>
        public string ResourcesPath => ResourcesFolder + _assetName;

        /// <summary>The text's path in Assets/Generated/Resources/Levels, with its extension.</summary>
        public abstract string FileName { get; }

        /// <summary>A level a form's presentation file lists, which tools/sync-engine.sh names by the level's id in the form's folder.</summary>
        public sealed class Level : LevelTextName
        {
            internal Level(PackId pack, LevelId id)
                : base(pack.Value + "/" + id.Value)
            {
                Pack = pack;
                Id = id;
            }

            public PackId Pack { get; }

            public LevelId Id { get; }

            public override string FileName => _assetName + TextExtension;
        }

        /// <summary>A form's presentation file: the index of its levels, with each level's slot, fingerprint and grades.</summary>
        public sealed class Presentation : LevelTextName
        {
            internal Presentation(PackId pack)
                : base(pack.Value + "/presentation") => Pack = pack;

            public PackId Pack { get; }

            public override string FileName => _assetName + JsonExtension;
        }

        /// <summary>The index of a pack in parts (<see cref="PackIndexJson"/>).</summary>
        public sealed class Index : LevelTextName
        {
            internal Index(PackId pack)
                : base(pack.Value + "/index")
            {
            }

            public override string FileName => _assetName + JsonExtension;
        }

        /// <summary>The levels of one part of a pack, with their texts, as the engine's pack file of these levels alone.</summary>
        public sealed class PartLevels : LevelTextName
        {
            internal PartLevels(PackId pack, PackPart part)
                : base(pack.Value + "/levels-" + part.ToString())
            {
            }

            public override string FileName => _assetName + JsonExtension;
        }

        /// <summary>The grades of the levels of one part of a pack, as the engine's presentation file of these levels alone.</summary>
        public sealed class PartGrades : LevelTextName
        {
            internal PartGrades(PackId pack, PackPart part)
                : base(pack.Value + "/grades-" + part.ToString())
            {
            }

            public override string FileName => _assetName + JsonExtension;
        }

        /// <summary>The map that carries a player's progress to a version of a pack from the one before it (Q120), as the engine's pack writer writes it.</summary>
        public sealed class Map : LevelTextName
        {
            internal Map(PackId pack, PackVersion to)
                : base(pack.Value + "/map-" + to.ToString())
            {
            }

            public override string FileName => _assetName + JsonExtension;
        }

        /// <summary>The Example: the brief's covered 6x6 rules board, which the level list shows first.</summary>
        public sealed class Example : LevelTextName
        {
            internal Example()
                : base("six-by-six")
            {
            }

            public override string FileName => _assetName + TextExtension;
        }
    }
}
