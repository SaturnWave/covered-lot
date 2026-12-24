using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The print on a level's cell: the level's number, which the design sets for two figures. The campaign's numbers go on to four,
    /// and the sheet prints one that its cell would be too narrow for smaller.
    /// </summary>
    internal sealed class CellNumber : Label
    {
        public CellNumber()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList(StyleNames.CellNumber);
        }

        public void Show(string number)
        {
            text = number;
            EnableInClassList(StyleNames.CellNumberOfThree, number.Length == 3);
            EnableInClassList(StyleNames.CellNumberOfFour, number.Length >= 4);
        }
    }
}
