using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>What a translator has given back: a row for each text, some of them perhaps still empty.</summary>
    /// <param name="Language">The language they wrote.</param>
    /// <param name="Texts">Their texts, each with the English it was made from.</param>
    public sealed record Translation(Language Language, IReadOnlyList<TranslatedText> Texts)
    {
        /// <summary>Reads what tools/words/read_workbook.py prints of a workbook: the language's tag, and the key, the English and the text of each row.</summary>
        /// <exception cref="TranslationRefusedException">The language is none of the game's.</exception>
        /// <exception cref="JsonException">The text is no such JSON.</exception>
        public static Translation Read(string json)
        {
            Rows rows = JsonSerializer.Deserialize<Rows>(json, JsonSerializerOptions.Web) ?? throw new JsonException("The translation is empty.");
            return LanguageRules.Of(rows.Language).TryGet(out Language language)
                ? new Translation(language, rows.Texts.Select(row => new TranslatedText(row.Key, row.English, row.Text)).ToList())
                : throw new TranslationRefusedException(new[] { "'" + rows.Language + "' is no language of the game" });
        }

        private sealed record Rows(string Language, IReadOnlyList<Row> Texts);

        private sealed record Row(string Key, string English, string Text);
    }
}
