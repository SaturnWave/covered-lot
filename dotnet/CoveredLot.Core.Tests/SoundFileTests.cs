using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's effects and the music as files (P15 item 3): the folder holds each one Core names and nothing else; each
    /// effect is a plain mono recording that starts at once, stays clear of full scale and is over when its event is; and
    /// the colours' notes rise with the colours' lightness, one scale for all of them.
    /// </summary>
    public sealed class SoundFileTests
    {
        private const string Folder = "Assets/CoveredLot/Resources/Sounds";

        /// <summary>The five notes of C major pentatonic from C5 up, and the next C, in hertz.</summary>
        private static readonly double[] Scale = { 523.25, 587.33, 659.26, 783.99, 880.00, 1046.50 };

        /// <summary>The longest an effect may go on, by its event: nearly all of its energy has sounded by then.</summary>
        private static readonly (string Event, double Seconds)[] Longest =
        {
            ("clack", 0.15), ("note", 0.20), ("knock", 0.15), ("slide", 0.25), ("tarp", 0.35), ("marked", 0.10), ("armed", 0.05), ("pressed", 0.08),
            ("revealed", 0.45), ("peeked", 0.45), ("cleared", 0.65), ("failed", 0.80), ("won", 1.20), ("star", 0.60),
        };

        public static TheoryData<string> Names => new(SoundFile.All.Select(sound => sound.Name));

        [Fact]
        public void The_folder_holds_every_effect_named_here_and_the_music_and_nothing_else()
        {
            string[] files = Directory.GetFiles(RepositoryLayout.FullPath(Folder)).Select(path => Path.GetFileName(path)).Where(name => !name.EndsWith(".meta", StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal).ToArray();
            string[] named = SoundFile.All.Select(sound => sound.Name + ".wav").Append("music.ogg").OrderBy(name => name, StringComparer.Ordinal).ToArray();

            Assert.Equal(named, files);
            Assert.Equal(33, SoundFile.All.Count);
            Assert.Equal("Sounds/music", SoundFile.MusicPath);
            Assert.All(SoundFile.All, sound => Assert.Equal("Sounds/" + sound.Name, sound.ResourcesPath));
        }

        [Fact]
        public void Each_colour_has_a_note_and_a_rise_of_its_own_and_each_star_its_sound()
        {
            Swatch[] swatches = Enum.GetValues<Swatch>();

            Assert.Equal(
                new[] { "note-red", "note-blue", "note-yellow", "note-green", "note-pink", "note-orange" },
                swatches.Select(swatch => SoundFile.NoteOf(swatch).Name));
            Assert.Equal(
                new[] { "cleared-red", "cleared-blue", "cleared-yellow", "cleared-green", "cleared-pink", "cleared-orange" },
                swatches.Select(swatch => SoundFile.ClearedOf(swatch).Name));
            Assert.Equal(new[] { "star-1", "star-2", "star-3" }, Enum.GetValues<StarRating>().Select(star => SoundFile.StarOf(star).ToString()));
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void An_effect_is_a_mono_recording_that_starts_at_once_and_stays_clear_of_full_scale(string name)
        {
            WavFile file = FileOf(name);

            double begins = (double)Array.FindIndex(file.Samples, sample => Math.Abs(sample) > file.Peak / 20.0) / file.Rate;

            Assert.Equal((1, 48_000, 16), (file.Channels, file.Rate, file.Bits));
            Assert.InRange(begins, 0.0, 0.015);
            Assert.InRange(file.Peak, 0.01, 0.708);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void An_effect_is_over_when_its_event_is(string name)
        {
            double longest = Longest.Single(one => name.StartsWith(one.Event, StringComparison.Ordinal)).Seconds;

            Assert.InRange(FileOf(name).SecondsUntil(0.99), 0.0, longest);
        }

        [Fact]
        public void The_lighter_a_colour_is_on_the_sheet_the_higher_its_note()
        {
            List<Swatch> byLightness = Enum.GetValues<Swatch>().OrderBy(LightnessOf).ToList();

            List<double> notes = byLightness.Select(swatch => StrongestNoteOf(SoundFile.NoteOf(swatch).Name)).ToList();

            Assert.Equal(Scale, notes);
        }

        private static WavFile FileOf(string name) => WavFile.Read(RepositoryLayout.FullPath(Folder + "/" + name + ".wav"));

        private static double StrongestNoteOf(string name)
        {
            WavFile file = FileOf(name);

            return Scale.OrderByDescending(file.LevelOf).First();
        }

        /// <summary>The luminance of the colour the sheet paints the swatch with, as WCAG counts it.</summary>
        private static double LightnessOf(Swatch swatch)
        {
            string sheet = File.ReadAllText(RepositoryLayout.FullPath("Assets/CoveredLot/UI/CoveredLot.uss"));
            string rule = "\\." + StyleNames.Of(swatch) + " \\{\\s*--cl-swatch: #([0-9a-f]{6});";
            int colour = int.Parse(Regex.Match(sheet, rule).Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            return (0.2126 * Linear(colour >> 16)) + (0.7152 * Linear((colour >> 8) & 0xFF)) + (0.0722 * Linear(colour & 0xFF));
        }

        private static double Linear(int part)
        {
            double value = part / 255.0;

            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
