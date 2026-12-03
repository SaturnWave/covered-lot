using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The drawing kit's contracts (the review before the design's merge, findings 16 and 19): the ink names each colour a
    /// sheet lacks and stays unresolved, so drawing nothing, until none is missing, which the screen host logs; and a path's
    /// arc is drawn only when it is circular and unturned, as every icon's is, where any other throws, as a command the
    /// painter cannot draw does.
    /// </summary>
    [HostileCulture]
    public sealed class DrawingTests
    {
        [Test]
        public void The_ink_names_each_colour_the_sheet_lacks_and_stays_unresolved_until_none_is_missing()
        {
            var ink = new Ink();

            IReadOnlyList<string> lacking = ink.Resolve(new SheetLacking("--cl-slab-top", "--cl-blue-side"));
            bool resolvedWhileLacking = ink.IsResolved;
            IReadOnlyList<string> none = ink.Resolve(new SheetLacking());

            Assert.That(lacking, Is.EquivalentTo(new[] { "--cl-slab-top", "--cl-blue-side" }), "the colours the ink names as lacking");
            Assert.That(resolvedWhileLacking, Is.False, "whether the ink is resolved while the sheet lacks two colours");
            Assert.That(none, Is.Empty, "the colours lacking from a sheet that has every one");
            Assert.That(ink.IsResolved, Is.True, "whether the ink is resolved once none is lacking");
        }

        [Test]
        public void A_path_s_arc_is_drawn_only_when_it_is_circular_and_unturned()
        {
            using var painter = new Painter2D();
            painter.BeginPath();

            Assert.DoesNotThrow(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 4 0 0 1 8 0"), Vector2.zero, 1f), "a circular arc");
            Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 2 0 0 1 8 0"), Vector2.zero, 1f), "an arc whose radii differ");
            Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 4 30 0 1 8 0"), Vector2.zero, 1f), "an arc turned by 30 degrees");
        }

        /// <summary>A sheet that gives every colour property, white, but those named, and nothing of any other kind.</summary>
        private sealed class SheetLacking : ICustomStyle
        {
            private readonly HashSet<string> _lacking;

            public SheetLacking(params string[] lacking) => _lacking = new HashSet<string>(lacking, StringComparer.Ordinal);

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Color> property, out Color value)
            {
                value = Color.white;
                return !_lacking.Contains(property.name);
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<float> property, out float value)
            {
                value = 0f;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<int> property, out int value)
            {
                value = 0;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<bool> property, out bool value)
            {
                value = false;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<string> property, out string value)
            {
                value = string.Empty;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Texture2D> property, out Texture2D value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Sprite> property, out Sprite value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<VectorImage> property, out VectorImage value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue<T>(CustomStyleProperty<T> property, out T value)
            {
                value = default!;
                return false;
            }
        }
    }
}
