using CoveredLot.Core.Daily;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;

namespace CoveredLot.Core.Pictures
{
    /// <summary>What the stub on a ground's page says of the days that give it. Closed set.</summary>
    public abstract class GroundStubPicture
    {
        private GroundStubPicture(DailyReward reward)
        {
            Days = reward.DaysSolved;
            Reach = Copy.GroundAtSolved(reward);
        }

        /// <summary>How many days solved give the ground.</summary>
        public int Days { get; }

        /// <summary>"AT 30 DAYS SOLVED"</summary>
        public string Reach { get; }

        internal static GroundStubPicture Of(AppScreen.GroundInShop screen) => screen.Hold == SkinHold.ForDays
            ? new StillToCome(screen.Reward, screen.DaysSolved)
            : new Earned(screen.Reward);

        /// <summary>A hole for every day the player has solved, and the place of one for each still to come.</summary>
        public sealed class StillToCome : GroundStubPicture
        {
            internal StillToCome(DailyReward reward, int solved)
                : base(reward)
            {
                Solved = solved;
                Have = Copy.DaysYouHave(solved);
                ToGo = Copy.MoreToGo(reward.DaysSolved - solved);
            }

            public int Solved { get; }

            /// <summary>"You have 23."</summary>
            public string Have { get; }

            /// <summary>"7 more to go."</summary>
            public string ToGo { get; }
        }

        /// <summary>The ground is the player's: the stub is stamped, and has a hole for every day where it has the room.</summary>
        public sealed class Earned : GroundStubPicture
        {
            internal Earned(DailyReward reward)
                : base(reward)
            {
            }

            /// <summary>"EARNED", over <see cref="GroundStubPicture.Reach"/>.</summary>
            public string Stamp { get; } = Copy.GroundEarned;
        }
    }

    /// <summary>
    /// A ground of the Daily Lot looked at in the shop (docs/design-q198/pick/shop.html, "ground" and "earned"): the whole yard
    /// laid with it, a lot half emptied on it, its name, and the stub that counts the days.
    /// </summary>
    public sealed class GroundPicture
    {
        private GroundPicture(AppScreen.GroundInShop screen)
        {
            Gold = Copy.GoldFigure(screen.Page.Gold);
            Skin = screen.Reward.Ground;
            Name = Copy.NameOf(Skin);
            Stub = GroundStubPicture.Of(screen);
            Hold = screen.Hold;
        }

        public string Title { get; } = Copy.ShopHeading;

        /// <summary>"1,250", in the bar.</summary>
        public string Gold { get; }

        public LotSkin Skin { get; }

        /// <summary>"TIMBER"</summary>
        public string Name { get; }

        public GroundStubPicture Stub { get; }

        /// <summary>
        /// Which of the three stands under the yard: the plate that leads to the Daily Lot while the ground takes more days,
        /// the plate that puts it in use, or the flat tile once it is.
        /// </summary>
        public SkinHold Hold { get; }

        public string DailyLot { get; } = Copy.DailyTitle;

        public string Use { get; } = Copy.UseGround;

        public string InUse { get; } = Copy.SkinInUse;

        public string SkinsRule { get; } = Copy.SkinsRule;

        public static GroundPicture Of(AppScreen.GroundInShop screen) => new(screen);
    }
}
