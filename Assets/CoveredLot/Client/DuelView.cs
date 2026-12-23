using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;

namespace CoveredLot.Client
{
    /// <summary>A page of the duels (Q191 to Q197, Q199), whose way back leaves it and whose slips ask the duels' server once more.</summary>
    /// <typeparam name="TScreen">The kind of screen the page shows.</typeparam>
    public abstract class DuelView<TScreen> : ScreenPage<TScreen>
        where TScreen : AppScreen
    {
        /// <param name="navigator">The game's screen flow.</param>
        /// <param name="ink">The design's colours.</param>
        /// <param name="screenChanged">Tells the screens that a press may have changed the navigator's screen.</param>
        /// <param name="className">The page's own class, under which the sheet lays it out.</param>
        /// <param name="light">Where the light on the ground falls (<see cref="PaperPage"/>).</param>
        protected DuelView(Navigator navigator, Ink ink, Action screenChanged, string className, Drawing.Light light = Drawing.Light.High)
            : base(navigator, ink, screenChanged, navigator.LeaveDuels, className, light)
        {
        }

        /// <summary>
        /// Asks the server once more, goes to a friend's code, or puts the slip away. A page whose slip has other plates, or
        /// means another thing by these, does that itself.
        /// </summary>
        protected override void Press(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Navigator.StartDuel();
                    break;
                case SlipAct.EnterCode:
                    Navigator.EnterFriendCode();
                    break;
                case SlipAct.Back:
                    Navigator.CloseDuelNotice();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The page's slip has no such plate.");
            }
        }
    }
}
