using CoveredLot.Client;
using CoveredLot.Core.Layout;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>The units a panel gets for its window (<see cref="PanelFit"/>).</summary>
    [HostileCulture]
    public sealed class PanelFitTests
    {
        [Test]
        public void A_panel_draws_its_units_as_large_as_its_window_calls_for()
        {
            var window = new PixelSize(new HorizontalPixels(2048), new VerticalPixels(1536));
            PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
            try
            {
                PanelFit.To(panel, PanelScale.For(window, new PixelRect(new HorizontalPixels(0), new VerticalPixels(0), window)));

                Assert.That(panel.scaleMode, Is.EqualTo(PanelScaleMode.ConstantPixelSize), "how the panel is scaled");
                Assert.That(panel.scale, Is.EqualTo(1.6f).Within(1e-5f), "the pixels of a unit: 2048 of them for 1280 units");
            }
            finally
            {
                Object.DestroyImmediate(panel);
            }
        }
    }
}
