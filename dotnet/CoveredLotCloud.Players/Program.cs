using System;
using CoveredLot.Core.Accounts;
using CoveredLotCloud.Players;
using PuzzleCore;

// The part of tools/cloud-delete-player.sh that knows players' codes. "read <code>" prints the code as SETTINGS shows it,
// from what a player typed; "find <code>" prints the one of the ids on the standard input, a line each, that has the code.
// Each prints one line that ends in a line feed on every system, as the script reads it. Exit codes: 0 when it printed its line;
// 1 when none of the ids has the code; 2 on wrong arguments, or a text that is no player's code.
if (args.Length != 2 || !(args[0] is "read" or "find") || !PlayerCode.Typed(args[1]).TryGet(out PlayerCode? code))
{
    Console.Error.WriteLine("usage: CoveredLotCloud.Players read <code> | find <code> < <ids>, where the code is the ten characters SETTINGS shows");
    return 2;
}

if (args[0] == "read")
{
    Console.Write(code.Shown + "\n");
    return 0;
}

if (!PlayerFinder.Find(code, Console.In).TryGet(out string? id))
{
    return 1;
}

Console.Write(id + "\n");
return 0;
