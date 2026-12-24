using System;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// A number from 0 to 1 for every place, which changes gently from one to the next and is the same every time
    /// (docs/design-q198/pick/grounds.js, "noise" and "layers"). What a stone's clouds and veins are bent by. A stone is read
    /// place by place, and most places lie in the same square as the one before: the numbers at its corners are kept.
    /// </summary>
    internal sealed class StoneNoise
    {
        private readonly int _seed;

        /// <summary>The square the last place lay in, and the numbers fixed at its corners.</summary>
        private int _column;
        private int _row;
        private double _upperLeft;
        private double _upperRight;
        private double _lowerLeft;
        private double _lowerRight;

        public StoneNoise(int seed)
        {
            _seed = seed;
            MoveTo(column: 0, row: 0);
        }

        /// <summary>Numbers fixed one apart, and eased between them.</summary>
        public double At(double x, double y)
        {
            int column = (int)Math.Floor(x);
            int row = (int)Math.Floor(y);
            if (column != _column || row != _row)
            {
                MoveTo(column, row);
            }

            double across = Eased(x - column);
            double top = Between(_upperLeft, _upperRight, across);
            double foot = Between(_lowerLeft, _lowerRight, across);
            return Between(top, foot, Eased(y - row));
        }

        /// <summary>Four layers of noise as one, each about twice as fine and half as strong as the one before.</summary>
        /// <param name="seed">The first layer's; the others' follow it.</param>
        /// <param name="rough">How strong the two finest are: 1 as strong as that, less for a calmer line.</param>
        public static Func<double, double, double> Layers(int seed, double rough)
        {
            var first = new StoneNoise(seed);
            var second = new StoneNoise(seed + 1);
            var third = new StoneNoise(seed + 2);
            var fourth = new StoneNoise(seed + 3);
            const double secondWeight = 0.5;
            double thirdWeight = 0.25 * rough;
            double fourthWeight = 0.12 * rough;
            double all = 1.0 + secondWeight + thirdWeight + fourthWeight;
            return (x, y) =>
                (first.At(x, y)
                    + (second.At(x * 2.1, y * 2.1) * secondWeight)
                    + (third.At(x * 4.3, y * 4.3) * thirdWeight)
                    + (fourth.At(x * 8.9, y * 8.9) * fourthWeight)) / all;
        }

        private void MoveTo(int column, int row)
        {
            _column = column;
            _row = row;
            _upperLeft = Fixed(column, row);
            _upperRight = Fixed(column + 1, row);
            _lowerLeft = Fixed(column, row + 1);
            _lowerRight = Fixed(column + 1, row + 1);
        }

        private static double Eased(double share) => share * share * (3.0 - (2.0 * share));

        private static double Between(double from, double to, double share) => from + ((to - from) * share);

        private double Fixed(int column, int row)
        {
            unchecked
            {
                int mixed = (int)((column * 374_761_393L) + (row * 668_265_263L) + (_seed * 69_069L)) * 1_274_126_177;
                mixed = (mixed ^ (int)((uint)mixed >> 13)) * 1_103_515_245;
                return ((uint)mixed ^ ((uint)mixed >> 16)) / (double)uint.MaxValue;
            }
        }
    }
}
