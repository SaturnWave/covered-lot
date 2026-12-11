using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// A word of the home screen's title (Q177's L2): COVERED, lettered on the tarp, and LOT, on the red plate. Each is drawn
    /// as its letters' outlines, so that a plate's outline can cut a letter, as the prototype's clip-path cuts LOT's T, and a
    /// letter's counter can take the plate's colour; a label's text allows neither. The outlines are the glyphs of the font
    /// the game ships for that face, Archivo Black at 125% width (UI/Fonts/Archivo-900-W125.ttf), read with fontTools' SVG
    /// path pen: in the font's units of 1/1000 em, y running down from the baseline, each from its own origin. Each letter
    /// stands where a browser sets it: the advances before it, the font's kerning of each pair and the word's tracking.
    /// </summary>
    public sealed class TitleWord
    {
        /// <summary>The font's units in an em.</summary>
        public const int EmUnits = 1000;

        /// <summary>
        /// The height the title centres on its plate, in em units: its capitals' height up to the O's top, whose curve
        /// overshoots the flat letters' 688, as the drawing Q177 chose centres it.
        /// </summary>
        public const int CapitalHeight = 700;

        private static readonly Glyph C = new Glyph(939, "M487 12Q338 12 240 -28.5Q142 -69 93.5 -148Q45 -227 45 -344Q45 -515 158 -607.5Q271 -700 489 -700Q609 -700 700 -662.5Q791 -625 842.5 -558.5Q894 -492 894 -405H654Q654 -441 633 -469Q612 -497 574 -513Q536 -529 485 -529Q421 -529 379.5 -506Q338 -483 318.5 -444Q299 -405 299 -357V-332Q299 -286 318.5 -246.5Q338 -207 378 -183Q418 -159 480 -159Q537 -159 577.5 -174Q618 -189 639.5 -216Q661 -243 661 -279H894Q894 -195 845.5 -129Q797 -63 706 -25.5Q615 12 487 12Z");
        private static readonly Glyph D = new Glyph(933, "M74 0V-688H474Q602 -688 695 -648Q788 -608 838 -531Q888 -454 888 -344Q888 -234 838 -157Q788 -80 695 -40Q602 0 474 0ZM321 -171H459Q500 -171 532 -183Q564 -195 587 -216.5Q610 -238 622 -267.5Q634 -297 634 -333V-357Q634 -393 622 -422Q610 -451 587 -472.5Q564 -494 532 -505.5Q500 -517 459 -517H321Z");
        private static readonly Glyph E = new Glyph(860, "M74 0V-688H809V-517H322V-428H742V-266H322V-171H817V0Z");
        private static readonly Glyph L = new Glyph(786, "M74 0V-688H321V-189H767V0Z");
        private static readonly Glyph O = new Glyph(1008, "M504 12Q363 12 260 -31Q157 -74 101 -153.5Q45 -233 45 -344Q45 -455 101 -535Q157 -615 260 -657.5Q363 -700 504 -700Q646 -700 748.5 -657.5Q851 -615 907 -535Q963 -455 963 -344Q963 -233 907 -153.5Q851 -74 748.5 -31Q646 12 504 12ZM504 -159Q551 -159 589 -171.5Q627 -184 654 -207.5Q681 -231 695 -263Q709 -295 709 -333V-357Q709 -395 695 -426.5Q681 -458 654 -481Q627 -504 589 -516.5Q551 -529 504 -529Q457 -529 419 -516.5Q381 -504 354 -481Q327 -458 313 -426.5Q299 -395 299 -357V-333Q299 -295 313 -263Q327 -231 354 -207.5Q381 -184 419 -171.5Q457 -159 504 -159Z");
        private static readonly Glyph R = new Glyph(943, "M74 0V-688H670Q747 -688 798.5 -656Q850 -624 876 -572Q902 -520 902 -460Q902 -391 871.5 -337.5Q841 -284 782 -252L918 0H639L535 -215H321V0ZM321 -386H583Q611 -386 630 -403.5Q649 -421 649 -452Q649 -473 640 -487.5Q631 -502 616.5 -509.5Q602 -517 583 -517H321Z");
        private static readonly Glyph T = new Glyph(877, "M315 0V-499H23V-688H854V-499H562V0Z");
        private static readonly Glyph V = new Glyph(938, "M343 0 8 -688H282L408 -399Q415 -384 426 -355.5Q437 -327 449 -295.5Q461 -264 470 -238H477Q485 -261 496 -291Q507 -321 518.5 -350Q530 -379 539 -399L667 -688H930L595 0Z");

        private TitleWord(int size, int tracking, Glyph[] letters, int[] kerning)
        {
            Size = size;
            var outlines = new ReadOnlyArray<PathCommand>[letters.Length];
            var advances = new int[letters.Length];
            var origins = new int[letters.Length];
            for (int index = 0; index < letters.Length; index++)
            {
                outlines[index] = letters[index].Outline;
                advances[index] = letters[index].Advance;
                origins[index] = index == 0 ? 0 : origins[index - 1] + advances[index - 1] + kerning[index - 1] + tracking;
            }

            Letters = ReadOnlyArray.Of(outlines);
            Advances = ReadOnlyArray.Of(advances);
            Origins = ReadOnlyArray.Of(origins);
        }

        /// <summary>COVERED on the tarp: the design's 25px, tracked -0.015 em. The font kerns O-V -40.</summary>
        public static TitleWord Covered { get; } = new TitleWord(
            size: 25,
            tracking: -15,
            letters: new[] { C, O, V, E, R, E, D },
            kerning: new[] { 0, -40, 0, 0, 0, 0 });

        /// <summary>LOT on the red plate: the design's 37px, tracked -0.02 em. The font kerns L-O -50 and O-T -30.</summary>
        public static TitleWord Lot { get; } = new TitleWord(
            size: 37,
            tracking: -20,
            letters: new[] { L, O, T },
            kerning: new[] { -50, -30 });

        /// <summary>The word's size, in panel units.</summary>
        public int Size { get; }

        /// <summary>The letters' outlines, each from its own origin on the baseline.</summary>
        public ReadOnlyArray<ReadOnlyArray<PathCommand>> Letters { get; }

        /// <summary>Each letter's advance, in em units: where the next would start, before kerning and tracking.</summary>
        public ReadOnlyArray<int> Advances { get; }

        /// <summary>Where each letter's origin stands along the baseline, in em units from the word's start.</summary>
        public ReadOnlyArray<int> Origins { get; }

        /// <summary>A glyph of the font: its advance, in em units, and its outline, read from its path data.</summary>
        private sealed class Glyph
        {
            public Glyph(int advance, string outline)
            {
                Advance = advance;
                Outline = PathData.Parse(outline);
            }

            public int Advance { get; }

            public ReadOnlyArray<PathCommand> Outline { get; }
        }
    }
}
