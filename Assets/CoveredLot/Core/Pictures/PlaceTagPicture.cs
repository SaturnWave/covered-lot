using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The tag of a league band, which a player wins with their place and which stands beside their name through the next
    /// period (Q186, Q189, Q199): "1ST", "2ND", "3RD", "TOP 10", "TOP 20", and the last band's, "TOP 30" of a week and
    /// "TOP 100" of a month. Each band's is cut from its own material, which the Client draws.
    /// </summary>
    public sealed class PlaceTagPicture
    {
        private static readonly ReadOnlyArray<LeagueBand> Bands = ReadOnlyArray.Of(
            LeagueBand.First,
            LeagueBand.Second,
            LeagueBand.Third,
            LeagueBand.FourthToTenth,
            LeagueBand.EleventhToTwentieth,
            LeagueBand.TwentyFirstOn);

        private PlaceTagPicture(LeagueBand band, LeagueKind kind)
        {
            Band = band;
            (Start, End, Text) = PrintOf(band, kind);
        }

        public LeagueBand Band { get; }

        /// <summary>The whole print on one line: "TOP 20".</summary>
        public string Text { get; }

        /// <summary>The first part of the print of a tag hung large: "TOP" over its number, or a place's "1" before its ending.</summary>
        public string Start { get; }

        /// <summary>The second part: "20", or "ST".</summary>
        public string End { get; }

        internal static PlaceTagPicture Of(LeagueBand band, LeagueKind kind) => new(band, kind);

        /// <summary>The tag beside a player's name in a table of the kind; None for a player with no place in the period before.</summary>
        internal static Option<PlaceTagPicture> Of(Option<LeagueBand> band, LeagueKind kind) =>
            band.TryGet(out LeagueBand won) ? Option.Some(Of(won, kind)) : Option.None<PlaceTagPicture>();

        /// <summary>The tags a period of the kind can win, from the 1st place's on.</summary>
        internal static ReadOnlyArray<PlaceTagPicture> AllOf(LeagueKind kind)
        {
            var all = new List<PlaceTagPicture>(Bands.Count);
            foreach (LeagueBand band in Bands)
            {
                all.Add(Of(band, kind));
            }

            return ReadOnlyArray.CopyOf(all);
        }

        private static (string Start, string End, string Text) PrintOf(LeagueBand band, LeagueKind kind)
        {
            switch (band)
            {
                case LeagueBand.First:
                case LeagueBand.Second:
                case LeagueBand.Third:
                    var place = new LeaguePlace(band == LeagueBand.First ? 1 : band == LeagueBand.Second ? 2 : 3);
                    string number = Copy.LeagueNumber(place.Value);
                    string end = Copy.OrdinalEnd(place);
                    return (number, end, number + end);
                case LeagueBand.FourthToTenth:
                case LeagueBand.EleventhToTwentieth:
                case LeagueBand.TwentyFirstOn:
                    (string top, string to) = Copy.TopBand(band, kind);
                    return (top, to, Copy.InOneLine(ReadOnlyArray.Of(top, to)));
                default:
                    throw new ArgumentOutOfRangeException(nameof(band), band, "This band has no tag.");
            }
        }
    }
}
