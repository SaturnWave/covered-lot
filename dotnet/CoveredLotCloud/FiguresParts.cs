using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A day's figures as read (Q185): its <see cref="FiguresPartNumber.Count"/> parts, each with the write lock it was read
    /// with. A month's parts are kept in one Private custom item, <c>test-daily-figures-2026-12</c>, one key for each day
    /// and part, <c>2026-12-18_0</c> to <c>2026-12-18_7</c>: 248 keys at most, far below Cloud Save's 2,000 to a custom item,
    /// and a day's eight keys come back in one read, whose page holds 20. tools/daily-pool.sh writes each part of a day at
    /// zero with the day's board, so that every later write can carry the part's write lock.
    /// </summary>
    public sealed class FiguresParts
    {
        /// <summary>
        /// The start of the parts' custom ids, which the month's key ends. "test-" because only test players and bots play
        /// before the release (U30).
        /// </summary>
        public const string CustomIdStart = "test-daily-figures-";

        private const char PartMark = '_';

        private readonly IReadOnlyList<Stored<FiguresPart>> _parts;

        /// <summary>The day's parts as read, in the order of their numbers. Throws when there is not one for each number.</summary>
        public FiguresParts(IReadOnlyList<Stored<FiguresPart>> parts)
        {
            if (parts.Count != FiguresPartNumber.Count)
            {
                throw new ArgumentException("A day's figures are kept in eight parts.", nameof(parts));
            }

            _parts = parts;
        }

        /// <summary>The part as read, with its write lock.</summary>
        public Stored<FiguresPart> this[FiguresPartNumber part] => _parts[part.Value];

        /// <summary>The day's figures: the parts added up. Throws FormatException when they do not add up (<see cref="DailyFigures.Of"/>).</summary>
        public DailyFigures Figures => DailyFigures.Of(_parts.Select(part => part.Value));

        /// <summary>The part with one more counted attempt opened.</summary>
        public FiguresPart OpeningIn(FiguresPartNumber part) => this[part].Value.WithOneMoreOpened();

        /// <summary>
        /// The part with a counted attempt's result, whichever part holds the attempt's opening. Throws when every attempt the
        /// day's figures count as opened has ended: the module counts a result only for an attempt the figures counted as opened.
        /// </summary>
        public FiguresPart CountingIn(FiguresPartNumber part, DailyResult result) =>
            Figures.HasAnOpenAttempt
                ? this[part].Value.With(result)
                : throw new InvalidOperationException("A result is counted only for an opened attempt, and every opened attempt has ended.");

        /// <summary>The day's figures once the part holds the changed value in place of the one read.</summary>
        public DailyFigures FiguresWith(FiguresPartNumber part, FiguresPart changed) =>
            DailyFigures.Of(FiguresPartNumber.All.Select(number => number == part ? changed : this[number].Value));

        /// <summary>The custom item the day's parts are kept in: their month's.</summary>
        public static string CustomIdOf(DailyDay day) => CustomIdStart + day.MonthKey;

        /// <summary>The key of the day's part in its month's custom item.</summary>
        public static string KeyOf(DailyDay day, FiguresPartNumber part) => day.Key + PartMark + part.ToString();

        /// <summary>The keys of the day's parts, in the order of their numbers.</summary>
        public static List<string> KeysOf(DailyDay day) => FiguresPartNumber.All.Select(part => KeyOf(day, part)).ToList();

        /// <summary>The day and the part a key names, as <see cref="KeyOf"/> writes it; None for any other text.</summary>
        public static Option<(DailyDay Day, FiguresPartNumber Part)> ParseKey(string key)
        {
            string[] pieces = key.Split(PartMark);
            return pieces.Length == 2 && DailyDay.Parse(pieces[0]).TryGet(out DailyDay day) && FiguresPartNumber.Parse(pieces[1]).TryGet(out FiguresPartNumber part)
                ? Option.Some((day, part))
                : Option.None<(DailyDay, FiguresPartNumber)>();
        }
    }
}
