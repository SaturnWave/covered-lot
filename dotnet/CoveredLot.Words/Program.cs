using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using CoveredLot.Core.Languages;
using CoveredLot.Words;

// The part of tools/words.sh that knows the game's texts. "list" prints them for each language with their notes, as JSON, for
// the translators' workbooks. "take" holds a translation, which the script has read from a filled workbook, to the texts, and
// writes the game's table for its language into the folder. Exit codes: 0 done; 1 the notes or the translation do not fit the
// texts, each problem on a line; 2 wrong arguments.
const string Name = "CoveredLot.Words";
var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
Console.OutputEncoding = utf8;
try
{
    switch (args)
    {
        case ["list", string notes]:
            Console.Write(WordListJson.Write(TextNotes.Read(File.ReadAllText(notes, utf8)), SaidTexts.All()));
            return 0;
        case ["take", string translation, string folder]:
            WordTable table = TranslationCheck.TableOf(Translation.Read(File.ReadAllText(translation, utf8)), SaidTexts.All());
            string file = LanguageRules.TagOf(table.Language) + ".json";
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, file), WordTableJson.Write(table), utf8);
            Console.WriteLine(FormattableString.Invariant($"{Name}: wrote {file} with {table.Texts.Count} texts"));
            Tell(Console.Out, TranslationCheck.WorthALook(table));
            return 0;
        default:
            Console.Error.WriteLine("usage: " + Name + " list <notes.txt> | take <translation.json> <words-folder>");
            return 2;
    }
}
catch (NotesRefusedException refused)
{
    Tell(Console.Error, refused.Problems);
    return 1;
}
catch (TranslationRefusedException refused)
{
    Tell(Console.Error, refused.Problems);
    return 1;
}
catch (JsonException unreadable)
{
    Tell(Console.Error, new[] { "the translation does not read: " + unreadable.Message });
    return 1;
}

static void Tell(TextWriter writer, IEnumerable<string> lines)
{
    foreach (string line in lines)
    {
        writer.WriteLine(Name + ": " + line);
    }
}
