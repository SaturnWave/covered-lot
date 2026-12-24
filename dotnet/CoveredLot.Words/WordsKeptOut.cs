using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>
    /// The words the game keeps out of a translation, as TextRules keeps jam, parking, bus and tray out of its English: they
    /// are in the names of other games. English's own four are kept out of every language as words, since "bus" is inside
    /// "robust"; of the language's own words the beginnings are, which their compounds share.
    /// </summary>
    public static class WordsKeptOut
    {
        private const string InEveryLanguage = @"\b(?:jam|parking|bus|tray)\b";

        /// <summary>The words of these the text has, as it writes them.</summary>
        public static IReadOnlyList<string> In(Language language, string text) =>
            Regex.Matches(text, InEveryLanguage + "|" + OwnWordsOf(language), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1))
                .Select(match => match.Value)
                .ToList();

        private static string OwnWordsOf(Language language) => language switch
        {
            Language.English => @"parking|jam\b",
            Language.French => @"\bembouteillage|\bstationne|\bgarer\b|\bautobus",
            Language.German => @"stau\b|\bpark(?:platz|haus|en\b|deck)|omnibus|\btablett",
            Language.Italian => @"\bingorg|\bparchegg|\bautobus|\bvassoi",
            Language.Spanish => @"\batasco|\baparca|\bestaciona|\bautob\u00FAs|\bbandeja",
            Language.BrazilianPortuguese => @"\bengarrafa|\bcongestiona|\bestaciona|\b\u00F4nibus|\bbandeja",
            Language.Japanese => "\u6E0B\u6EDE|\u99D0\u8ECA|\u30D1\u30FC\u30AD\u30F3\u30B0|\u30C8\u30EC\u30A4|\u30C8\u30EC\u30FC",
            Language.Korean => "\uC815\uCCB4|\uC8FC\uCC28|\uBC84\uC2A4|\uD2B8\uB808\uC774",
            _ => throw new InvalidOperationException("The language " + language + " has no words kept out."),
        };
    }
}
