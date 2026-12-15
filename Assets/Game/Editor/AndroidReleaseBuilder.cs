#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using SheruBhai.Economy;
using SheruBhai.Mission;
using SheruBhai.NPC;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SheruBhai.Editor
{
    public static class AndroidReleaseBuilder
    {
        // Must stay in the same order as ProjectSettings/EditorBuildSettings.asset
        // and FoundationSetup.SceneNames; scene 0 is Bootstrap.
        private static readonly string[] BuildScenes =
        {
            "Assets/Game/Scenes/Bootstrap.unity",
            "Assets/Game/Scenes/MainMenu.unity",
            "Assets/Game/Scenes/Loading.unity",
            "Assets/Game/Scenes/TestArea.unity",
            "Assets/Game/Scenes/SaanjhValley.unity"
        };

        [MenuItem("Sheru Bhai/Android/Pre-Release Project Audit")]
        public static void RunPreReleaseAudit()
        {
            var errors = CollectAuditErrors();
            if (errors.Count == 0)
            {
                Debug.Log("[Sheru Bhai] Pre-release audit PASSED (0 errors). Ready for Android APK/AAB build.");
            }
            else
            {
                foreach (var err in errors) Debug.LogError("[Sheru Bhai Audit] " + err);
                throw new InvalidOperationException("Pre-release audit failed with " + errors.Count + " error(s).");
            }
        }

        [MenuItem("Sheru Bhai/Android/Build Testing APK")]
        public static void BuildTestingApk()
        {
            RunPreReleaseAudit();
            BuildAndroid(isAppBundle: false, development: true, outputPath: "Builds/Android/SheruBhai-v" + PlayerSettings.bundleVersion + "-test.apk");
        }

        [MenuItem("Sheru Bhai/Android/Build Release AAB")]
        public static void BuildReleaseAab()
        {
            RunPreReleaseAudit();
            BuildAndroid(isAppBundle: true, development: false, outputPath: "Builds/Android/SheruBhai-v" + PlayerSettings.bundleVersion + "-release.aab");
        }

        private static void BuildAndroid(bool isAppBundle, bool development, string outputPath)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Failed to switch active build target to Android.");
            }

            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = isAppBundle;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Android build failed: " + report.summary.result);

            Debug.Log("[Sheru Bhai] Android build succeeded: " + outputPath + " (" + (report.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB)");
        }

        public static List<string> CollectAuditErrors()
        {
            var errors = new List<string>();
            foreach (string scene in BuildScenes)
                if (!File.Exists(scene)) errors.Add("Missing build scene: " + scene);

            if (QualitySettings.names.Length < 3)
                errors.Add("Expected 3 QualitySettings tiers (Low / Medium / High), found " + QualitySettings.names.Length);

            if (string.IsNullOrWhiteSpace(PlayerSettings.applicationIdentifier))
                errors.Add("Missing Android package identifier.");

            var world = Resources.Load<WorldDefinition>("World/SaanjhValley");
            if (world == null) errors.Add("Missing Resources/World/SaanjhValley asset.");
            else
            {
                try { world.Validate(); }
                catch (Exception ex) { errors.Add("WorldDefinition validation failed: " + ex.Message); }
            }

            var life = Resources.Load<LifeSimulationSettings>("LifeSimulationSettings");
            if (life == null) errors.Add("Missing Resources/LifeSimulationSettings asset.");
            else
            {
                try { life.Validate(); }
                catch (Exception ex) { errors.Add("LifeSimulationSettings validation failed: " + ex.Message); }
            }

            foreach (string shopPath in new[] { "Shops/KiranaShop", "Shops/GarageShop" })
            {
                var shop = Resources.Load<ShopCatalog>(shopPath);
                if (shop == null) errors.Add("Missing Resources/" + shopPath);
                else
                {
                    try { shop.Validate(); }
                    catch (Exception ex) { errors.Add(shopPath + " failed: " + ex.Message); }
                }
            }

            var missions = Resources.LoadAll<MissionDefinition>("Missions");
            if (missions.Length < 6) errors.Add("Expected >= 6 registered missions, found " + missions.Length);
            foreach (var m in missions)
            {
                try { m.Validate(); }
                catch (Exception ex) { errors.Add("Mission " + m.name + " failed: " + ex.Message); }
            }

            if (!File.Exists("Assets/Game/Art/Icons/SheruBhaiIcon.png"))
                errors.Add("Missing Android App Icon: Assets/Game/Art/Icons/SheruBhaiIcon.png");
            if (!File.Exists("Assets/Game/Art/Icons/SheruBhaiSplash.png"))
                errors.Add("Missing Android Splash Logo: Assets/Game/Art/Icons/SheruBhaiSplash.png");

            return errors;
        }
    }
}
#endif
