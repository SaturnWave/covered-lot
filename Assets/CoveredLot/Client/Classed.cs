using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Languages;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// Makes the plain elements the screens are built of, each with its USS class (StyleNames), so the look stays in
    /// CoveredLot.uss and the code only names classes; and keeps a row of like elements at the length a picture asks for.
    /// </summary>
    internal static class Classed
    {
        /// <summary>An element with the class, which takes pointer events unless it is told otherwise.</summary>
        public static VisualElement Element(string className, PickingMode picking = PickingMode.Position)
        {
            var element = new VisualElement { pickingMode = picking };
            element.AddToClassList(className);
            return element;
        }

        /// <summary>An element with the class that holds this content and takes no pointer events itself.</summary>
        public static VisualElement Box(string className, params VisualElement[] content)
        {
            VisualElement box = Element(className, PickingMode.Ignore);
            foreach (VisualElement element in content)
            {
                box.Add(element);
            }

            return box;
        }

        /// <summary>An element over the whole of its parent that shows nothing and takes every press while it is there; it is hidden at first.</summary>
        public static VisualElement Curtain()
        {
            var curtain = new VisualElement { pickingMode = PickingMode.Position };
            curtain.style.position = Position.Absolute;
            curtain.style.left = 0;
            curtain.style.top = 0;
            curtain.style.right = 0;
            curtain.style.bottom = 0;
            curtain.style.display = DisplayStyle.None;
            return curtain;
        }

        /// <summary>
        /// An empty label with the class; the screens set its text from Copy or a picture. In any language but English, for whose
        /// words the screens are drawn, it draws words smaller that are longer than its box (<see cref="TranslatedLabel"/>).
        /// </summary>
        public static Label Label(string className, PickingMode picking = PickingMode.Position)
        {
            Label label = Label(picking);
            label.AddToClassList(className);
            return label;
        }

        /// <summary>The same without a class, for words whose whole look comes from what they stand in.</summary>
        public static Label Label(PickingMode picking)
        {
            Label label = Copy.Language == Language.English ? new Label() : new TranslatedLabel();
            label.pickingMode = picking;
            return label;
        }

        /// <summary>Lets a press on the element, which is no plate, open what it tells of: a ticket, a stub or a row of paper.</summary>
        public static void OpenByAPress(VisualElement element, Action opened)
        {
            element.pickingMode = PickingMode.Position;
            element.AddManipulator(new Clickable(() =>
            {
                TellOfAPress(element);
                opened();
            }));
        }

        /// <summary>Tells that this element was pressed, before what the press does, which may take the element off the screen.</summary>
        public static void TellOfAPress(VisualElement pressed) => pressed.GetFirstAncestorOfType<IHearsPresses>()?.Pressed();

        /// <summary>
        /// Makes the list, and the container after the children it already holds, have exactly this many elements: new
        /// ones are made at the end, and the last ones are dropped.
        /// </summary>
        public static void Resize<T>(List<T> elements, VisualElement container, int count, Func<T> make)
            where T : VisualElement
        {
            while (elements.Count < count)
            {
                T made = make();
                elements.Add(made);
                container.Add(made);
            }

            while (elements.Count > count)
            {
                T last = elements[elements.Count - 1];
                elements.RemoveAt(elements.Count - 1);
                last.RemoveFromHierarchy();
            }
        }
    }
}
