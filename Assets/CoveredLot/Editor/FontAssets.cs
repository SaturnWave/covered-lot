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
    /// <summary>
    /// Builds a font asset beside each of the game's font files (UI/Fonts/*.ttf); the theme names these assets, not the
    /// font files. Given a font file, Unity 6000.3 makes its font asset at run time and fetches the font's kerning pairs
    /// from the font engine as text first needs them. The engine leaves each pair's lookup flags unset, so a pair can carry
    /// IgnoreSpacingAdjustments by chance, and the text generator then drops the letter spacing on both sides of the pair:
    /// on the phone, the rewind caption's UP TO read as UPTO. An asset this tool builds holds every kerning pair of its
    /// font, imported here once with no lookup flag, and fetches no pair at run time. It takes the settings Unity gives a
    /// font file's asset (sampled at 90 points, SDF, 9 pixels of padding, atlases of 1024 by 1024 and more as they fill),
    /// so the glyphs look as they did, and its glyphs are still added at run time, as text needs them. Run it in batch
    /// mode with <c>-executeMethod CoveredLot.EditorTools.FontAssets.Build</c> after a font file is added or changed: it
    /// builds the assets that are missing, so delete an asset to build it again.
    /// </summary>
    public static class FontAssets
    {
        /// <summary>The folder of the game's font files and of their font assets.</summary>
        public const string FontsFolder = "Assets/CoveredLot/UI/Fonts";

        private const int SamplingPointSize = 90;
        private const int AtlasPadding = 9;
        private const int AtlasSize = 1024;
        private const string PairRecordsPath = "m_FontFeatureTable.m_GlyphPairAdjustmentRecords";
        private const string LookupFlagsField = "m_FeatureLookupFlags";

        /// <summary>Builds the font asset of each font file in <see cref="FontsFolder"/> that has none.</summary>
        public static void Build()
        {
            string[] missing = FontFiles().Where(path => AssetDatabase.LoadAssetAtPath<FontAsset>(AssetPathOf(path)) == null).ToArray();
            foreach (string fontPath in missing)
            {
                FontAsset asset = Create(AssetDatabase.LoadAssetAtPath<Font>(fontPath));
                asset.name = Path.GetFileNameWithoutExtension(fontPath);
                AssetDatabase.CreateAsset(asset, AssetPathOf(fontPath));
                foreach (Texture2D atlas in asset.atlasTextures)
                {
                    AssetDatabase.AddObjectToAsset(atlas, asset);
                }

                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("FontAssets: built " + missing.Length.ToString(CultureInfo.InvariantCulture) + " font asset(s) in " + FontsFolder);
        }

        /// <summary>The paths of the game's font files, in order.</summary>
        public static string[] FontFiles() => AssetDatabase.FindAssets("t:Font", new[] { FontsFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        /// <summary>The path of a font file's font asset: beside it, under the same name.</summary>
        public static string AssetPathOf(string fontPath) => Path.ChangeExtension(fontPath, ".asset");

        /// <summary>
        /// A new font asset of the font, in memory, on the settings Unity gives a font file's asset: it holds every
        /// kerning pair of the font, none with a lookup flag, and fetches no pair when glyphs are added to it.
        /// </summary>
        public static FontAsset Create(Font font)
        {
            FontAsset asset = FontAsset.CreateFontAsset(font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true)
                ?? throw new InvalidOperationException("Unity made no font asset of " + font.name + ": its importer may not include the font data");
            ImportAllFontFeatures(asset);
            ClearLookupFlags(asset);
            asset.getFontFeatures = false;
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

        /// <summary>The kerning pairs a font asset saves; it fails when Unity has moved them.</summary>
        private static SerializedProperty PairRecordsOf(SerializedObject asset) =>
            asset.FindProperty(PairRecordsPath)
            ?? throw new MissingFieldException("Unity's FontAsset no longer saves its kerning pairs at " + PairRecordsPath + ": check this tool");
    }
}
