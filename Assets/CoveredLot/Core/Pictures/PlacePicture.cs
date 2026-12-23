using CoveredLot.Core.Online;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A player's place in their league group, large: "14", its ending "TH" and the group's size, "OF 30".</summary>
    public sealed class PlacePicture
    {
        internal PlacePicture(LeaguePlace place, int size)
        {
            Number = Copy.LeagueNumber(place.Value);
            End = Copy.OrdinalEnd(place);
            Of = Copy.OutOf(size);
        }

        /// <summary>"14"</summary>
        public string Number { get; }

        /// <summary>"TH"</summary>
        public string End { get; }

        /// <summary>"14TH"</summary>
        public string Whole => Number + End;

        /// <summary>"OF 30"</summary>
        public string Of { get; }
    }
}
