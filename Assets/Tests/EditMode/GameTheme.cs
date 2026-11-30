using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The game's theme, which a UI test's panel takes so that the game's style sheet lays the screens out as the game's
    /// panel does: without it the screens do not fill the panel, and the lot's frame gets no height.
    /// </summary>
    internal static class GameTheme
    {
        private const string ThemePath = "Assets/CoveredLot/UI/CoveredLotTheme.tss";

        /// <summary>The theme; loading it is no culture-sensitive work, so a fixture's one-time set-up may run it outside [HostileCulture].</summary>
        public static ThemeStyleSheet Load()
        {
            ThemeStyleSheet? theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
            {
                throw new AssertionException("There is no theme at " + ThemePath + ".");
            }

            return theme;
        }
    }
}
