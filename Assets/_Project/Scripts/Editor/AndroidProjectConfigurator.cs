using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ApnaShehar.EditorTools
{
    /// <summary>
    /// One-click project configuration for the APNA SHEHAR Android target:
    /// active input handling, Android build target, identifier, scripting
    /// backend, architectures and landscape orientation.
    ///
    /// Run manually via "Apna Shehar / Step 1 ..." or automatically from the
    /// Test Scene builder. Safe to run repeatedly.
    /// </summary>
    public static class AndroidProjectConfigurator
    {
        public const string ApplicationId = "com.apnashehar.game";

        [MenuItem("Apna Shehar/Step 1 - Configure Android and Input")]
        public static void ConfigureFromMenu()
        {
            Configure();
        }

        /// <summary>Applies all settings. Returns true when nothing failed.</summary>
        public static bool Configure()
        {
            bool allOk = true;

            allOk &= ConfigureInputHandling();
            allOk &= ConfigureAndroidTarget();

            AssetDatabase.SaveAssets();
            return allOk;
        }

        private static bool ConfigureInputHandling()
        {
            // 0 = old Input Manager, 1 = Input System only, 2 = both.
            // The game reads Input System devices (Keyboard/Mouse/Touchscreen),
            // so old-input-only would leave every device null.
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0 || assets[0] == null)
            {
                Debug.LogWarning("[Configurator] Could not load ProjectSettings.asset yet. " +
                                 "Open the project once in Unity, then run this again.");
                return false;
            }

            var serialized = new SerializedObject(assets[0]);
            var property = serialized.FindProperty("activeInputHandler");
            if (property == null)
            {
                Debug.LogWarning("[Configurator] 'activeInputHandler' property not found; " +
                                 "set Active Input Handling to 'Both' manually in " +
                                 "Project Settings > Player > Other Settings.");
                return false;
            }

            if (property.intValue != 2)
            {
                property.intValue = 2; // Both: Input System + legacy, safest low-risk default.
                serialized.ApplyModifiedProperties();
                Debug.Log("[Configurator] Active Input Handling set to 'Both'. " +
                          "If keyboard/touch does not respond, restart the Unity Editor once.");
            }

            return true;
        }

        private static bool ConfigureAndroidTarget()
        {
            // Attempt the switch; if the Android module is missing the switch
            // simply fails and the active target stays unchanged, which is how
            // we detect the missing module without unsupported APIs.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Android, BuildTarget.Android);

            bool androidAvailable = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            if (!androidAvailable)
            {
                Debug.LogWarning("[Configurator] Android Build Support (SDK/NDK/JDK) is not " +
                                 "installed in Unity Hub > Modules. Player settings below are " +
                                 "applied anyway, but switch the platform to Android once the " +
                                 "module is installed before building.");
            }
            else
            {
                EditorUserBuildSettings.buildAppBundle = false; // APK for development builds.
            }

            var androidNamedTarget = NamedBuildTarget.FromBuildTargetGroup(BuildTargetGroup.Android);

            PlayerSettings.SetApplicationIdentifier(androidNamedTarget, ApplicationId);
            PlayerSettings.SetScriptingBackend(androidNamedTarget, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            // Landscape only.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.Android.allowedAutorotateToPortrait = false;
            PlayerSettings.Android.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.Android.allowedAutorotateToLandscapeRight = true;

            Debug.Log($"[Configurator] Android player settings applied " +
                      $"(id {ApplicationId}, IL2CPP, ARM64+ARMv7, landscape).");
            return true;
        }
    }
}
