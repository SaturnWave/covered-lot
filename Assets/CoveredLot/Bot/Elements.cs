using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// What a screen shows, as the bot reads it: an element is shown when its resolved display, and that of every element
    /// above it, is not None, and it is visible. The resolved style is the one the panel's last update worked out, so the
    /// bot reads after the screens are still and the panel has updated. Lists are in the order of the element tree.
    /// </summary>
    internal static class Elements
    {
        public static bool IsShown(VisualElement element)
        {
            if (element.resolvedStyle.visibility != Visibility.Visible)
            {
                return false;
            }

            for (VisualElement? each = element; each is not null; each = each.parent)
            {
                if (each.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The shown elements with the USS class under the root, the root included.</summary>
        public static List<VisualElement> ShownWithClass(VisualElement root, string className)
        {
            var shown = new List<VisualElement>();
            foreach (VisualElement element in root.Query(className: className).ToList())
            {
                if (IsShown(element))
                {
                    shown.Add(element);
                }
            }

            return shown;
        }

        /// <summary>
        /// The words an element shows: each paragraph's text, and each label's outside a paragraph, which holds its lines in
        /// labels of its own, joined by spaces in the tree's order.
        /// </summary>
        public static string WordsOf(VisualElement element)
        {
            var words = new List<string>();
            Collect(element, words);
            return string.Join(" ", words);
        }

        /// <summary>Whether a press at the element's centre reaches it: the panel picks it there, or an element inside it.</summary>
        public static bool TakesAPressAtItsCentre(VisualElement element, IPanel panel) =>
            PickedAtTheCentreOf(element, panel) is { } picked && (picked == element || element.Contains(picked));

        /// <summary>The element a press at the element's centre would reach; null when it reaches none.</summary>
        public static VisualElement? PickedAtTheCentreOf(VisualElement element, IPanel panel) => panel.Pick(element.worldBound.center);

        private static void Collect(VisualElement element, List<string> words)
        {
            switch (element)
            {
                case Paragraph paragraph:
                    words.Add(paragraph.Text);
                    return;
                case Label label:
                    words.Add(label.text);
                    return;
            }

            foreach (VisualElement child in element.Children())
            {
                Collect(child, words);
            }
        }
    }
}
