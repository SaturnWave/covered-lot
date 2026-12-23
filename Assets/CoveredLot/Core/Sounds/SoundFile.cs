using System;
using System.Collections.Generic;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Sounds
{
    /// <summary>
    /// One of the game's effects, by its file in Assets/CoveredLot/Resources/Sounds, which tools/sounds/make.py writes. Closed
    /// set: every file in that folder but the music's (<see cref="MusicPath"/>) is named here once.
    /// </summary>
    public sealed class SoundFile
    {
        /// <summary>The path Resources.Load takes for the music.</summary>
        public const string MusicPath = Folder + "music";

        private const string Folder = "Sounds/";

        // Before All, which holds them: a class's static members are made in the order they stand in.
        private static readonly ReadOnlyArray<SoundFile> Notes = OfEachColour("note");
        private static readonly ReadOnlyArray<SoundFile> Clears = OfEachColour("cleared");
        private static readonly ReadOnlyArray<SoundFile> Stars = Takes("star", 3);

        private SoundFile(string name) => Name = name;

        /// <summary>A piece comes down in its bay: three takes, as every move ends with it.</summary>
        public static ReadOnlyArray<SoundFile> Clacks { get; } = Takes("clack", 3);

        /// <summary>A piece slides out of the lot.</summary>
        public static ReadOnlyArray<SoundFile> Slides { get; } = Takes("slide", 3);

        /// <summary>A tarp is pulled off the piece that leaves.</summary>
        public static ReadOnlyArray<SoundFile> Tarps { get; } = Takes("tarp", 2);

        /// <summary>A piece runs into what stands in its way.</summary>
        public static ReadOnlyArray<SoundFile> Knocks { get; } = Takes("knock", 2);

        /// <summary>A colour is marked on a tarp, or its mark taken off.</summary>
        public static ReadOnlyArray<SoundFile> Marks { get; } = Takes("marked", 2);

        /// <summary>The colour under a tarp comes to light as its piece leaves.</summary>
        public static SoundFile Revealed { get; } = new("revealed");

        /// <summary>Insight lifts a tarp to look under it.</summary>
        public static SoundFile Peeked { get; } = new("peeked");

        /// <summary>A slide has gone far enough to send the piece out.</summary>
        public static SoundFile Armed { get; } = new("armed");

        /// <summary>A plate or a printed ticket is pressed.</summary>
        public static SoundFile Pressed { get; } = new("pressed");

        /// <summary>The level is lost.</summary>
        public static SoundFile Failed { get; } = new("failed");

        /// <summary>The lot is empty.</summary>
        public static SoundFile Won { get; } = new("won");

        /// <summary>Every effect.</summary>
        public static ReadOnlyArray<SoundFile> All { get; } = Every();

        /// <summary>The file's name without its extension: "clack-1".</summary>
        public string Name { get; }

        /// <summary>The path Resources.Load takes for the file.</summary>
        public string ResourcesPath => Folder + Name;

        /// <summary>The note a colour has as its piece lands: the lighter the colour, the higher the note.</summary>
        public static SoundFile NoteOf(Swatch swatch) => Notes[(int)swatch];

        /// <summary>Three of a colour leave the bays: three notes up, from the colour's own.</summary>
        public static SoundFile ClearedOf(Swatch swatch) => Clears[(int)swatch];

        /// <summary>A star of the win card comes in: the first, the second or the third, each higher than the one before.</summary>
        public static SoundFile StarOf(StarRating star) => Stars[(int)star - (int)StarRating.One];

        public override string ToString() => Name;

        /// <summary>The takes of one event, of which the game never plays the same twice running (<see cref="SoundTakes"/>).</summary>
        private static ReadOnlyArray<SoundFile> Takes(string name, int count)
        {
            var takes = new SoundFile[count];
            for (int index = 0; index < count; index++)
            {
                takes[index] = new SoundFile(name + "-" + (char)('1' + index));
            }

            return ReadOnlyArray.CopyOf(takes);
        }

        /// <summary>One file for each colour, in the order of the swatches.</summary>
        private static ReadOnlyArray<SoundFile> OfEachColour(string name) => ReadOnlyArray.Of(
            new SoundFile(name + "-red"),
            new SoundFile(name + "-blue"),
            new SoundFile(name + "-yellow"),
            new SoundFile(name + "-green"),
            new SoundFile(name + "-pink"),
            new SoundFile(name + "-orange"));

        private static ReadOnlyArray<SoundFile> Every()
        {
            var every = new List<SoundFile> { Revealed, Peeked, Armed, Pressed, Failed, Won };
            foreach (ReadOnlyArray<SoundFile> some in new[] { Clacks, Slides, Tarps, Knocks, Marks, Notes, Clears, Stars })
            {
                every.AddRange(some);
            }

            return ReadOnlyArray.CopyOf(every);
        }
    }
}
