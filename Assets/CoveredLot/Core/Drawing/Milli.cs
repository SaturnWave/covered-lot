namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// A coordinate or a length of an outline in thousandths of a unit, so that Core, which holds no floating point, can
    /// read the design's path data exactly: 9.09 is 9090. The Client turns it into its own floating-point units.
    /// </summary>
    public readonly struct Milli
    {
        public Milli(int thousandths) => Thousandths = thousandths;

        public int Thousandths { get; }

        public static Milli operator +(Milli left, Milli right) => new(left.Thousandths + right.Thousandths);
    }
}
