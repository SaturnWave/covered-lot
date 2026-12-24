namespace CoveredLot.Client.Prize
{
    /// <summary>
    /// A line of capitals or of digits on a prize's ticket, in units: its size, its box, which is as high as they are, and how
    /// far to the left of its place the box begins, so that the first one's ink begins there.
    /// </summary>
    internal readonly struct LineMeasures
    {
        /// <param name="size">The size the line is set in.</param>
        /// <param name="height">How high its box is, as a share of the size.</param>
        /// <param name="inset">How far in from the box's edge the first one's ink begins, as a share of the size.</param>
        /// <remarks>Every call names the two shares, as they would swap unseen.</remarks>
        public LineMeasures(float size, float height, float inset)
        {
            Size = size;
            Height = height * size;
            Left = -inset * size;
        }

        public float Size { get; }

        public float Height { get; }

        public float Left { get; }
    }
}
