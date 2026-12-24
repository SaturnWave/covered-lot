using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CoveredLot.Client;
using CoveredLot.Core;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Sets up the Unity project (design sections 8.6 and 12): the player and editor settings this tool owns, the UI
    /// theme, the panel settings, the Main scene, and Main as the only scene in the build. Run it in batch mode with
    /// <c>-executeMethod CoveredLot.EditorTools.ProjectSetup.Apply</c>. It can run again: a setting given the value it
    /// already holds leaves its file as it was, the theme and the panel settings are written only when they differ, and
    /// a Main scene that already holds what this tool builds is kept. It leaves alone two rows of section 12 that the
    /// template already holds: API compatibility at .NET Standard 2.1, and the Input System as the only active input
    /// handling.
    /// </summary>
    public static class ProjectSetup
    {
        /// <summary>
        /// The development build's id: the package name chosen in P11 (com.saturnwave.deduce, the plan's Q85) with ".dev",
        /// so a development build installs beside the build Google Play delivers instead of replacing it. Only the release
        /// build, which P12 makes for its first upload, takes the package name itself.
        /// </summary>
        private const string AndroidApplicationId = "com.saturnwave.deduce.dev";

        /// <summary>
        /// The Android API level the build targets: Google Play's requirement for new apps and updates since 2026-08-31
        /// (API 36, Android 16), pinned so a newer SDK on the machine does not change it unnoticed.
        /// </summary>
        private const AndroidSdkVersions AndroidTargetApi = (AndroidSdkVersions)36;

        /// <summary>PlayerSettings.Android.appCategory parses this name, ignoring case, into Unity's Game category.</summary>
        private const string GameCategory = "game";

        /// <summary>Where Unity keeps the player settings, which the editor loads as an object at this path.</summary>
        private const string PlayerSettingsPath = "ProjectSettings/ProjectSettings.asset";

        /// <summary>The serialized name of Player Settings' Custom Main Manifest switch (Publishing Settings).</summary>
        private const string UseCustomMainManifestField = "useCustomMainManifest";

        private const string CoveredLotFolder = "Assets/CoveredLot";

        /// <summary>The app icon's files (Q177's L3): a PNG for each layer at each size Unity's Android icon settings take.</summary>
        private const string IconFolder = CoveredLotFolder + "/Icons/Android";
        private const string ThemePath = CoveredLotFolder + "/UI/CoveredLotTheme.tss";
        private const string PanelPath = CoveredLotFolder + "/UI/CoveredLotPanel.asset";
        private const string ScenesFolderName = "Scenes";
        private const string ScenesFolder = CoveredLotFolder + "/" + ScenesFolderName;
        private const string MainScenePath = ScenesFolder + "/Main.unity";
        private const string CameraName = "Main Camera";
        private const string CameraTag = "MainCamera";
        private const string GameName = "Game";

        /// <summary>Unity's default runtime theme, then the game's style sheet, which sits in the same folder.</summary>
        private const string ThemeText = "@import url(\"unity-theme://default\");\n@import url(\"CoveredLot.uss\");\nVisualElement {}\n";

        /// <summary>
        /// The design's 360 x 800 phone (Covered Lot v2), so one panel unit is one of the prototype's pixels; the panel is
        /// scaled in Expand mode, so it is at least 360 units wide and 800 high on every screen and the whole design fits
        /// (design-v2 Unity plan, section 3). That is what the editor shows: the game gives a copy of the panel the units of
        /// its window (Core's PanelScale), which holds this phone too.
        /// </summary>
        private static readonly Vector2Int ReferenceResolution = new Vector2Int(360, 800);

        /// <summary>The design's darkest backdrop colour in CoveredLot.uss (#141211): the camera clears to it, under the screens.</summary>
        private static readonly Color32 PageColour = new Color32(0x14, 0x12, 0x11, 0xFF);

        private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);

        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyEditorSettings();
            ThemeStyleSheet theme = WriteTheme();
            WritePanelSettings(theme);
            WriteMainScene();
            BuildMainSceneOnly();
            AssetDatabase.SaveAssets();
            Debug.Log("ProjectSetup: applied");
        }

        /// <summary>
        /// A game named after the title that turns only on large screens (Q176; see ApplyOrientation). The Android
        /// development build uses IL2CPP for ARM64 only, from API 25, targets API 36, sits in the Game category, strips no
        /// user code (Minimal, so no link.xml is needed), is signed with the debug keystore, is launched through the game's
        /// own main manifest template, and carries the game's app icon (Q177).
        /// </summary>
        private static void ApplyPlayerSettings()
        {
            ApplyOrientation();
            PlayerSettings.productName = Copy.GameTitle;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidTargetApi;
            PlayerSettings.Android.appCategory = GameCategory;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
            PlayerSettings.Android.useCustomKeystore = false;
            UseCustomMainManifest();
            ApplyAndroidIcons();
        }

        /// <summary>
        /// Q176: the player may take any of the four orientations, and the game's own activity
        /// (Assets/Plugins/Android/CoveredLotActivity.java) keeps it upright on a display under 600 dp. Auto Rotation with a
        /// portrait side and a landscape side allowed is what Unity writes into the manifest as fullUser; all four allowed is
        /// also Unity's workaround for UUM-99058, a Pixel 9 Pro Fold that fills the unfolded screen only after a restart.
        /// User makes the turning follow the user's rotation lock, where Sensor would write fullSensor and ignore it. The
        /// Game category (ApplyPlayerSettings) is what keeps Android 16 honouring the activity's choice on large screens.
        /// </summary>
        private static void ApplyOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.autoRotationBehavior = AndroidAutoRotationBehavior.User;
        }

        /// <summary>
        /// Player Settings' Custom Main Manifest, so Assets/Plugins/Android/AndroidManifest.xml names the game's activity
        /// as the launcher (Q176). Unity 6000.3 has no public API for the switch, so its serialized field is set.
        /// </summary>
        private static void UseCustomMainManifest()
        {
            PlayerSettings settings = AssetDatabase.LoadAllAssetsAtPath(PlayerSettingsPath).OfType<PlayerSettings>().SingleOrDefault()
                ?? throw new InvalidOperationException("ProjectSetup could not load the player settings from " + PlayerSettingsPath + ".");
            using var playerSettings = new SerializedObject(settings);
            using SerializedProperty useCustom = playerSettings.FindProperty(UseCustomMainManifestField)
                ?? throw new InvalidOperationException("ProjectSetup: this Unity has no " + UseCustomMainManifestField + " player setting.");
            if (useCustom.boolValue)
            {
                Debug.Log("ProjectSetup: kept the custom main manifest");
                return;
            }

            useCustom.boolValue = true;
            playerSettings.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("ProjectSetup: switched the custom main manifest on");
        }

        /// <summary>
        /// Q177: the app icon, L3 Lot, at every size Unity's Android icon settings take: the adaptive icon's background and
        /// foreground, and the round and legacy icons, which Android 7.1 (API 25, the game's lowest) takes. Unity marks the
        /// round and legacy kinds obsolete, as Android 8 and later take the adaptive icon alone. The adaptive icon's
        /// monochrome layer, which Android 13 draws for themed icons, comes from Assets/Plugins/Android/ThemedIcon.androidlib,
        /// as Unity's settings take no such layer.
        /// </summary>
        private static void ApplyAndroidIcons()
        {
            SetIcons(AndroidPlatformIconKind.Adaptive, "adaptive-background", "adaptive-foreground");
#pragma warning disable CS0618 // Obsolete in Unity's API, the round and legacy icons are what Android 7.1 shows.
            SetIcons(AndroidPlatformIconKind.Round, "round");
            SetIcons(AndroidPlatformIconKind.Legacy, "legacy");
#pragma warning restore CS0618
        }

        /// <summary>Gives each size of an icon kind its layers' files, in the order Unity takes the layers.</summary>
        private static void SetIcons(PlatformIconKind kind, params string[] layers)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons)
            {
                icon.SetTextures(layers.Select(layer => IconTexture(layer, icon.width)).ToArray());
            }

            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        /// <summary>
        /// A layer's file at one size, imported as a plain texture at its own size: uncompressed, in sRGB, without mipmaps or
        /// a power-of-two scale, so the build takes its pixels as they are.
        /// </summary>
        private static Texture2D IconTexture(string layer, int size)
        {
            string path = IconFolder + "/" + layer + "-" + size.ToString(CultureInfo.InvariantCulture) + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                throw new InvalidOperationException("ProjectSetup found no icon file at " + path + ".");
            }

            bool importedAsItIs = importer.textureType == TextureImporterType.Default
                && importer.npotScale == TextureImporterNPOTScale.None
                && !importer.mipmapEnabled
                && importer.sRGBTexture
                && importer.alphaIsTransparency
                && importer.textureCompression == TextureImporterCompression.Uncompressed;
            if (!importedAsItIs)
            {
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                ?? throw new InvalidOperationException("ProjectSetup could not load the icon file at " + path + ".");
        }

        /// <summary>
        /// Entering Play mode reloads the domain and the scene, and new scripts get Unix line ends. Unity 6.3's Editor
        /// settings page shows only the options, where None reads "Reload Domain and Scene"; setting
        /// enterPlayModeOptionsEnabled to false writes the same None and leaves m_EnterPlayModeOptionsEnabled at 1.
        /// </summary>
        private static void ApplyEditorSettings()
        {
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None;
            EditorSettings.lineEndingsForNewScripts = LineEndingsMode.Unix;
        }

        private static ThemeStyleSheet WriteTheme()
        {
            byte[] wanted = Utf8WithoutBom.GetBytes(ThemeText);
            if (File.Exists(ThemePath) && File.ReadAllBytes(ThemePath).SequenceEqual(wanted))
            {
                Debug.Log("ProjectSetup: kept " + ThemePath);
            }
            else
            {
                File.WriteAllBytes(ThemePath, wanted);
                AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceUpdate);
                Debug.Log("ProjectSetup: wrote " + ThemePath);
            }

            return LoadAsset<ThemeStyleSheet>(ThemePath);
        }

        /// <summary>An existing asset is updated in place, so the scene's reference to it stays valid.</summary>
        private static void WritePanelSettings(ThemeStyleSheet theme)
        {
            PanelSettings? existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (existing == null)
            {
                PanelSettings created = ScriptableObject.CreateInstance<PanelSettings>();
                Configure(created, theme);
                AssetDatabase.CreateAsset(created, PanelPath);
                Debug.Log("ProjectSetup: wrote " + PanelPath);
                return;
            }

            if (IsConfigured(existing, theme))
            {
                Debug.Log("ProjectSetup: kept " + PanelPath);
                return;
            }

            Configure(existing, theme);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            Debug.Log("ProjectSetup: updated " + PanelPath);
        }

        /// <summary>A screen-space overlay that scales with the screen from the reference size, expanding to fit it, in the theme.</summary>
        private static void Configure(PanelSettings panel, ThemeStyleSheet theme)
        {
            panel.renderMode = PanelRenderMode.ScreenSpaceOverlay;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = ReferenceResolution;
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.themeStyleSheet = theme;
        }

        private static bool IsConfigured(PanelSettings panel, ThemeStyleSheet theme) =>
            panel.renderMode == PanelRenderMode.ScreenSpaceOverlay
            && panel.scaleMode == PanelScaleMode.ScaleWithScreenSize
            && panel.referenceResolution == ReferenceResolution
            && panel.screenMatchMode == PanelScreenMatchMode.Expand
            && panel.themeStyleSheet == theme;

        /// <summary>
        /// Main.unity: a camera that clears to the page colour, and the Game object with the UIDocument on the panel
        /// settings and GameRoot. There is no EventSystem: UI Toolkit's own event system reads the Input System. Unity
        /// gives every new object a new file id, so writing the scene again would change the file on every run: a scene
        /// that already holds exactly these two objects is kept, and any other scene at that path is built again.
        /// </summary>
        private static void WriteMainScene()
        {
            if (File.Exists(MainScenePath) && HoldsTheCameraAndTheGame(EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)))
            {
                Debug.Log("ProjectSetup: kept " + MainScenePath);
                return;
            }

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder(CoveredLotFolder, ScenesFolderName);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera();
            AddGame(PanelAfterSceneChange());
            if (!EditorSceneManager.SaveScene(scene, MainScenePath))
            {
                throw new InvalidOperationException("ProjectSetup could not save " + MainScenePath + ".");
            }

            Debug.Log("ProjectSetup: wrote " + MainScenePath);
        }

        private static bool HoldsTheCameraAndTheGame(Scene scene)
        {
            PanelSettings panel = PanelAfterSceneChange();
            GameObject[] roots = scene.GetRootGameObjects();
            return roots.Length == 2 && roots.Any(IsTheCamera) && roots.Any(root => IsTheGame(root, panel));
        }

        private static bool IsTheCamera(GameObject root) =>
            root.name == CameraName
            && root.CompareTag(CameraTag)
            && root.TryGetComponent(out Camera camera)
            && camera.clearFlags == CameraClearFlags.SolidColor
            && camera.backgroundColor == (Color)PageColour;

        private static bool IsTheGame(GameObject root, PanelSettings panel) =>
            root.name == GameName
            && root.TryGetComponent(out UIDocument document)
            && document.panelSettings == panel
            && root.TryGetComponent(out GameRoot _);

        private static void AddCamera()
        {
            var cameraObject = new GameObject(CameraName) { tag = CameraTag };
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PageColour;
        }

        private static void AddGame(PanelSettings panel)
        {
            var game = new GameObject(GameName);
            UIDocument document = game.AddComponent<UIDocument>();
            document.panelSettings = panel;
            game.AddComponent<GameRoot>();
        }

        /// <summary>
        /// Opening a scene in single mode unloads the assets that nothing loaded refers to, the panel settings among
        /// them, and a reference to the unloaded object is saved as none; so the panel settings are loaded again after
        /// each scene change.
        /// </summary>
        private static PanelSettings PanelAfterSceneChange() => LoadAsset<PanelSettings>(PanelPath);

        /// <summary>Main is the only scene in the shared list that every platform profile builds from.</summary>
        private static void BuildMainSceneOnly()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.globalScenes;
            if (scenes.Length == 1 && scenes[0].path == MainScenePath && scenes[0].enabled)
            {
                return;
            }

            EditorBuildSettings.globalScenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            Debug.Log("ProjectSetup: the build now holds " + MainScenePath + " only");
        }

        /// <summary>The asset at the path; a missing one means the step before failed, so the run stops there.</summary>
        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            T? asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("ProjectSetup could not load " + path + " as " + typeof(T).Name + ".");
            }

            return asset;
        }
    }
}
