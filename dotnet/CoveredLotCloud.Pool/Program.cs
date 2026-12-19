using System;
using CoveredLotCloud.Pool;

// The pool tool (tools/daily-pool.sh, tools/duel-pool.sh): fills the Daily Lot's hidden pool for the days asked for, from
// today on, or the duels' pool up to the boards asked for, and writes nothing with --dry-run. Exit codes: 0 the pool holds
// what was asked for (with --dry-run: a board was made and checked for each one it lacks); 1 a step failed, or the pool
// still lacks some; 2 wrong arguments.
if (!PoolOptions.Parse(args).TryGet(out PoolOptions? options))
{
    Console.Error.WriteLine(PoolOptions.Usage);
    return 2;
}

try
{
    return options.Ask switch
    {
        PoolAsk.Days days => PoolFill.Run(options, days.Count, TimeProvider.System, Console.Out),
        PoolAsk.DuelBoards boards => DuelPoolFill.Run(options, boards.Count, TimeProvider.System, Console.Out),
        _ => throw new InvalidOperationException("The tool fills no other pool."),
    };
}
catch (PoolException failed)
{
    Console.WriteLine("FAILED: " + failed.Message);
    return 1;
}
