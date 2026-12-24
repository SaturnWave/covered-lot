using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>The lists as JSON, for the script that makes the translators' workbooks: a part for each language besides English, with a row for each text it needs.</summary>
    public static class WordListJson
    {
        private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static string Write(IReadOnlyList<TextNote> notes, IReadOnlyList<SaidText> texts) => JsonSerializer.Serialize(
            LanguageRules.All.Where(language => language != Language.English).Select(language => new
            {
                tag = LanguageRules.TagOf(language),
                name = LanguageRules.OwnNameOf(language),
                texts = WordList.For(language, notes, texts).Select(row => new
                {
                    page = row.Page,
                    key = row.Text.Key,
                    english = row.Text.English,
                    note = row.Note,
                    longestLine = row.LongestLine,
                }),
            }),
            Readable) + "\n";
    }
}
