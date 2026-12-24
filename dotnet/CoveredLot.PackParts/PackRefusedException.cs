using System;

namespace CoveredLot.PackParts
{
    /// <summary>The files are not a Jam pack and the grades of its levels; the message says why, and holds no level's text.</summary>
    public sealed class PackRefusedException : Exception
    {
        public PackRefusedException(string message)
            : base(message)
        {
        }
    }
}
