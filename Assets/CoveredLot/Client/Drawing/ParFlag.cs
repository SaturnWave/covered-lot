using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// PAR's mark at the bays of the play screen, as the prototype draws it: a red pole down through the rail between two wells,
    /// and from its top, over the rail, a flag with a notched tail.
    /// </summary>
    internal static class ParFlag
    {
        /// <summary>How far over the rail the pole and the flag begin.</summary>
        public const float Rise = 13f;

        /// <summary>From the pole's middle to each of its sides.</summary>
        public const float HalfPole = 1.5f;

        /// <summary>From the pole's middle to the two points of the tail, and to the notch between them.</summary>
        private const float Reach = 34f;
        private const float Notch = 29f;

        /// <summary>How far down into the rail the flag hangs, and how high over the rail its notch is.</summary>
        private const float IntoTheRail = 2f;
        private const float NotchOverTheRail = 5.5f;

        /// <param name="pole">The pole's middle.</param>
        /// <param name="rail">The rail's top as laid out.</param>
        public static void Draw(MeshGenerationContext context, float pole, Rect rail, Color colour)
        {
            float top = rail.yMin - Rise;
            Shapes.FillRect(context.painter2D, pole - HalfPole, top, 2f * HalfPole, rail.height + Rise, colour);
            var flag = new[]
            {
                new Vector2(pole + HalfPole, top), new Vector2(pole + Reach, top), new Vector2(pole + Notch, rail.yMin - NotchOverTheRail),
                new Vector2(pole + Reach, rail.yMin + IntoTheRail), new Vector2(pole + HalfPole, rail.yMin + IntoTheRail),
            };
            Shapes.FillPolygon(context, flag, flag.Length, Vector2.zero, colour);
        }

        /// <summary>The tail's outline over a rail with this upper edge, from the flag's top down to the rail.</summary>
        public static Vector2[] TailOver(float pole, float rail)
        {
            float backOut = (Reach - Notch) * NotchOverTheRail / (NotchOverTheRail + IntoTheRail);

            return new[]
            {
                new Vector2(pole + Reach, rail - Rise), new Vector2(pole + Notch, rail - NotchOverTheRail), new Vector2(pole + Notch + backOut, rail),
            };
        }
    }
}
