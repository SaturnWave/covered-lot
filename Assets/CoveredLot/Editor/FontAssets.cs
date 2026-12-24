using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace CoveredLot.EditorTools
{
    /// <summary>How large a font asset samples its glyphs. Closed set.</summary>
    public enum GlyphSampling
    {
        /// <summary>At 90 points with 9 pixels of padding, the settings Unity gives a font file's asset.</summary>
        Usual,

        /// <summary>
        /// At 270 points with 27 pixels of padding, for a figure many times larger than the rest of the print: a glyph drawn
        /// several times larger than it was sampled has its corners rounded. Ten digits fill one atlas.
        /// </summary>
        Large,
    }

    /// <summary>One of the game's font assets: the font file it draws, its own path, and how large it samples its glyphs.</summary>
    public readonly struct FontAssetSource
    {
        public FontAssetSource(string fontPath, string assetPath, GlyphSampling sampling)
        {
            FontPath = fontPath;
            AssetPath = assetPath;
            Sampling = sampling;
        }

        public string FontPath { get; }

        public string AssetPath { get; }

        public GlyphSampling Sampling { get; }
    }

    /// <summary>
    /// Builds a font asset beside each of the game's font files (UI/Fonts/*.ttf); the theme names these assets, not the
    /// font files. Given a font file, Unity 6000.3 makes its font asset at run time and fetches the font's kerning pairs
    /// from the font engine as text first needs them. The engine leaves each pair's lookup flags unset, so a pair can carry
    /// IgnoreSpacingAdjustments by chance, and the text generator then drops the letter spacing on both sides of the pair:
    /// on the phone, the UP TO of an earlier fail card read as UPTO. An asset this tool builds holds every kerning pair of its
    /// font, imported here once with no lookup flag, and fetches no pair at run time. It takes the settings Unity gives a
    /// font file's asset (sampled at 90 points, SDF, 9 pixels of padding, atlases of 1024 by 1024 and more as they fill),
    /// so the glyphs look as they did, and its glyphs are still added at run time, as text needs them. Each font of the
    /// largest print has a second asset, sampled larger (<see cref="GlyphSampling.Large"/>, Q199). An asset is saved as the
    /// editor leaves a dynamic font asset when it quits, so no Unity run writes it again. Run it in batch mode with
    /// <c>-executeMethod CoveredLot.EditorTools.FontAssets.Build</c> after a font file is added or changed: it builds the
    /// assets that are missing, so delete an asset and its .meta file to build it again. A style sheet that names an asset
    /// not built yet is imported without it, with a warning, and Unity leaves it so once the asset is there. So the tool
    /// ends by importing the theme's sheet once more, which then warns of none.
    /// </summary>
    public static class FontAssets
    {
        /// <summary>The folder of the game's font files and of their font assets.</summary>
        public const string FontsFolder = "Assets/CoveredLot/UI/Fonts";

        /// <summary>The theme's style sheet, which names the font assets.</summary>
        private const string SheetPath = "Assets/CoveredLot/UI/CoveredLot.uss";

        /// <summary>
        /// The fonts of the largest print (Q199, Q229): the letters of a friend duel's code, up to 150 units high, the figures of
        /// the Daily Lot's, the league's and the duels' tickets, up to 326, and those of the player's stats, up to 270.
        /// </summary>
        private static readonly string[] LargePrintFonts =
        {
            FontsFolder + "/Archivo-900-W115.ttf", FontsFolder + "/Archivo-900-W125.ttf", FontsFolder + "/Archivo-900-W125-Tabular.ttf",
        };

        private const int AtlasSize = 1024;
        private const string PairRecordsPath = "m_FontFeatureTable.m_GlyphPairAdjustmentRecords";
        private const string LookupFlagsField = "m_FeatureLookupFlags";

        /// <summary>Builds each of the game's font assets (<see cref="Sources"/>) that is missing.</summary>
        public static void Build()
        {
            FontAssetSource[] missing = Sources().Where(source => AssetDatabase.LoadAssetAtPath<FontAsset>(source.AssetPath) == null).ToArray();
            foreach (FontAssetSource source in missing)
            {
                FontAsset asset = Create(AssetDatabase.LoadAssetAtPath<Font>(source.FontPath), source.Sampling);
                asset.name = Path.GetFileNameWithoutExtension(source.AssetPath);
                AssetDatabase.CreateAsset(asset, source.AssetPath);
                foreach (Texture2D atlas in asset.atlasTextures)
                {
                    AssetDatabase.AddObjectToAsset(atlas, asset);
                }

                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            AssetDatabase.SaveAssets();
            if (missing.Length > 0)
            {
                AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceUpdate);
            }

            Debug.Log("FontAssets: built " + missing.Length.ToString(CultureInfo.InvariantCulture) + " font asset(s) in " + FontsFolder);
        }

        /// <summary>The paths of the game's font files, in order.</summary>
        public static string[] FontFiles() => AssetDatabase.FindAssets("t:Font", new[] { FontsFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        /// <summary>The game's font assets: one beside each font file, under its name, and a large one of each font of the largest print.</summary>
        public static FontAssetSource[] Sources() => FontFiles()
            .Select(path => new FontAssetSource(path, Path.ChangeExtension(path, ".asset"), GlyphSampling.Usual))
            .Concat(LargePrintFonts.Select(path => new FontAssetSource(path, path.Replace(".ttf", "-Large.asset", StringComparison.Ordinal), GlyphSampling.Large)))
            .ToArray();

        /// <summary>
        /// A new font asset of the font, in memory, its glyphs sampled at this size: it holds every kerning pair of the
        /// font, none with a lookup flag, fetches no pair when glyphs are added to it, and is cleared as the editor clears
        /// it when it quits.
        /// </summary>
        public static FontAsset Create(Font font, GlyphSampling sampling)
        {
            (int points, int padding) = sampling switch
            {
                GlyphSampling.Usual => (90, 9),
                GlyphSampling.Large => (270, 27),
                _ => throw new ArgumentOutOfRangeException(nameof(sampling), sampling, "Glyphs are sampled at one of two sizes."),
            };
            FontAsset asset = FontAsset.CreateFontAsset(font, points, padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true)
                ?? throw new InvalidOperationException("Unity made no font asset of " + font.name + ": its importer may not include the font data");
            ImportAllFontFeatures(asset);
            ClearLookupFlags(asset);
            asset.getFontFeatures = false;
            ClearAsTheEditorDoesWhenItQuits(asset);
            return asset;
        }

        /// <summary>The lookup flags of the asset's kerning pairs, as it saves them, one value for each pair.</summary>
        public static FontFeatureLookupFlags[] LookupFlagsOf(FontAsset asset)
        {
            using var serialized = new SerializedObject(asset);
            SerializedProperty records = PairRecordsOf(serialized);
            return Enumerable.Range(0, records.arraySize)
                .Select(index => (FontFeatureLookupFlags)records.GetArrayElementAtIndex(index).FindPropertyRelative(LookupFlagsField).intValue)
                .ToArray();
        }

        /// <summary>
        /// Imports every kerning pair of the asset's font, through the method behind the font asset's own Import Font
        /// Features menu item, which Unity keeps internal.
        /// </summary>
        private static void ImportAllFontFeatures(FontAsset asset)
        {
            MethodInfo import = typeof(FontAsset).GetMethod("ImportFontFeatures", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException("Unity's FontAsset no longer has ImportFontFeatures: use the font asset's Import Font Features menu item and check this tool");
            import.Invoke(asset, null);
        }

        /// <summary>Sets every kerning pair's lookup flags to none, then rebuilds the asset's lookup tables from its pairs.</summary>
        private static void ClearLookupFlags(FontAsset asset)
        {
            using var serialized = new SerializedObject(asset);
            SerializedProperty records = PairRecordsOf(serialized);
            for (int index = 0; index < records.arraySize; index++)
            {
                records.GetArrayElementAtIndex(index).FindPropertyRelative(LookupFlagsField).intValue = (int)FontFeatureLookupFlags.None;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            asset.ReadFontAssetDefinition();
        }

        /// <summary>
        /// Clears the asset's glyphs and atlas, and keeps its kerning pairs, through the method the editor itself calls on
        /// dynamic font assets when it quits and before a build: the atlas becomes one linear pixel of zero. Every run of
        /// Unity that draws with the asset then leaves its file as this tool saved it. FontAsset.CreateFontAsset leaves the
        /// atlas a new one-pixel sRGB texture that it never clears, so without this the first run to draw with the asset
        /// would clear it and write the file again.
        /// </summary>
        private static void ClearAsTheEditorDoesWhenItQuits(FontAsset asset)
        {
            MethodInfo clear = typeof(FontAsset).GetMethod("ClearCharacterAndGlyphTablesInternal", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException("Unity's FontAsset no longer has ClearCharacterAndGlyphTablesInternal: check how the editor clears dynamic font assets when it quits, and this tool");
            clear.Invoke(asset, null);
        }

        /// <summary>The kerning pairs a font asset saves; it fails when Unity has moved them.</summary>
        private static SerializedProperty PairRecordsOf(SerializedObject asset) =>
            asset.FindProperty(PairRecordsPath)
            ?? throw new MissingFieldException("Unity's FontAsset no longer saves its kerning pairs at " + PairRecordsPath + ": check this tool");
    }
}
