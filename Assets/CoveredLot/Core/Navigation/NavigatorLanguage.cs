using CoveredLot.Core.Languages;
using CoveredLot.Core.Pictures;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The settings' choice of the language (Q117, Q234). The desk keeps it and has the words (<see cref="LanguageDesk"/>);
    /// without it, or while the game speaks English alone, there is nothing to choose.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The languages the game can speak; None for a navigator made without them.</summary>
        private readonly Option<LanguageDesk> _languages;

        /// <summary>The languages the settings offer, with the one the game speaks; None while it speaks English alone.</summary>
        public Option<LanguagesPicture> Languages =>
            _languages.TryGet(out LanguageDesk? desk) && desk.Offered.Count > 1
                ? Option.Some(LanguagesPicture.Of(desk.Offered, desk.Words.Language))
                : Option.None<LanguagesPicture>();

        /// <summary>
        /// The player chooses one of <see cref="Languages"/>: the copy speaks it from now on, and so does the game each time it
        /// starts. The screens keep the words they have printed, so the Client makes them anew.
        /// </summary>
        public void Speak(Language language)
        {
            if (_languages.TryGet(out LanguageDesk? desk))
            {
                desk.Choose(language);
                Copy.Speak(desk.Words);
            }
        }
    }
}
