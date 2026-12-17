using System;
using CoveredLotCloud.Pool;

// The Daily Lot's pool tool (tools/daily-pool.sh): fills the hidden pool for the days asked for, from today on, and
// writes nothing with --dry-run. Exit codes: 0 the pool holds a board for every day asked for (with --dry-run: a board
// was made and checked for each day that has none); 1 a step failed, or some days still have no board; 2 wrong arguments.
if (!PoolOptions.Parse(args).TryGet(out PoolOptions? options))
{
    Console.Error.WriteLine(PoolOptions.Usage);
    return 2;
}

try
{
    return PoolFill.Run(options, TimeProvider.System, Console.Out);
}
catch (PoolException failed)
{
    Console.WriteLine("FAILED: " + failed.Message);
    return 1;
}
