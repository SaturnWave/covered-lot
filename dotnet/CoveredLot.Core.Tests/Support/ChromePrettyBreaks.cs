namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// How Chrome breaks the design's paragraphs with <c>text-wrap: pretty</c>, measured in the prototype (Covered Lot -
    /// Game Prototype.html, headless Chrome, 2026-12-03) at every width from 100 to 320 units: each paragraph's words as
    /// Chrome sets them, set on one line, in sixty-fourths of a unit (Chrome's layout unit), the space between two words,
    /// and the first word of each line after the first, over each run of widths that break alike. Rule 4 at 159 units is
    /// left out: Chrome fits there a line the sixty-fourths measure a hair too wide, a tie the words' rounding decides.
    /// </summary>
    internal static class ChromePrettyBreaks
    {
        public static readonly Paragraph[] Paragraphs =
        {
            new Paragraph(
                "Rule1",
                "600 15px",
                "Get every piece out to win.",
                new[] { 1603, 2441, 2414, 1436, 876, 1819 },
                191,
                new[]
                {
                    new Run(100, 106, new[] { 2, 4 }),
                    new Run(107, 132, new[] { 3 }),
                    new Run(133, 180, new[] { 4 }),
                    new Run(181, 320, System.Array.Empty<int>()),
                }),
            new Paragraph(
                "Rule2",
                "600 15px",
                "Drag a piece out the way its nose points. It goes only if nothing is in its way.",
                new[] { 2138, 535, 2414, 1436, 1401, 1766, 1064, 2193, 3055, 573, 2201, 1885, 538, 3367, 763, 803, 1064, 1938 },
                191,
                new[]
                {
                    new Run(100, 102, new[] { 3, 7, 10, 13, 16 }),
                    new Run(103, 110, new[] { 3, 7, 9, 13, 16 }),
                    new Run(111, 111, new[] { 4, 8, 11, 14 }),
                    new Run(112, 126, new[] { 4, 8, 11, 15 }),
                    new Run(127, 135, new[] { 4, 8, 11, 16 }),
                    new Run(136, 145, new[] { 5, 9, 13 }),
                    new Run(146, 147, new[] { 5, 9, 14 }),
                    new Run(148, 148, new[] { 5, 10, 14 }),
                    new Run(149, 164, new[] { 5, 10, 15 }),
                    new Run(165, 179, new[] { 5, 10, 16 }),
                    new Run(180, 185, new[] { 6, 11 }),
                    new Run(186, 223, new[] { 7, 13 }),
                    new Run(224, 226, new[] { 8, 15 }),
                    new Run(227, 273, new[] { 8, 16 }),
                    new Run(274, 285, new[] { 9 }),
                    new Run(286, 320, new[] { 10 }),
                }),
            new Paragraph(
                "Rule3",
                "600 15px",
                "Each piece that leaves waits in one of the bays below.",
                new[] { 2265, 2414, 1698, 2881, 2320, 804, 1674, 870, 1402, 2130, 2824 },
                191,
                new[]
                {
                    new Run(100, 105, new[] { 2, 4, 8, 10 }),
                    new Run(106, 128, new[] { 3, 6, 10 }),
                    new Run(129, 145, new[] { 3, 7 }),
                    new Run(146, 153, new[] { 3, 8 }),
                    new Run(154, 192, new[] { 4, 9 }),
                    new Run(193, 208, new[] { 5 }),
                    new Run(209, 237, new[] { 6 }),
                    new Run(238, 254, new[] { 7 }),
                    new Run(255, 278, new[] { 8 }),
                    new Run(279, 320, new[] { 9 }),
                }),
            new Paragraph(
                "Rule4",
                "600 15px",
                "Three of one colour in the bays leave together and free their bays.",
                new[] { 2570, 870, 1674, 2805, 803, 1402, 2130, 2362, 3711, 1664, 1711, 1972, 2418 },
                191,
                new[]
                {
                    new Run(100, 101, new[] { 3, 6, 8, 10, 12 }),
                    new Run(102, 116, new[] { 3, 6, 8, 10 }),
                    new Run(117, 126, new[] { 3, 6, 8, 11 }),
                    new Run(127, 132, new[] { 3, 7, 10 }),
                    new Run(133, 148, new[] { 4, 8, 11 }),
                    new Run(149, 150, new[] { 5, 8, 11 }),
                    new Run(151, 158, new[] { 4, 8, 11 }),
                    new Run(160, 173, new[] { 5, 9 }),
                    new Run(174, 192, new[] { 6, 10 }),
                    new Run(193, 231, new[] { 6, 11 }),
                    new Run(232, 249, new[] { 7 }),
                    new Run(250, 310, new[] { 8 }),
                    new Run(311, 320, new[] { 9 }),
                }),
            new Paragraph(
                "Rule5",
                "600 15px",
                "If every bay is full, the level is lost.",
                new[] { 566, 2441, 1611, 762, 1628, 1401, 2070, 762, 1926 },
                191,
                new[]
                {
                    new Run(100, 121, new[] { 4, 7 }),
                    new Run(122, 146, new[] { 5 }),
                    new Run(147, 181, new[] { 6 }),
                    new Run(182, 229, new[] { 7 }),
                    new Run(230, 320, System.Array.Empty<int>()),
                }),
            new Paragraph(
                "Rule6",
                "600 15px",
                "Pieces under a tarp hide their colour until they leave. \"Still covered\" counts them by colour. A tag gives a clue: \"not R\" means not red.",
                new[] { 3007, 2557, 534, 1753, 1910, 1972, 2804, 1907, 1909, 2650, 2095, 4017, 3041, 2229, 1077, 3006, 681, 1404, 2376, 535, 2188, 1864, 1115, 2980, 1437, 1734 },
                191,
                new[]
                {
                    new Run(100, 101, new[] { 2, 5, 7, 9, 11, 12, 14, 17, 20, 22, 24 }),
                    new Run(102, 102, new[] { 3, 6, 8, 10, 12, 14, 17, 20, 22, 24 }),
                    new Run(103, 105, new[] { 3, 6, 8, 10, 12, 14, 17, 20, 23 }),
                    new Run(106, 109, new[] { 3, 6, 8, 10, 12, 15, 18, 21, 24 }),
                    new Run(110, 113, new[] { 3, 6, 9, 11, 12, 15, 18, 21, 24 }),
                    new Run(114, 118, new[] { 3, 6, 9, 11, 13, 16, 20, 23 }),
                    new Run(119, 131, new[] { 3, 6, 9, 11, 13, 17, 21, 24 }),
                    new Run(132, 136, new[] { 4, 7, 10, 12, 15, 19, 23 }),
                    new Run(137, 142, new[] { 4, 7, 10, 12, 15, 20, 24 }),
                    new Run(143, 143, new[] { 4, 7, 11, 13, 17, 22 }),
                    new Run(144, 151, new[] { 4, 8, 11, 13, 18, 23 }),
                    new Run(152, 156, new[] { 4, 8, 11, 14, 19, 24 }),
                    new Run(157, 161, new[] { 4, 8, 11, 14, 20, 24 }),
                    new Run(162, 164, new[] { 4, 8, 11, 14, 19, 24 }),
                    new Run(165, 168, new[] { 5, 9, 12, 16, 22 }),
                    new Run(169, 187, new[] { 5, 9, 12, 17, 23 }),
                    new Run(188, 191, new[] { 5, 10, 13, 19, 24 }),
                    new Run(192, 193, new[] { 5, 10, 14, 20 }),
                    new Run(194, 198, new[] { 5, 10, 14, 21 }),
                    new Run(199, 206, new[] { 6, 11, 15, 21 }),
                    new Run(207, 220, new[] { 6, 11, 15, 22 }),
                    new Run(221, 226, new[] { 6, 11, 16, 23 }),
                    new Run(227, 234, new[] { 6, 11, 16, 24 }),
                    new Run(235, 238, new[] { 6, 11, 17, 24 }),
                    new Run(239, 245, new[] { 6, 11, 16, 24 }),
                    new Run(246, 258, new[] { 7, 12, 20 }),
                    new Run(259, 263, new[] { 7, 13, 21 }),
                    new Run(264, 277, new[] { 7, 13, 22 }),
                    new Run(278, 283, new[] { 8, 14, 23 }),
                    new Run(284, 310, new[] { 8, 15, 24 }),
                    new Run(311, 314, new[] { 9, 16 }),
                    new Run(315, 320, new[] { 9, 17 }),
                }),
            new Paragraph(
                "Rule7",
                "600 15px",
                "Press and hold a tarp to mark the colours it could be. Tap a colour under \"Still covered\" to outline the tarps with no marks or marked with that colour.",
                new[] { 2559, 1664, 1946, 534, 1752, 877, 2201, 1402, 3343, 544, 2470, 1396, 1620, 535, 2804, 2557, 2095, 4017, 877, 3019, 1402, 2271, 1833, 1136, 2720, 904, 3303, 1833, 1698, 3006 },
                191,
                new[]
                {
                    new Run(100, 102, new[] { 2, 6, 8, 10, 13, 16, 18, 21, 24, 26, 28 }),
                    new Run(103, 103, new[] { 3, 7, 10, 13, 16, 18, 21, 24, 26, 28 }),
                    new Run(104, 112, new[] { 3, 7, 10, 14, 16, 18, 21, 24, 26, 28 }),
                    new Run(113, 113, new[] { 3, 7, 10, 14, 16, 18, 21, 24, 26, 29 }),
                    new Run(114, 129, new[] { 4, 8, 11, 15, 17, 19, 22, 26, 29 }),
                    new Run(130, 130, new[] { 4, 8, 11, 15, 17, 20, 24, 27 }),
                    new Run(131, 140, new[] { 4, 8, 12, 16, 19, 22, 26, 29 }),
                    new Run(141, 142, new[] { 4, 8, 12, 16, 19, 22, 25, 28 }),
                    new Run(143, 144, new[] { 4, 8, 12, 16, 19, 23, 27 }),
                    new Run(145, 145, new[] { 5, 10, 14, 17, 20, 24, 27 }),
                    new Run(146, 149, new[] { 5, 10, 14, 17, 20, 24, 28 }),
                    new Run(150, 158, new[] { 5, 10, 15, 18, 22, 25, 28 }),
                    new Run(159, 160, new[] { 5, 10, 15, 19, 23, 27 }),
                    new Run(161, 162, new[] { 6, 10, 15, 19, 23, 27 }),
                    new Run(163, 167, new[] { 6, 10, 15, 19, 24, 28 }),
                    new Run(168, 175, new[] { 6, 11, 16, 19, 24, 28 }),
                    new Run(176, 186, new[] { 6, 11, 16, 20, 26 }),
                    new Run(187, 192, new[] { 6, 11, 17, 21, 26 }),
                    new Run(193, 198, new[] { 6, 12, 17, 22, 27 }),
                    new Run(199, 208, new[] { 7, 14, 18, 23, 28 }),
                    new Run(209, 222, new[] { 7, 14, 19, 25 }),
                    new Run(223, 229, new[] { 8, 15, 20, 26 }),
                    new Run(230, 233, new[] { 8, 15, 20, 27 }),
                    new Run(234, 236, new[] { 8, 15, 21, 27 }),
                    new Run(237, 260, new[] { 8, 15, 21, 28 }),
                    new Run(261, 278, new[] { 8, 16, 23 }),
                    new Run(279, 289, new[] { 9, 17, 24 }),
                    new Run(290, 290, new[] { 10, 17, 24 }),
                    new Run(291, 294, new[] { 10, 17, 25 }),
                    new Run(295, 296, new[] { 10, 18, 26 }),
                    new Run(297, 310, new[] { 10, 18, 27 }),
                    new Run(311, 311, new[] { 10, 19, 27 }),
                    new Run(312, 320, new[] { 10, 19, 28 }),
                }),
            new Paragraph(
                "Rule8",
                "600 15px",
                "\"Most bays used\" counts the most bays full at once. Match the par for 3 stars.",
                new[] { 2632, 2130, 2613, 3042, 1401, 2223, 2130, 1339, 836, 2488, 2732, 1402, 1431, 1193, 554, 2511 },
                191,
                new[]
                {
                    new Run(100, 114, new[] { 2, 4, 7, 10, 13 }),
                    new Run(115, 116, new[] { 2, 4, 7, 10, 14 }),
                    new Run(117, 121, new[] { 2, 5, 9, 12 }),
                    new Run(122, 146, new[] { 3, 6, 10, 14 }),
                    new Run(147, 149, new[] { 3, 7, 11 }),
                    new Run(150, 170, new[] { 3, 7, 12 }),
                    new Run(171, 171, new[] { 3, 8, 13 }),
                    new Run(172, 177, new[] { 4, 9, 14 }),
                    new Run(178, 196, new[] { 4, 10 }),
                    new Run(197, 198, new[] { 5, 10 }),
                    new Run(199, 223, new[] { 5, 11 }),
                    new Run(224, 234, new[] { 5, 12 }),
                    new Run(235, 270, new[] { 6, 14 }),
                    new Run(271, 294, new[] { 7 }),
                    new Run(295, 310, new[] { 8 }),
                    new Run(311, 320, new[] { 9 }),
                }),
            new Paragraph(
                "TicketPrompt",
                "800 18px",
                "Type the tester code from your invitation.",
                new[] { 2853, 1882, 3427, 2880, 2675, 2564, 5801 },
                217,
                new[]
                {
                    new Run(100, 101, new[] { 2, 3, 5, 6 }),
                    new Run(102, 134, new[] { 2, 4, 6 }),
                    new Run(135, 182, new[] { 3, 6 }),
                    new Run(183, 227, new[] { 4 }),
                    new Run(228, 320, new[] { 5 }),
                }),
            new Paragraph(
                "FailBody",
                "600 15px",
                "Three of one colour leave the bays together.",
                new[] { 2570, 870, 1674, 2805, 2361, 1402, 2130, 3913 },
                191,
                new[]
                {
                    new Run(100, 108, new[] { 3, 5, 7 }),
                    new Run(109, 132, new[] { 3, 6 }),
                    new Run(133, 162, new[] { 4, 7 }),
                    new Run(163, 172, new[] { 4 }),
                    new Run(173, 197, new[] { 5 }),
                    new Run(198, 297, new[] { 6 }),
                    new Run(298, 320, System.Array.Empty<int>()),
                }),
            new Paragraph(
                "SheetTitle",
                "900 18px",
                "Mark the colours it could be.",
                new[] { 3145, 2049, 4658, 880, 3442, 1921 },
                206,
                new[]
                {
                    new Run(100, 160, new[] { 2, 4 }),
                    new Run(161, 177, new[] { 3 }),
                    new Run(178, 267, new[] { 4 }),
                    new Run(268, 320, System.Array.Empty<int>()),
                }),
            new Paragraph(
                "WrongCode",
                "700 14px",
                "That is not a tester code. Check it and try again.",
                new[] { 1940, 738, 1396, 520, 2481, 2406, 2720, 547, 1604, 1138, 2638 },
                175,
                new[]
                {
                    new Run(100, 102, new[] { 4, 6, 9 }),
                    new Run(103, 121, new[] { 4, 6, 10 }),
                    new Run(122, 161, new[] { 5, 9 }),
                    new Run(162, 207, new[] { 6 }),
                    new Run(208, 218, new[] { 7 }),
                    new Run(219, 246, new[] { 8 }),
                    new Run(247, 310, new[] { 9 }),
                    new Run(311, 320, System.Array.Empty<int>()),
                }),
            new Paragraph(
                "AllPlayed",
                "800 16px",
                "You have played every level. Thank you for testing!",
                new[] { 1936, 2497, 3445, 2861, 2772, 3211, 1884, 1403, 3923 },
                193,
                new[]
                {
                    new Run(100, 101, new[] { 2, 3, 5, 7 }),
                    new Run(102, 118, new[] { 2, 4, 6, 8 }),
                    new Run(119, 128, new[] { 2, 4, 6 }),
                    new Run(129, 129, new[] { 2, 4, 7 }),
                    new Run(130, 144, new[] { 3, 5, 8 }),
                    new Run(145, 176, new[] { 3, 6 }),
                    new Run(177, 183, new[] { 4, 8 }),
                    new Run(184, 218, new[] { 3, 7 }),
                    new Run(219, 223, new[] { 4 }),
                    new Run(224, 276, new[] { 5 }),
                    new Run(277, 308, new[] { 6 }),
                    new Run(309, 320, new[] { 7 }),
                }),
        };

        /// <summary>A paragraph as Chrome measured it: its words' widths and the space's, and how it breaks at each width.</summary>
        internal sealed class Paragraph
        {
            public Paragraph(string name, string font, string text, int[] words, int space, Run[] runs)
            {
                Name = name;
                Font = font;
                Text = text;
                Words = words;
                Space = space;
                Runs = runs;
            }

            public string Name { get; }

            /// <summary>The weight and size of the font, as the prototype writes them.</summary>
            public string Font { get; }

            public string Text { get; }

            public int[] Words { get; }

            public int Space { get; }

            public Run[] Runs { get; }
        }

        /// <summary>The widths, in whole units, from <see cref="From"/> to <see cref="To"/>, at which the paragraph breaks alike.</summary>
        internal sealed class Run
        {
            public Run(int from, int to, int[] breaks)
            {
                From = from;
                To = to;
                Breaks = breaks;
            }

            public int From { get; }

            public int To { get; }

            public int[] Breaks { get; }
        }
    }
}
