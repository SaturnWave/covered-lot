using UnityEditor;
using UnityEditor.Build;

namespace CoveredLot.EditorTools
{
    /// <summary>The development build's settings, which the project keeps: a release or a trial build changes them for its run and puts them back after it.</summary>
    internal sealed class DevelopmentSettings
    {
        private string _productName = string.Empty;
        private string _applicationId = string.Empty;
        private string _versionName = string.Empty;
        private int _versionCode;
        private bool _appBundle;
        private bool _androidProject;
        private Unity.Android.Types.DebugSymbolLevel _symbolLevel;
        private Unity.Android.Types.DebugSymbolFormat _symbolFormat;

        private DevelopmentSettings()
        {
        }

        public static DevelopmentSettings Take() => new DevelopmentSettings
        {
            _productName = PlayerSettings.productName,
            _applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
            _versionName = PlayerSettings.bundleVersion,
            _versionCode = PlayerSettings.Android.bundleVersionCode,
            _appBundle = EditorUserBuildSettings.buildAppBundle,
            _androidProject = EditorUserBuildSettings.exportAsGoogleAndroidProject,
            _symbolLevel = UnityEditor.Android.UserBuildSettings.DebugSymbols.level,
            _symbolFormat = UnityEditor.Android.UserBuildSettings.DebugSymbols.format,
        };

        public void PutBack()
        {
            PlayerSettings.productName = _productName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, _applicationId);
            PlayerSettings.bundleVersion = _versionName;
            PlayerSettings.Android.bundleVersionCode = _versionCode;
            EditorUserBuildSettings.buildAppBundle = _appBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = _androidProject;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = _symbolLevel;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = _symbolFormat;
        }
    }
}
