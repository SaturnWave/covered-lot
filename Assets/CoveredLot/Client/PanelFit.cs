using CoveredLot.Core.Layout;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>Gives a panel the units that the screens have in its window (<see cref="PanelScale"/>).</summary>
    internal static class PanelFit
    {
        /// <param name="panel">A panel made for this run: the project's own would keep the change in the editor.</param>
        public static void To(PanelSettings panel, PanelScale scale)
        {
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = (float)scale.Pixels / scale.Units;
        }
    }
}
