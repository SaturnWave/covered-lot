using System;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The card of a ground that the Daily Lot has just given the player (Q103, docs/design-q198/pick/reward.html): the ticket
    /// with a hole for every day solved, where there is the room, and the board that hangs from it, with the ground's name, a
    /// lot on it, and the gold that comes with it.
    /// </summary>
    public sealed class PrizePicture
    {
        private PrizePicture(AppScreen.DailyPrize screen)
        {
            Days = screen.Reward.DaysSolved;
            Total = Copy.DailyNumber(Days);
            Skin = screen.Reward.Ground;
            Name = Copy.NameOf(Skin);
            Gold = Copy.GoldGiven(screen.Reward.Gold);
            Keep = Copy.KeepSkin(screen.InUse);
        }

        public string Head { get; } = Copy.DailyTitle;

        /// <summary>How many days the player has solved: the holes in the ticket.</summary>
        public int Days { get; }

        /// <summary>"30", before <see cref="TotalWords"/>.</summary>
        public string Total { get; }

        /// <summary>"DAYS" over "SOLVED".</summary>
        public ReadOnlyArray<string> TotalWords { get; } = ReadOnlyArray.Of(Copy.DailyDaysSolvedTop, Copy.DailyDaysSolvedBottom);

        /// <summary>"DAYS SOLVED"</summary>
        public string TotalWordsInOneLine => Copy.InOneLine(TotalWords);

        public LotSkin Skin { get; }

        /// <summary>"TIMBER"</summary>
        public string Name { get; }

        /// <summary>"+300 GOLD"</summary>
        public string Gold { get; }

        public string Theirs { get; } = Copy.GroundIsTheirs;

        public string Use { get; } = Copy.UseGround;

        /// <summary>"KEEP CONCRETE": the skin in use stays.</summary>
        public string Keep { get; }

        /// <summary>The coins beside the gold's tag, as the design piles them: a larger prize has more and higher stacks, and a tablet held sideways the room for more still.</summary>
        public ReadOnlyArray<int> StacksOn(TicketForm form) => Skin switch
        {
            LotSkin.Cobble => ReadOnlyArray.Of(4),
            LotSkin.Timber => ReadOnlyArray.Of(6, 4),
            LotSkin.Marble => form == TicketForm.Wide ? ReadOnlyArray.Of(9, 7, 5) : ReadOnlyArray.Of(8, 6, 4),
            LotSkin.Brass => form == TicketForm.Wide ? ReadOnlyArray.Of(13, 11, 8, 6) : ReadOnlyArray.Of(10, 8, 6),
            _ => throw new ArgumentOutOfRangeException(nameof(form), Skin, "The Daily Lot gives no such ground."),
        };

        public static PrizePicture Of(AppScreen.DailyPrize screen) => new(screen);
    }
}
