using System;
using System.Collections.Generic;
using System.IO;
using SheruBhai.Core;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SheruBhai.Editor
{
    // Explicit project configuration entry points. Configuration never runs
    // automatically on Editor load; use the menu items below so committed
    // Phase 8 quality tiers, URP assets and build scenes are never overwritten
    // without the developer asking for it.
    [InitializeOnLoad]
    public static class FoundationSetup
    {
        private const string RendererPath = "Assets/Game/Settings/MobileRenderer.asset";
        private const string PipelinePath = "Assets/Game/Settings/MobileURP.asset";
        private const string LowPipelinePath = "Assets/Game/Settings/MobileLowURP.asset";
        private const string HighPipelinePath = "Assets/Game/Settings/MobileHighURP.asset";
        private static readonly string[] SceneNames = { "Bootstrap", "MainMenu", "Loading", "TestArea", "SaanjhValley" };
        private const string ConfigCheckedKey = "SheruBhai.Foundation.ConfigChecked";

        static FoundationSetup()
        {
            EditorApplication.delayCall += ReportConfigurationOnce;
        }

        private static void ReportConfigurationOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (SessionState.GetBool(ConfigCheckedKey, false)) return;
            SessionState.SetBool(ConfigCheckedKey, true);
            var errors = CheckConfiguration();
            if (errors.Count > 0)
                Debug.LogWarning("[Sheru Bhai] Project configuration needs attention (nothing was changed automatically). "
                    + "Review the list and, if required, run Sheru Bhai/Foundation/Apply Project Configuration:\n- "
                    + string.Join("\n- ", errors));
        }

        // Read-only configuration audit shared by Validate(), the build guard and the
        // Editor-load notice. Returns human-readable problems; empty list means OK.
        public static List<string> CheckConfiguration()
        {
            var errors = new List<string>();
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                errors.Add("URP is not configured as the default render pipeline.");
            if (Resources.Load<FoundationSettings>("FoundationSettings") == null)
                errors.Add("Missing Resources/FoundationSettings asset.");
            foreach (string sceneName in SceneNames)
                if (!File.Exists(ScenePath(sceneName)))
                    errors.Add("Missing scene asset: " + ScenePath(sceneName));
            var player = Resources.Load<PlayerDefinition>("PlayerDefinition");
            if (player == null || player.prefab == null || player.prefab.GetComponent<PlayerAvatar>() == null
                || player.prefab.GetComponent<PlayerMotor>() == null || player.prefab.GetComponent<PlayerMotor>().Settings == null)
                errors.Add("PlayerDefinition must reference a wired player prefab and movement settings.");
            var world = Resources.Load<WorldDefinition>("World/SaanjhValley");
            if (world == null) errors.Add("Missing Saanjh world definition.");
            else
            {
                try { world.Validate(); }
                catch (Exception exception) { errors.Add("Saanjh world definition invalid: " + exception.Message); }
            }
            int tiers = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (tiers < 3) errors.Add("Expected 3 QualitySettings tiers (Mobile Low / Medium / High).");
            if (tiers >= 3)
            {
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LowPipelinePath) == null)
                    errors.Add("Missing Low URP pipeline asset: " + LowPipelinePath);
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) == null)
                    errors.Add("Missing Medium URP pipeline asset: " + PipelinePath);
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighPipelinePath) == null)
                    errors.Add("Missing High URP pipeline asset: " + HighPipelinePath);
            }
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath) == null)
                errors.Add("Missing URP renderer asset: " + RendererPath);
            var playerSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (playerSettingsAsset.Length == 0)
                errors.Add("Unity Player settings asset not available.");
            else if (new SerializedObject(playerSettingsAsset[0]).FindProperty("activeInputHandler")?.intValue != 1)
                errors.Add("Input System only must be enabled (activeInputHandler = 1).");
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown
                || !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                errors.Add("Landscape-only orientation is required.");
            for (int i = 0; i < SceneNames.Length; i++)
            {
                string expected = ScenePath(SceneNames[i]);
                if (!File.Exists(expected))
                    errors.Add("Missing build scene: " + expected);
                else if (EditorBuildSettings.scenes.Length <= i || !EditorBuildSettings.scenes[i].enabled
                         || EditorBuildSettings.scenes[i].path != expected)
                    errors.Add("Build scene missing, disabled or incorrectly ordered: " + expected);
            }
            if (EditorBuildSettings.scenes.Length > SceneNames.Length)
                errors.Add("Unexpected extra scenes in EditorBuildSettings.");
            return errors;
        }

        private static string ScenePath(string sceneName) => "Assets/Game/Scenes/" + sceneName + ".unity";

        [MenuItem("Sheru Bhai/Foundation/Apply Project Configuration")]
        public static void Configure()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "MobileRenderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "MobileURP";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            ApplyPipeline(pipeline, medium: true);
            // URP 17 exposes these getters publicly but the setters are internal.
            ApplyLightMode(pipeline, mainShadowmapResolution: 1024, softShadows: false);

            var lowPipeline = LoadOrClonePipeline(LowPipelinePath, pipeline, renderer, "MobileLowURP");
            ApplyPipeline(lowPipeline, medium: false);
            lowPipeline.renderScale = 0.75f;
            lowPipeline.msaaSampleCount = 1;
            lowPipeline.shadowDistance = 18f;
            lowPipeline.shadowCascadeCount = 1;
            ApplyLightMode(lowPipeline, mainShadowmapResolution: 512, softShadows: false);
            EditorUtility.SetDirty(lowPipeline);

            var highPipeline = LoadOrClonePipeline(HighPipelinePath, pipeline, renderer, "MobileHighURP");
            ApplyPipeline(highPipeline, medium: false);
            highPipeline.renderScale = 1.0f;
            highPipeline.msaaSampleCount = 2;
            highPipeline.shadowDistance = 50f;
            highPipeline.shadowCascadeCount = 2;
            ApplyLightMode(highPipeline, mainShadowmapResolution: 2048, softShadows: true);
            EditorUtility.SetDirty(highPipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int originalQuality = QualitySettings.GetQualityLevel();
            var pipelines = new UniversalRenderPipelineAsset[] { lowPipeline, pipeline, highPipeline };
            float[] shadowDistances = { 18f, 35f, 50f };
            float[] lodBiases = { 0.65f, 1.0f, 1.25f };
            int[] mipmapLimits = { 1, 0, 0 };
            int[] antiAliasing = { 0, 2, 2 };
            AnisotropicFiltering[] anisotropic = { AnisotropicFiltering.Disable, AnisotropicFiltering.Disable, AnisotropicFiltering.Enable };
            SkinWeights[] skinWeights = { SkinWeights.TwoBones, SkinWeights.TwoBones, SkinWeights.FourBones };
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                int tier = i <= 0 ? 0 : i >= 2 ? 2 : 1;
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipelines[tier];
                QualitySettings.vSyncCount = 0;
                QualitySettings.shadowDistance = shadowDistances[tier];
                QualitySettings.lodBias = lodBiases[tier];
                QualitySettings.globalTextureMipmapLimit = mipmapLimits[tier];
                QualitySettings.antiAliasing = antiAliasing[tier];
                QualitySettings.anisotropicFiltering = anisotropic[tier];
                QualitySettings.skinWeights = skinWeights[tier];
                QualitySettings.maximumLODLevel = 0;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);
            PlayerSettings.companyName = "Sheru Bhai Studio";
            PlayerSettings.productName = "Sheru Bhai";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sherubhai.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            ConfigureInput();
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.0666667f;
            Physics.defaultSolverIterations = 6;
            Physics.defaultSolverVelocityIterations = 1;
            Physics.defaultContactOffset = 0.01f;
            Physics.autoSyncTransforms = false;
            Physics.reuseCollisionCallbacks = true;
            var scenes = new EditorBuildSettingsScene[SceneNames.Length];
            for (int i = 0; i < SceneNames.Length; i++)
                scenes[i] = new EditorBuildSettingsScene(ScenePath(SceneNames[i]), true);
            EditorBuildSettings.scenes = scenes;
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("[Sheru Bhai] Foundation settings applied. Input backend changes may require an Editor restart. Run Validate Foundation next.");
        }

        private static UniversalRenderPipelineAsset LoadOrClonePipeline(string path, UniversalRenderPipelineAsset template,
            UniversalRendererData renderer, string assetName)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (existing == null)
            {
                existing = UniversalRenderPipelineAsset.Create(renderer);
                existing.name = assetName;
                AssetDatabase.CreateAsset(existing, path);
            }
            EditorUtility.CopySerialized(template, existing);
            existing.name = assetName;
            return existing;
        }

        private static void ApplyPipeline(UniversalRenderPipelineAsset pipeline, bool medium)
        {
            pipeline.supportsHDR = false;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.useSRPBatcher = true;
            if (!medium) return;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 0.9f;
            pipeline.shadowDistance = 35f;
            pipeline.shadowCascadeCount = 1;
        }

        private static void ApplyLightMode(UniversalRenderPipelineAsset pipeline, int mainShadowmapResolution, bool softShadows)
        {
            var settings = new SerializedObject(pipeline);
            SetInt(settings, "m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel);
            SetInt(settings, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled);
            SetInt(settings, "m_MainLightShadowmapResolution", mainShadowmapResolution);
            SetInt(settings, "m_SoftShadowsSupported", softShadows ? 1 : 0);
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(SerializedObject target, string propertyName, int value)
        {
            var property = target.FindProperty(propertyName);
            if (property != null) property.intValue = value;
        }

        private static void ConfigureInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) throw new InvalidOperationException("Unity Player settings asset not available.");
            var settings = new SerializedObject(assets[0]);
            var input = settings.FindProperty("activeInputHandler");
            if (input == null) throw new InvalidOperationException("Cannot find activeInputHandler in this Unity version.");
            input.intValue = 1; // Input System only, including the UI module.
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Sheru Bhai/Foundation/Switch To Android")]
        public static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return;
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Android switch failed. Install Android Build Support, SDK/NDK and OpenJDK in Unity Hub.");
        }

        [MenuItem("Sheru Bhai/Foundation/Validate Foundation")]
        public static void Validate()
        {
            var errors = CheckConfiguration();
            if (errors.Count > 0)
                throw new BuildFailedException("Foundation validation failed:\n- " + string.Join("\n- ", errors));
            Debug.Log("[Sheru Bhai] Foundation asset/build-scene validation passed (not a runtime/device test).");
        }

        [MenuItem("Sheru Bhai/Foundation/Build Development APK")]
        public static void BuildAndroid()
        {
            Configure();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch To Android first, allow the Editor to finish reimporting, then build again. Batch mode: pass -buildTarget Android.");
            Validate();
            Directory.CreateDirectory("Builds");
            WorldSceneTools.Materialize();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
                target = BuildTarget.Android,
                locationPathName = "Builds/SheruBhai-Development.apk",
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android build failed: " + report.summary.result);
        }
    }

    public sealed class FoundationBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            FoundationSetup.Validate();
            if (report.summary.platform != BuildTarget.Android) return;
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP
                || PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android requires IL2CPP and ARM64.");
        }
    }
}
