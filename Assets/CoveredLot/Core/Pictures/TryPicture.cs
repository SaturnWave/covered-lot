using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>What a try in a duel came to, as its half of a ticket prints it. Closed set.</summary>
    public abstract class TryPicture
    {
        private TryPicture()
        {
        }

        /// <summary>Its two words in one line, as the plate over a replay has them: "4 BAYS", "NOT SOLVED".</summary>
        internal abstract string InOneLine { get; }

        /// <summary>It solved the lot: the most bays in use at once, "4" "BAYS".</summary>
        public sealed class Bays : TryPicture
        {
            internal Bays(int bays)
            {
                Figure = Copy.DuelNumber(bays);
                Word = Copy.BaysWord(bays);
            }

            public string Figure { get; }

            public string Word { get; }

            internal override string InOneLine => Copy.InOneLine(ReadOnlyArray.Of(Figure, Word));
        }

        /// <summary>It did not, or was never sent: two words, one under the other, where the number would stand.</summary>
        public sealed class Words : TryPicture
        {
            internal Words(ReadOnlyArray<string> words, bool isLong = false)
            {
                Top = words[0];
                Bottom = words[1];
                IsLong = isLong;
            }

            /// <summary>"NOT"</summary>
            public string Top { get; }

            /// <summary>"SOLVED", or "SENT"</summary>
            public string Bottom { get; }

            /// <summary>Whether they are printed smaller where a number would fill its place, as "SOLVED" is too long for it at the size of "SENT".</summary>
            public bool IsLong { get; }

            internal override string InOneLine => Copy.InOneLine(ReadOnlyArray.Of(Top, Bottom));
        }

        internal static TryPicture Of(DuelPlay play) => play switch
        {
            DuelPlay.Counted counted => Of(counted.Result),
            DuelPlay.Unsent => new Words(Copy.TryNotSentLines),
            _ => throw new ArgumentOutOfRangeException(nameof(play), "There is no picture for this kind of play."),
        };

        internal static TryPicture Of(DailyResult result) => result.End == DailyEnd.Won ? new Bays(result.Peak.Bays.Value) : new Words(Copy.TryNotSolvedLines, isLong: true);

        /// <summary>"PAR 3" of the lot the plays were made on; None when neither was sent.</summary>
        internal static Option<string> ParOf(params DuelPlay[] plays)
        {
            foreach (DuelPlay play in plays)
            {
                if (play is DuelPlay.Counted counted)
                {
                    return Option.Some(Copy.DailyParFlag(counted.Result.Par.Bays.Value));
                }
            }

            return Option.None<string>();
        }
    }
}
