using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The font assets the theme names in place of the game's font files (EditorTools.FontAssets). Given a font file, Unity
    /// 6000.3 fetches the font's kerning pairs at run time and leaves their lookup flags unset; a pair whose flags come with
    /// IgnoreSpacingAdjustments by chance loses the letter spacing on both of its sides, as the P and the space of an earlier
    /// fail card's UP TO 5 MOVES did on the phone (in this editor, that flag on that one pair narrows it by 2 units). So each
    /// font file has its font asset, the theme names the assets and no font file, every pair an asset holds is free of
    /// lookup flags, an asset holds every pair its font gives, and it fetches none when glyphs are added to it. Each is
    /// saved as the editor leaves a dynamic font asset when it quits, so no Unity run writes it again. The fonts of the
    /// largest print have a second asset (Q199), whose larger glyphs lie on few atlases. Every font has the currencies' signs that
    /// prices are shown with.
    /// </summary>
    [HostileCulture]
    public sealed class FontAssetTests : UITestFixture
    {
        private const string UiFolder = "Assets/CoveredLot/UI/";
        private const string ThemeSheetPath = UiFolder + "CoveredLot.uss";
        private static readonly Regex FontDefinitionRule = new Regex(@"-unity-font-definition:\s*url\(""([^""]+)""\)");

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = new Vector2(360, 800);

        [Test]
        public void Each_font_file_has_its_font_asset_beside_it()
        {
            FontAssetSource[] sources = FontAssets.Sources();

            Assert.That(FontAssets.FontFiles(), Is.Not.Empty, "the game's font files");
            Assert.That(sources.Where(source => source.Sampling == GlyphSampling.Usual).Select(source => source.FontPath), Is.EqualTo(FontAssets.FontFiles()), "the font files with a font asset of their own");
            Assert.That(sources.Where(source => AssetDatabase.LoadAssetAtPath<FontAsset>(source.AssetPath) == null).Select(source => source.AssetPath), Is.Empty, "font assets not built");
        }

        /// <summary>The figures of the tickets, and the letters of a friend duel's code, of which a page shows eight at most.</summary>
        [TestCase("Archivo-900-W125", "0123456789", 1)]
        [TestCase("Archivo-900-W125-Tabular", "0123456789", 1)]
        [TestCase("Archivo-900-W115", "23456789BCDFGHJKMNPQRSTVWXYZ", 3)]
        public void The_largest_print_lies_on_few_atlases_of_its_font_s_large_asset(string font, string characters, int atlases)
        {
            FontAssetSource large = FontAssets.Sources().Single(source => source.Sampling == GlyphSampling.Large && Path.GetFileNameWithoutExtension(source.FontPath) == font);
            FontAsset fresh = FontAssets.Create(AssetDatabase.LoadAssetAtPath<Font>(large.FontPath), large.Sampling);
            try
            {
                bool addsAll = fresh.TryAddCharacters(characters, out string missing);

                Assert.That(addsAll, Is.True, "whether the asset takes every character; missing: " + missing);
                Assert.That(fresh.atlasTextureCount, Is.EqualTo(atlases), "the atlases they fill");
            }
            finally
            {
                Destroy(fresh);
            }
        }

        /// <summary>A store writes a price with the sign of the player's currency; one that is not among these is written with the currency's code.</summary>
        [Test]
        public void Each_font_has_every_sign_that_a_price_is_shown_with()
        {
            var lacking = new List<string>();
            foreach (string path in FontAssets.FontFiles())
            {
                FontAsset fresh = FontAssets.Create(AssetDatabase.LoadAssetAtPath<Font>(path), GlyphSampling.Usual);
                try
                {
                    if (!fresh.TryAddCharacters(PriceSigns.All, out string missing))
                    {
                        lacking.Add(path + " lacks " + string.Join(" ", missing.Select(sign => ((int)sign).ToString("X4", CultureInfo.InvariantCulture))));
                    }
                }
                finally
                {
                    Destroy(fresh);
                }
            }

            Assert.That(lacking, Is.Empty);
        }

        [Test]
        public void The_theme_names_font_assets_and_no_font_file()
        {
            string[] named = FontDefinitionRule.Matches(File.ReadAllText(ThemeSheetPath)).Select(match => match.Groups[1].Value).Distinct().ToArray();

            Assert.That(named, Is.Not.Empty, "the fonts the theme names");
            Assert.That(named.Where(url => AssetDatabase.LoadAssetAtPath<FontAsset>(UiFolder + url) == null), Is.Empty, "names in the theme that are no font asset");
        }

        [Test]
        public void A_label_takes_its_font_asset_from_the_theme()
        {
            var screen = new VisualElement();
            screen.AddToClassList(StyleNames.Screen);
            var caption = new Label("MOVES BACK");
            caption.AddToClassList(StyleNames.RescueMovesBack);
            screen.Add(caption);
            rootVisualElement.Add(screen);
            simulate.FrameUpdate();

            FontDefinition definition = caption.resolvedStyle.unityFontDefinition;

            Assert.That(definition.fontAsset, Is.SameAs(AssetDatabase.LoadAssetAtPath<FontAsset>(FontAssets.FontsFolder + "/Archivo-900.asset")), "the caption's font asset");
            Assert.That(definition.font, Is.Null, "a font file the caption would take instead");
        }

        [Test]
        public void No_kerning_pair_of_a_font_asset_has_a_lookup_flag()
        {
            FontAsset[] assets = BuiltAssets();

            Assert.That(assets.Where(asset => FontAssets.LookupFlagsOf(asset).Length == 0).Select(asset => asset.name), Is.Empty, "font assets with no kerning pair");
            Assert.That(assets.Where(asset => FontAssets.LookupFlagsOf(asset).Any(flags => flags != FontFeatureLookupFlags.None)).Select(asset => asset.name), Is.Empty, "font assets with a pair that has a lookup flag");
        }

        [Test]
        public void The_font_assets_fetch_no_kerning_pair_when_glyphs_are_added()
        {
            Assert.That(BuiltAssets().Where(asset => asset.getFontFeatures).Select(asset => asset.name), Is.Empty, "font assets that fetch pairs at run time");
        }

        [Test]
        public void Each_font_asset_holds_every_kerning_pair_its_font_gives()
        {
            var mismatched = new List<string>();
            foreach (FontAssetSource source in FontAssets.Sources())
            {
                int held = FontAssets.LookupFlagsOf(AssetDatabase.LoadAssetAtPath<FontAsset>(source.AssetPath)).Length;
                int given = PairsTheFontGives(source);
                if (held != given)
                {
                    mismatched.Add(source.AssetPath + " holds " + held.ToString(CultureInfo.InvariantCulture) + " of " + given.ToString(CultureInfo.InvariantCulture));
                }
            }

            Assert.That(mismatched, Is.Empty, "font assets that hold other kerning pairs than their fonts give");
        }

        [Test]
        public void Each_font_asset_is_saved_as_the_editor_leaves_it_when_it_quits()
        {
            string[] uncleared = FontAssets.Sources()
                .Select(source => source.AssetPath)
                .Where(path => !IsSavedCleared(File.ReadAllText(path)))
                .ToArray();

            Assert.That(uncleared, Is.Empty, "font assets saved with glyphs, or with an atlas other than one linear pixel of zero, which a Unity run would clear and write again");
        }

        /// <summary>
        /// Whether a font asset's file is what the editor leaves when it clears the asset: no glyph, no character, and an
        /// atlas of one linear pixel of zero. The test reads the file, because the asset in memory takes the glyphs that
        /// other tests draw.
        /// </summary>
        private static bool IsSavedCleared(string savedText) =>
            savedText.Contains("\n  m_GlyphTable: []\n")
            && savedText.Contains("\n  m_CharacterTable: []\n")
            && savedText.Contains("\n  m_Width: 1\n  m_Height: 1\n")
            && savedText.Contains("\n  m_ColorSpace: 0\n")
            && savedText.Contains("\n  _typelessdata: 00\n");

        /// <summary>The game's font assets; one not built is the first test's failure.</summary>
        private static FontAsset[] BuiltAssets() => FontAssets.Sources()
            .Select(source => AssetDatabase.LoadAssetAtPath<FontAsset>(source.AssetPath))
            .Where(asset => asset != null)
            .ToArray();

        /// <summary>How many kerning pairs a new font asset of the font holds, as the tool builds one, in memory.</summary>
        private static int PairsTheFontGives(FontAssetSource source)
        {
            FontAsset fresh = FontAssets.Create(AssetDatabase.LoadAssetAtPath<Font>(source.FontPath), source.Sampling);
            try
            {
                return FontAssets.LookupFlagsOf(fresh).Length;
            }
            finally
            {
                Destroy(fresh);
            }
        }

        /// <summary>Destroys a font asset made in memory, with its atlases and its material.</summary>
        private static void Destroy(FontAsset fresh)
        {
            foreach (Texture2D atlas in fresh.atlasTextures)
            {
                Object.DestroyImmediate(atlas);
            }

            Object.DestroyImmediate(fresh.material);
            Object.DestroyImmediate(fresh);
        }
    }
}
