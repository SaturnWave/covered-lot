using System;
using CoveredLot.Core.Lives;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The card over the home screen for a player who asked for a level while they held no life (Q102, Q104;
    /// docs/design-q198/pick/home.html, "nolives", "noad" and "lifeback"): a slip with one giant figure, the strip of the
    /// player's lives lying across it, what a life is for, and its plates. When a life comes back while it is open, only its
    /// words and its plates change.
    /// </summary>
    public sealed class LivesCardPicture
    {
        /// <summary>The first figure of two digits, which leaves its unit less of the line.</summary>
        private const int TwoDigits = 10;

        private static readonly SlipPlate Back = new(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back));

        private LivesCardPicture(string heading, int figure, string unit, int held, ReadOnlyArray<ReadOnlyArray<string>> sentences, params SlipPlate[] plates)
        {
            Heading = heading;
            Figure = Copy.LivesNumber(figure);
            HasOneDigit = figure < TwoDigits;
            Unit = unit;
            Held = held;
            Sentences = sentences;
            Plates = ReadOnlyArray.CopyOf(plates);
        }

        /// <summary>The red line at the top: "NEXT LIFE IN".</summary>
        public string Heading { get; }

        /// <summary>The giant figure: the minutes to the next life, or the lives held.</summary>
        public string Figure { get; }

        /// <summary>Whether that is one digit, beside which its unit is printed large.</summary>
        public bool HasOneDigit { get; }

        /// <summary>What the figure counts: "MIN", "LIFE" or "LIVES".</summary>
        public string Unit { get; }

        /// <summary>How many tickets of the strip, of <see cref="LifeCounter.Most"/>, are the player's; with none, the first is the one to come.</summary>
        public int Held { get; }

        /// <summary>The sentences under the strip, each in the parts that a large window prints as its lines: "One comes back" "every 30 minutes."</summary>
        public ReadOnlyArray<ReadOnlyArray<string>> Sentences { get; }

        /// <summary>The plates, the main one first.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; }

        public static LivesCardPicture Of(LivesCard card) => card switch
        {
            LivesCard.NoneHeld none => new LivesCardPicture(
                Copy.NextLifeIn,
                none.MinutesToNext,
                Copy.MinutesUnit,
                held: 0,
                ReadOnlyArray.Of(ReadOnlyArray.Of(Copy.OneComesBack, Copy.EverySoManyMinutes), ReadOnlyArray.Of(Copy.NeedNoLifeStart, Copy.NeedNoLifeEnd)),
                WaysOn(none.OffersAnAd)),
            LivesCard.SomeHeld some => new LivesCardPicture(
                Copy.LivesYouHave,
                some.Held,
                some.Held == 1 ? Copy.LifeUnit : Copy.LivesUnit,
                some.Held,
                ReadOnlyArray.Of(ReadOnlyArray.Of(Copy.WhatTakesALife)),
                new SlipPlate(SlipAct.PlayTheLevel, SlipPlateLook.Main, Copy.Caps(Copy.Play), Drawing.Icon.Play, Copy.PlayLine(some.Level)),
                Back),
            _ => throw new ArgumentOutOfRangeException(nameof(card), "There is no picture for this card."),
        };

        /// <summary>The parts of a sentence in one piece, for a narrow window, which prints each sentence on one line.</summary>
        public static string Whole(ReadOnlyArray<string> sentence) => Copy.InOneLine(sentence);

        /// <summary>What a player without a life can do: watch an ad, when one may be offered, or play the day's lot, which then is the main plate.</summary>
        private static SlipPlate[] WaysOn(bool offersAnAd) => offersAnAd
            ? new[] { new SlipPlate(SlipAct.WatchForALife, SlipPlateLook.Main, Copy.WatchForALife), DailyLot(SlipPlateLook.Plain), Back }
            : new[] { DailyLot(SlipPlateLook.Main), Back };

        private static SlipPlate DailyLot(SlipPlateLook look) => new(SlipAct.GoToTheDailyLot, look, Copy.DailyTitle);
    }
}
