namespace CoveredLot.Core
{
    /// <summary>
    /// The words of the credits (Q234; docs/design-q198/pick/settings.html, "credits"): who made the game, and whose type and
    /// icons it has, by which licence. Every build carries the licences' own texts beside it (Assets/StreamingAssets/Licences).
    /// </summary>
    public static partial class Copy
    {
        internal static string GameByHead => Say("A GAME BY");

        internal const string Maker = "SATURNWAVE";

        internal static string TypeHead => Say("TYPE");

        internal static string TypeName => Say("Archivo, by the");

        internal const string TypeAuthors = "Archivo Project Authors";

        internal const string TypeLicence = "SIL Open Font License 1.1";

        internal static string IconsHead => Say("ICONS");

        internal const string IconsName = "Lucide";

        internal const string IconsLicence = "ISC License";

        internal static string MadeWithUnity => Say("MADE WITH UNITY");

        /// <summary>The number on a cover of the lot beside the names.</summary>
        internal static string CoverNumber(int number) => Number(number);
    }
}
