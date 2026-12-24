using System;
using PuzzleCore;
using PuzzleCore.Randomness;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// The greybox test's two forms (P12, Q88). Each tester plays one, which their tester code picks. Both hold the same
    /// boards after the same warm-up: form A shows each couple's first board covered and its second plain, form B the
    /// reverse. Each form is a pack of its own, which the engine builds and pins and tools/sync-engine.sh stages in a folder
    /// named by its pack id.
    /// </summary>
    public enum TestForm
    {
        A,
        B,
    }

    /// <summary>The forms' pack ids, the greybox build's with "-a" or "-b" (the engine's greybox command names them so).</summary>
    public static class TestForms
    {
        /// <summary>The greybox build both forms come from.</summary>
        public const string Build = "greybox-jam-1";

        /// <summary>Both forms, A first.</summary>
        public static ReadOnlyArray<TestForm> All { get; } = ReadOnlyArray.Of(TestForm.A, TestForm.B);

        public static PackId PackOf(TestForm form) => form switch
        {
            TestForm.A => Parsed(Build + "-a"),
            TestForm.B => Parsed(Build + "-b"),
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "Unknown test form."),
        };

        /// <summary>The pack id the text names; the shipped packs' ids are constants a test pins, so one that does not parse is a bug.</summary>
        internal static PackId Parsed(string text) => PackId.Parse(text).TryGet(out PackId pack)
            ? pack
            : throw new InvalidOperationException(text + " is not a pack id.");
    }
}
