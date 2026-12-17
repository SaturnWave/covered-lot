using System;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// A step of the pool's fill that could not be done, such as a UGS call that failed or a board that does not read. The
    /// message says which step, and never quotes a board or the run's pack id: both are secrets until the board's day.
    /// </summary>
    public sealed class PoolException : Exception
    {
        public PoolException()
        {
        }

        public PoolException(string message)
            : base(message)
        {
        }

        public PoolException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
