using System;
using PuzzleCore;
using PuzzleCore.Randomness;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// A pack of levels the game ships: the greybox test's two forms (<see cref="TestForm"/>), and the campaign, which the
    /// release plays (P15 item 9). Closed set, in the order the owner's switch on the level list goes through it.
    /// </summary>
    public enum ShippedPack
    {
        FormA,
        FormB,
        Campaign,
    }

    /// <summary>The shipped packs' ids, by which the engine names them and the Levels folder holds them.</summary>
    public static class ShippedPacks
    {
        public static ReadOnlyArray<ShippedPack> All { get; } = ReadOnlyArray.Of(ShippedPack.FormA, ShippedPack.FormB, ShippedPack.Campaign);

        public static ShippedPack Of(TestForm form) => form switch
        {
            TestForm.A => ShippedPack.FormA,
            TestForm.B => ShippedPack.FormB,
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "Unknown test form."),
        };

        public static PackId IdOf(ShippedPack pack) => pack switch
        {
            ShippedPack.FormA => TestForms.PackOf(TestForm.A),
            ShippedPack.FormB => TestForms.PackOf(TestForm.B),
            ShippedPack.Campaign => TestForms.Parsed("campaign-jam"),
            _ => throw new ArgumentOutOfRangeException(nameof(pack), pack, "Unknown shipped pack."),
        };

        /// <summary>The pack after this one, and after the last the first again.</summary>
        public static ShippedPack After(ShippedPack pack) => All[((int)pack + 1) % All.Count];
    }
}
