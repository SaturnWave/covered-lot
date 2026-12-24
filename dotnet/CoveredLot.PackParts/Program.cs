using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CoveredLot.PackParts;

// Writes a pack of the engine in the parts the game loads it in, with the maps to each of its versions, into the pack's
// folder in the game's Levels folder, for tools/sync-engine.sh. Prints how many levels the pack has, on one line that ends in
// a line feed on every system, as the script reads it. Exit codes: 0 done; 1 the files are not a Jam pack, its grades and its
// maps; 2 wrong arguments.
if (args.Length < 3)
{
    Console.Error.WriteLine("usage: CoveredLot.PackParts <pack.json> <presentation.json> <levels-folder> [<pack-map.json>...]");
    return 2;
}

// A byte that is no UTF-8 throws, and no file begins with a byte-order mark: the game's files hold the engine's text unchanged.
var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
GradedPack pack;
try
{
    pack = GradedPack.Read(File.ReadAllText(args[0], utf8), File.ReadAllText(args[1], utf8), args.Skip(3).Select(map => File.ReadAllText(map, utf8)));
}
catch (PackRefusedException refused)
{
    Console.Error.WriteLine("CoveredLot.PackParts: " + refused.Message);
    return 1;
}

foreach (PartFile file in pack.InParts())
{
    var target = new FileInfo(Path.Combine(args[2], file.Path));
    target.Directory?.Create();
    File.WriteAllText(target.FullName, file.Text, utf8);
}

Console.Write(pack.LevelCount.ToString(CultureInfo.InvariantCulture) + "\n");
return 0;
