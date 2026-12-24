using System;
using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;
using PuzzleCore.Json;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The words of the languages the game has been translated into (Q117), which ship in the player: a file for each under
    /// Resources/Words, named by the language's tag (<see cref="WordTableJson"/>).
    /// </summary>
    public sealed class ResourcesWordTables : IWordTables
    {
        private const string Folder = "Words/";

        public bool Has(Language language) => Text(language).HasValue;

        public IWords WordsOf(Language language)
        {
            string text = Text(language).TryGet(out string? held) ? held : throw new ArgumentOutOfRangeException(nameof(language), language, "The build holds no words of this language.");
            switch (WordTableJson.Read(text))
            {
                case FileLoadResult<WordTable>.Loaded loaded:
                    return loaded.Value;
                case FileLoadResult<WordTable>.Invalid invalid:
                    Debug.LogError("The words of " + language + " do not read, so the game speaks English: " + string.Join(", ", invalid.Problems.Select(problem => problem.ToString())));
                    return EnglishWords.Instance;
                default:
                    throw new InvalidOperationException("A file is read or it is not.");
            }
        }

        private static Option<string> Text(Language language)
        {
            TextAsset? asset = Resources.Load<TextAsset>(Folder + LanguageRules.TagOf(language));
            if (asset == null)
            {
                return Option.None<string>();
            }

            try
            {
                return Option.Some(asset.text);
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }
    }
}
