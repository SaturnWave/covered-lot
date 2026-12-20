using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The plate in the middle of the play screen's top bar (Covered Lot v2): a listed level's number under the small word
    /// "LEVEL", the owner's Example by its name alone, as it has no number, or the Daily Lot's day after its name (Q199).
    /// Closed; only the HUD's picture makes plates.
    /// </summary>
    public abstract class LevelPlate
    {
        private LevelPlate()
        {
        }

        /// <summary>A listed level: "LEVEL" over "12".</summary>
        public sealed class Numbered : LevelPlate
        {
            internal Numbered(LevelNumber number)
            {
                Kicker = Copy.PlateKicker;
                Number = Copy.LevelNumberText(number);
            }

            public string Kicker { get; }

            public string Number { get; }
        }

        /// <summary>The Example: its name, in capitals.</summary>
        public sealed class Named : LevelPlate
        {
            internal Named(string name) => Name = name;

            public string Name { get; }
        }

        /// <summary>The Daily Lot: "DAILY LOT" before "THU 17".</summary>
        public sealed class Dated : LevelPlate
        {
            internal Dated(CalendarDate date) => Day = Copy.PlateDay(date);

            public string Kicker { get; } = Copy.DailyTitle;

            public string Day { get; }
        }

        internal static LevelPlate Of(EntryTitle title) => title switch
        {
            EntryTitle.Numbered numbered => new Numbered(numbered.Number),
            EntryTitle.Example => new Named(Copy.Caps(Copy.TitleOf(title))),
            EntryTitle.Daily daily => new Dated(CalendarDate.Of(daily.Day)),
            _ => throw new ArgumentOutOfRangeException(nameof(title), "The plate has no look for this kind of entry title."),
        };
    }
}
