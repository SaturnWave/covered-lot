using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>Tells the sheet, by an element's classes, the size the paper inside it is printed in.</summary>
    internal static class PaperSize
    {
        /// <summary>Gives the element the class of this form of the tickets, taking any other's off, and the one the two open forms share.</summary>
        public static void SetOn(VisualElement element, TicketForm form)
        {
            string shown = StyleNames.Of(form);
            foreach (string name in StyleNames.Papers)
            {
                element.EnableInClassList(name, name == shown);
            }

            element.EnableInClassList(StyleNames.PaperLarge, form is TicketForm.Square or TicketForm.Wide);
        }
    }
}
